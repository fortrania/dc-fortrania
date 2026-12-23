// SPDX-License-Identifier: Apache-2.0
// Part of Dracocephalum.Numerics: kernels of numerical work over many elements at once.

#nullable enable

using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

namespace Dracocephalum.Numerics.Kernels;

/// <content>
/// The product of matrices of single precision with each sum taken in
/// double precision and rounded once at the end: what the highest level
/// of fused arithmetic is for single precision. A product of two singles
/// is exact in a double, and a sum there carries 29 bits more than its
/// result, so it came nearer than keeping every rounding error in
/// singles did, and sooner.
/// </content>
internal static unsafe partial class MatrixProduct
{
    // The elements of a block of either matrix as doubles, two megabytes: the product is
    // taken a block of the first matrix's rows by a block of the second's
    // columns at a time, which divides it by its elements and changes no
    // bit, so that the workspace does not grow with the matrices. Of
    // half a megabyte a product of 1,024 a side took half as long again
    // as of two, the doubles' routine being given too little at a time.
    internal const long WidenedBlockElements = 2048 * 1024 / sizeof(double);

    // The products up to which a product whose sums are each one part
    // is taken an element at a time where it lies: converting and
    // planning cost such a product more than its sums.
    private const long WidenedTinyVolume = 64;

    /// <summary>Plans a product of singles whose sums are taken in doubles.</summary>
    /// <param name="hasVectors">Whether the doubles' products are the vector backend's; the scalar backend's otherwise, which gives the same bits.</param>
    /// <param name="maxVectorBitWidth">The most bits a vector may have.</param>
    /// <param name="rows">How many rows the first matrix and the product have.</param>
    /// <param name="columns">How many columns the second matrix and the product have.</param>
    /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
    /// <param name="blockElements">How many elements a block of either matrix may have; the tests take small ones.</param>
    /// <returns>The plan: its order is the one the doubles' sums take, the normal level's for a product of these sizes.</returns>
    internal static MatrixProductPlan PlanWidened(bool hasVectors, int maxVectorBitWidth, long rows, long columns, long shared, long blockElements)
    {
        var order = SummationOrder.Choose(ArithmeticAccuracy.Medium, rows, columns, (int)Math.Min(shared, int.MaxValue));
        var vectors = hasVectors ? KernelVectors.ChooseKind<double>(maxVectorBitWidth) : MicroKernelShape.VectorKind.None;
        if (rows <= 0 || columns <= 0 || shared <= 0)
        {
            return new(MatrixProductRoutine.Widened, order, vectors, 0);
        }

        ChooseWidenedBlocks(rows, columns, shared, blockElements, out var height, out var width);

        // The most a block's product wants: the whole blocks', as a
        // routine wants no less of more rows or columns.
        var inner = PlanWidenedBlock(order, vectors, height, width, shared).WorkspaceBytes;
        return new(MatrixProductRoutine.Widened, order, vectors, AlignGathered(height * shared * sizeof(double)) + AlignGathered(width * shared * sizeof(double)) + AlignGathered(height * width * sizeof(double)) + AlignGathered(inner));
    }

    /// <summary>Gives the product of two matrices of singles, each sum taken in doubles in the plan's order and rounded to a single once.</summary>
    /// <param name="plan">The plan <see cref="PlanWidened"/> made for these sizes.</param>
    /// <param name="left">The first element of the first matrix.</param>
    /// <param name="leftRowStride">How many elements lie from one row of the first matrix to the next.</param>
    /// <param name="leftColumnStride">How many elements lie from one column of the first matrix to the next.</param>
    /// <param name="right">The first element of the second matrix.</param>
    /// <param name="rightRowStride">How many elements lie from one row of the second matrix to the next.</param>
    /// <param name="rightColumnStride">How many elements lie from one column of the second matrix to the next.</param>
    /// <param name="product">The first element of the product, whose elements lie one after another, column after column; it shares no storage with either matrix.</param>
    /// <param name="rows">How many rows the first matrix and the product have.</param>
    /// <param name="columns">How many columns the second matrix and the product have.</param>
    /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
    /// <param name="blockElements">How many elements a block may have, as the plan was made with.</param>
    /// <param name="workspace">Memory of the bytes the plan asks for, on a line of the cache.</param>
    internal static void MultiplyWidened(in MatrixProductPlan plan, float* left, long leftRowStride, long leftColumnStride, float* right, long rightRowStride, long rightColumnStride, float* product, long rows, long columns, long shared, long blockElements, byte* workspace)
    {
        if (rows <= 0 || columns <= 0)
        {
            return;
        }

        if (shared <= 0)
        {
            NativeMemory.Clear(product, (nuint)(rows * columns * sizeof(float)));
            return;
        }

        // One part from end to end is one sum, each product and its
        // addition rounded once: what every routine gives of such an
        // order, taken here where the elements lie.
        if (rows * columns * shared <= WidenedTinyVolume && Simd.IsOnePart(plan.Order, shared))
        {
            for (long column = 0; column < columns; column++)
            {
                var b = right + (column * rightColumnStride);
                for (long row = 0; row < rows; row++)
                {
                    var a = left + (row * leftRowStride);
                    var sum = 0.0;
                    for (long step = 0; step < shared; step++)
                    {
                        sum = FusedArithmetic<double>.MultiplyAdd(a[step * leftColumnStride], b[step * rightRowStride], sum);
                    }

                    product[row + (column * rows)] = (float)sum;
                }
            }

            return;
        }

        ChooseWidenedBlocks(rows, columns, shared, blockElements, out var height, out var width);
        var leftBlock = (double*)workspace;
        var rightBlock = (double*)(workspace + AlignGathered(height * shared * sizeof(double)));
        var productBlock = (double*)((byte*)rightBlock + AlignGathered(width * shared * sizeof(double)));
        var inner = (byte*)productBlock + AlignGathered(height * width * sizeof(double));
        for (long top = 0; top < rows; top += height)
        {
            var tall = Math.Min(height, rows - top);
            Widen(plan.Vectors, left + (top * leftRowStride), leftRowStride, leftColumnStride, leftBlock, tall, shared);
            for (long across = 0; across < columns; across += width)
            {
                var wide = Math.Min(width, columns - across);

                // The second matrix is converted once where one block
                // of rows takes the whole product, and again for each
                // block of rows otherwise: a small part of what the
                // products of the block cost.
                Widen(plan.Vectors, right + (across * rightColumnStride), rightRowStride, rightColumnStride, rightBlock, shared, wide);
                var block = PlanWidenedBlock(plan.Order, plan.Vectors, tall, wide, shared);
                MultiplyMatrices(block, leftBlock, tall, rightBlock, shared, productBlock, tall, wide, shared, inner);
                for (long column = 0; column < wide; column++)
                {
                    Narrow(plan.Vectors, productBlock + (column * tall), product + top + ((across + column) * rows), tall);
                }
            }
        }
    }

    // The plan of one block's product of doubles, in the order of the
    // whole: every routine gives its order's bits, so a block may take
    // whichever suits its size.
    private static MatrixProductPlan PlanWidenedBlock(SummationOrder order, MicroKernelShape.VectorKind vectors, long rows, long columns, long shared) =>
        vectors == MicroKernelShape.VectorKind.None
            ? new(MatrixProductRoutine.OrderedScalar, order, default, 0)
            : Simd.PlanOrdered<double>(rows, columns, shared, order, (int)vectors);

    // The rows of the first matrix and the columns of the second that a
    // block takes: all of them where they fit, and otherwise a whole
    // number of sixteens where there are as many, so that only the last
    // block has rows that fill no vector.
    private static void ChooseWidenedBlocks(long rows, long columns, long shared, long blockElements, out long height, out long width)
    {
        var most = Math.Max(1, blockElements / shared);
        height = Math.Min(rows, most >= 16 ? most / 16 * 16 : most);
        width = Math.Min(columns, most >= 16 ? most / 16 * 16 : most);

        // The block of the product is held to as much: where the sums
        // are short, blocks of the matrices that large would be of many
        // rows by many columns, and their product far more than both.
        if (height * width > blockElements)
        {
            width = Math.Max(1, blockElements / height);
            width = width >= 16 ? width / 16 * 16 : width;
        }
    }

    // So many rows by so many columns of singles as doubles, one column
    // after another with its rows together.
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static void Widen(MicroKernelShape.VectorKind vectors, float* from, long rowStride, long columnStride, double* to, long rows, long columns)
    {
        for (long column = 0; column < columns; column++)
        {
            var source = from + (column * columnStride);
            var target = to + (column * rows);
            long row = 0;
            if (rowStride == 1)
            {
                if (vectors == MicroKernelShape.VectorKind.Bits512 && Avx512F.IsSupported)
                {
                    for (; row + 8 <= rows; row += 8)
                    {
                        Avx512F.ConvertToVector512Double(Vector256.Load(source + row)).Store(target + row);
                    }
                }
                else if (vectors != MicroKernelShape.VectorKind.None && Avx.IsSupported)
                {
                    for (; row + 4 <= rows; row += 4)
                    {
                        Avx.ConvertToVector256Double(Vector128.Load(source + row)).Store(target + row);
                    }
                }
            }

            // One at a time, as rows that lie apart are and the rows a
            // vector leaves: by the instruction that converts a vector
            // where there is one, since the one for a single value keeps
            // what its register held and so waits on the conversion
            // before it, which took two to three times as long.
            if (Sse2.IsSupported)
            {
                for (; row < rows; row++)
                {
                    target[row] = Sse2.ConvertToVector128Double(Vector128.CreateScalarUnsafe(source[row * rowStride])).ToScalar();
                }
            }

            for (; row < rows; row++)
            {
                target[row] = source[row * rowStride];
            }
        }
    }

    // So many doubles each rounded to the single nearest it, ties to
    // the even one, as a conversion rounds whatever does it.
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static void Narrow(MicroKernelShape.VectorKind vectors, double* from, float* to, long count)
    {
        long index = 0;
        if (vectors == MicroKernelShape.VectorKind.Bits512 && Avx512F.IsSupported)
        {
            for (; index + 8 <= count; index += 8)
            {
                Avx512F.ConvertToVector256Single(Vector512.Load(from + index)).Store(to + index);
            }
        }
        else if (vectors != MicroKernelShape.VectorKind.None && Avx.IsSupported)
        {
            for (; index + 4 <= count; index += 4)
            {
                Avx.ConvertToVector128Single(Vector256.Load(from + index)).Store(to + index);
            }
        }

        for (; index < count; index++)
        {
            to[index] = (float)from[index];
        }
    }
}
