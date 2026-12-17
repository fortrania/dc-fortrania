// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace Fortrania.Runtime;

/// <summary>
/// The kernel: the routines of the runtime that work over many elements at
/// once, with the processor's vectors. Each does one thing over arrays and
/// has a plain counterpart, <see cref="Plain"/>, which says what its result
/// is; the tests hold every routine to its counterpart's bits.
/// </summary>
/// <remarks>
/// These are of the standard tier: as fast as they can be made with the
/// textbook's bits, every operation rounded where the program writes it
/// and every sum taken in the definition's order. So they work on many
/// results at once and never on the terms of one result at once.
/// <c>docs/planned/optimization.md</c> has the rule and the tier that may
/// change bits. A routine takes addresses and lengths, holds nothing, and
/// knows no context.
/// </remarks>
internal static unsafe class FortranKernel
{
    // The part of the shared dimension a block takes: what of the first
    // matrix stays in the processor's caches while the columns of the
    // product are worked through.
    private const long BlockDepth = 64;

    // The rows of the first matrix a block takes.
    private const long BlockHeight = 512;

    /// <summary>Gives the product of two matrices, as <c>MATMUL</c> does: each element the sum of the products along the dimension the two share, from nothing, in order.</summary>
    /// <typeparam name="T">The type of an element.</typeparam>
    /// <param name="left">The first element of the first matrix, whose rows lie one after another.</param>
    /// <param name="leftColumnStride">How many elements lie from one column of the first matrix to the next.</param>
    /// <param name="right">The first element of the second matrix, whose rows lie one after another.</param>
    /// <param name="rightColumnStride">How many elements lie from one column of the second matrix to the next.</param>
    /// <param name="product">The first element of the product, whose elements lie one after another, column after column; it shares no storage with either matrix.</param>
    /// <param name="rows">How many rows the first matrix and the product have.</param>
    /// <param name="columns">How many columns the second matrix and the product have.</param>
    /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public static void MultiplyMatrices<T>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long rows, long columns, long shared)
        where T : unmanaged, INumber<T>
    {
        if (!Vector.IsHardwareAccelerated || !Vector<T>.IsSupported)
        {
            Plain.MultiplyMatrices(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared);
            return;
        }

        if (rows <= 0 || columns <= 0)
        {
            return;
        }

        NativeMemory.Clear(product, (nuint)(rows * columns * sizeof(T)));

        // Each element of the product has the products along the shared
        // dimension added in order: block after block of it, and within a
        // block one after another, whatever rows and columns are worked on
        // beside it.
        for (long first = 0; first < shared; first += BlockDepth)
        {
            var depth = Math.Min(BlockDepth, shared - first);
            for (long top = 0; top < rows; top += BlockHeight)
            {
                var height = Math.Min(BlockHeight, rows - top);
                var block = left + top + (first * leftColumnStride);
                long column = 0;
                for (; column + 4 <= columns; column += 4)
                {
                    AddFourColumns(block, leftColumnStride, right + first + (column * rightColumnStride), rightColumnStride, product + top + (column * rows), rows, height, depth);
                }

                for (; column < columns; column++)
                {
                    AddOneColumn(block, leftColumnStride, right + first + (column * rightColumnStride), product + top + (column * rows), height, depth);
                }
            }
        }
    }

    // Four columns of the product, each with the products of one block of
    // the shared dimension added: as many rows as vectors of 512 bits take,
    // where the platform uses them; then two vectors of rows at a time, then
    // one, then single rows, so that eight sums are under way at once where
    // the rows allow.
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static void AddFourColumns<T>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long productColumnStride, long height, long depth)
        where T : unmanaged, INumber<T>
    {
        var width = Vector<T>.Count;
        var right1 = right + rightColumnStride;
        var right2 = right1 + rightColumnStride;
        var right3 = right2 + rightColumnStride;
        var product1 = product + productColumnStride;
        var product2 = product1 + productColumnStride;
        var product3 = product2 + productColumnStride;
        var row = Vector512.IsHardwareAccelerated && Vector512<T>.IsSupported
            ? AddFourColumnsWide(left, leftColumnStride, right, rightColumnStride, product, productColumnStride, height, depth)
            : 0;
        for (; row + (2 * width) <= height; row += 2 * width)
        {
            var c00 = Vector.Load(product + row);
            var c10 = Vector.Load(product + row + width);
            var c01 = Vector.Load(product1 + row);
            var c11 = Vector.Load(product1 + row + width);
            var c02 = Vector.Load(product2 + row);
            var c12 = Vector.Load(product2 + row + width);
            var c03 = Vector.Load(product3 + row);
            var c13 = Vector.Load(product3 + row + width);
            var a = left + row;
            for (long step = 0; step < depth; step++, a += leftColumnStride)
            {
                var a0 = Vector.Load(a);
                var a1 = Vector.Load(a + width);
                var b0 = new Vector<T>(right[step]);
                var b1 = new Vector<T>(right1[step]);
                var b2 = new Vector<T>(right2[step]);
                var b3 = new Vector<T>(right3[step]);
                c00 += a0 * b0;
                c10 += a1 * b0;
                c01 += a0 * b1;
                c11 += a1 * b1;
                c02 += a0 * b2;
                c12 += a1 * b2;
                c03 += a0 * b3;
                c13 += a1 * b3;
            }

            c00.Store(product + row);
            c10.Store(product + row + width);
            c01.Store(product1 + row);
            c11.Store(product1 + row + width);
            c02.Store(product2 + row);
            c12.Store(product2 + row + width);
            c03.Store(product3 + row);
            c13.Store(product3 + row + width);
        }

        for (; row + width <= height; row += width)
        {
            var c0 = Vector.Load(product + row);
            var c1 = Vector.Load(product1 + row);
            var c2 = Vector.Load(product2 + row);
            var c3 = Vector.Load(product3 + row);
            var a = left + row;
            for (long step = 0; step < depth; step++, a += leftColumnStride)
            {
                var a0 = Vector.Load(a);
                c0 += a0 * new Vector<T>(right[step]);
                c1 += a0 * new Vector<T>(right1[step]);
                c2 += a0 * new Vector<T>(right2[step]);
                c3 += a0 * new Vector<T>(right3[step]);
            }

            c0.Store(product + row);
            c1.Store(product1 + row);
            c2.Store(product2 + row);
            c3.Store(product3 + row);
        }

        for (; row < height; row++)
        {
            AddOneElement(left + row, leftColumnStride, right, product + row, depth);
            AddOneElement(left + row, leftColumnStride, right1, product1 + row, depth);
            AddOneElement(left + row, leftColumnStride, right2, product2 + row, depth);
            AddOneElement(left + row, leftColumnStride, right3, product3 + row, depth);
        }
    }

    // One column of the product, the same way.
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static void AddOneColumn<T>(T* left, long leftColumnStride, T* right, T* product, long height, long depth)
        where T : unmanaged, INumber<T>
    {
        var width = Vector<T>.Count;
        var row = Vector512.IsHardwareAccelerated && Vector512<T>.IsSupported
            ? AddOneColumnWide(left, leftColumnStride, right, product, height, depth)
            : 0;
        for (; row + (2 * width) <= height; row += 2 * width)
        {
            var c0 = Vector.Load(product + row);
            var c1 = Vector.Load(product + row + width);
            var a = left + row;
            for (long step = 0; step < depth; step++, a += leftColumnStride)
            {
                var b = new Vector<T>(right[step]);
                c0 += Vector.Load(a) * b;
                c1 += Vector.Load(a + width) * b;
            }

            c0.Store(product + row);
            c1.Store(product + row + width);
        }

        for (; row + width <= height; row += width)
        {
            var c0 = Vector.Load(product + row);
            var a = left + row;
            for (long step = 0; step < depth; step++, a += leftColumnStride)
            {
                c0 += Vector.Load(a) * new Vector<T>(right[step]);
            }

            c0.Store(product + row);
        }

        for (; row < height; row++)
        {
            AddOneElement(left + row, leftColumnStride, right, product + row, depth);
        }
    }

    // The rows of four columns that vectors of 512 bits take, where the
    // processor has them and the platform uses them: two such vectors at a
    // time, then one. Gives the first row left for narrower vectors.
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static long AddFourColumnsWide<T>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long productColumnStride, long height, long depth)
        where T : unmanaged, INumber<T>
    {
        var width = Vector512<T>.Count;
        var right1 = right + rightColumnStride;
        var right2 = right1 + rightColumnStride;
        var right3 = right2 + rightColumnStride;
        var product1 = product + productColumnStride;
        var product2 = product1 + productColumnStride;
        var product3 = product2 + productColumnStride;
        long row = 0;
        for (; row + (2 * width) <= height; row += 2 * width)
        {
            var c00 = Vector512.Load(product + row);
            var c10 = Vector512.Load(product + row + width);
            var c01 = Vector512.Load(product1 + row);
            var c11 = Vector512.Load(product1 + row + width);
            var c02 = Vector512.Load(product2 + row);
            var c12 = Vector512.Load(product2 + row + width);
            var c03 = Vector512.Load(product3 + row);
            var c13 = Vector512.Load(product3 + row + width);
            var a = left + row;
            for (long step = 0; step < depth; step++, a += leftColumnStride)
            {
                var a0 = Vector512.Load(a);
                var a1 = Vector512.Load(a + width);
                var b0 = Vector512.Create(right[step]);
                var b1 = Vector512.Create(right1[step]);
                var b2 = Vector512.Create(right2[step]);
                var b3 = Vector512.Create(right3[step]);
                c00 += a0 * b0;
                c10 += a1 * b0;
                c01 += a0 * b1;
                c11 += a1 * b1;
                c02 += a0 * b2;
                c12 += a1 * b2;
                c03 += a0 * b3;
                c13 += a1 * b3;
            }

            c00.Store(product + row);
            c10.Store(product + row + width);
            c01.Store(product1 + row);
            c11.Store(product1 + row + width);
            c02.Store(product2 + row);
            c12.Store(product2 + row + width);
            c03.Store(product3 + row);
            c13.Store(product3 + row + width);
        }

        for (; row + width <= height; row += width)
        {
            var c0 = Vector512.Load(product + row);
            var c1 = Vector512.Load(product1 + row);
            var c2 = Vector512.Load(product2 + row);
            var c3 = Vector512.Load(product3 + row);
            var a = left + row;
            for (long step = 0; step < depth; step++, a += leftColumnStride)
            {
                var a0 = Vector512.Load(a);
                c0 += a0 * Vector512.Create(right[step]);
                c1 += a0 * Vector512.Create(right1[step]);
                c2 += a0 * Vector512.Create(right2[step]);
                c3 += a0 * Vector512.Create(right3[step]);
            }

            c0.Store(product + row);
            c1.Store(product1 + row);
            c2.Store(product2 + row);
            c3.Store(product3 + row);
        }

        return row;
    }

    // The rows of one column that vectors of 512 bits take, the same way.
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static long AddOneColumnWide<T>(T* left, long leftColumnStride, T* right, T* product, long height, long depth)
        where T : unmanaged, INumber<T>
    {
        var width = Vector512<T>.Count;
        long row = 0;
        for (; row + (2 * width) <= height; row += 2 * width)
        {
            var c0 = Vector512.Load(product + row);
            var c1 = Vector512.Load(product + row + width);
            var a = left + row;
            for (long step = 0; step < depth; step++, a += leftColumnStride)
            {
                var b = Vector512.Create(right[step]);
                c0 += Vector512.Load(a) * b;
                c1 += Vector512.Load(a + width) * b;
            }

            c0.Store(product + row);
            c1.Store(product + row + width);
        }

        for (; row + width <= height; row += width)
        {
            var c0 = Vector512.Load(product + row);
            var a = left + row;
            for (long step = 0; step < depth; step++, a += leftColumnStride)
            {
                c0 += Vector512.Load(a) * Vector512.Create(right[step]);
            }

            c0.Store(product + row);
        }

        return row;
    }

    // One element of the product, with the products of one block added.
    private static void AddOneElement<T>(T* left, long leftColumnStride, T* right, T* product, long depth)
        where T : unmanaged, INumber<T>
    {
        var sum = *product;
        for (long step = 0; step < depth; step++)
        {
            sum += left[step * leftColumnStride] * right[step];
        }

        *product = sum;
    }

    /// <summary>
    /// The plain counterparts of the kernel's routines: what each result
    /// is, one element at a time, as the textbook has it. The tests hold
    /// the kernel to them, and a processor without vectors runs them.
    /// </summary>
    internal static class Plain
    {
        /// <summary>Gives the product of two matrices one element at a time, each the sum of the products along the shared dimension, from nothing, in order.</summary>
        /// <typeparam name="T">The type of an element.</typeparam>
        /// <param name="left">The first element of the first matrix, whose rows lie one after another.</param>
        /// <param name="leftColumnStride">How many elements lie from one column of the first matrix to the next.</param>
        /// <param name="right">The first element of the second matrix, whose rows lie one after another.</param>
        /// <param name="rightColumnStride">How many elements lie from one column of the second matrix to the next.</param>
        /// <param name="product">The first element of the product, whose elements lie one after another, column after column.</param>
        /// <param name="rows">How many rows the first matrix and the product have.</param>
        /// <param name="columns">How many columns the second matrix and the product have.</param>
        /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
        public static void MultiplyMatrices<T>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long rows, long columns, long shared)
            where T : unmanaged, INumber<T>
        {
            for (long column = 0; column < columns; column++)
            {
                for (long row = 0; row < rows; row++)
                {
                    var sum = T.Zero;
                    for (long step = 0; step < shared; step++)
                    {
                        sum += left[row + (step * leftColumnStride)] * right[step + (column * rightColumnStride)];
                    }

                    product[row + (column * rows)] = sum;
                }
            }
        }
    }
}
