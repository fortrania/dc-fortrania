// SPDX-License-Identifier: Apache-2.0
// Part of Dracocephalum.Numerics: kernels of numerical work over many elements at once.

#nullable enable

using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace Dracocephalum.Numerics.Kernels;

/// <content>
/// <c>MATMUL</c> with every product's and every addition's rounding
/// error kept and added at the end: Ogita, Rump and Oishi's Dot2, the
/// order of <see cref="SummationKind.Compensated"/>, on each backend.
/// </content>
internal static unsafe partial class MatrixProduct
{
    /// <content>
    /// Dot2 a vector of rows at a time.
    /// </content>
    internal static partial class Simd
    {
        // The products a block takes of each sum, and the rows, so that
        // what is read of the first matrix for a block stays in the second
        // cache while every column of the product is taken over it. A sum
        // goes on from block to block where it left off, its sum so far in
        // the product and its error beside it: the blocks change no bit.
        private const long Dot2BlockDepth = 256;
        private const long Dot2BlockHeight = 256;

        /// <summary>Gives how many bytes of workspace <see cref="MultiplyDot2{T, TArithmetic}"/> wants: a matrix of errors, of the product's size, and a block of the first matrix, copied together.</summary>
        /// <typeparam name="T">The type of an element.</typeparam>
        /// <param name="rows">How many rows the product has.</param>
        /// <param name="columns">How many columns the product has.</param>
        /// <returns>The bytes, a whole number of lines of the cache.</returns>
        internal static long GetDot2WorkspaceBytes<T>(long rows, long columns)
            where T : unmanaged =>
            rows <= 0 || columns <= 0 ? 0 : Align(rows * columns * sizeof(T)) + Align(Dot2BlockHeight * Dot2BlockDepth * sizeof(T));

        /// <summary>Gives the product of two matrices with every rounding error of each sum kept and added at the end.</summary>
        /// <typeparam name="T">The type of an element, one the platform's vectors take.</typeparam>
        /// <typeparam name="TArithmetic">The arithmetic, which is to round a product and a sum once: that is what gives a product's own error.</typeparam>
        /// <param name="left">The first element of the first matrix, whose rows lie one after another.</param>
        /// <param name="leftColumnStride">How many elements lie from one column of the first matrix to the next.</param>
        /// <param name="right">The first element of the second matrix, whose rows lie one after another.</param>
        /// <param name="rightColumnStride">How many elements lie from one column of the second matrix to the next.</param>
        /// <param name="product">The first element of the product, whose elements lie one after another, column after column; it shares no storage with either matrix.</param>
        /// <param name="rows">How many rows the first matrix and the product have.</param>
        /// <param name="columns">How many columns the second matrix and the product have.</param>
        /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
        /// <param name="vectors">The widest vectors to take rows in; the tests take either, whatever the platform has.</param>
        /// <param name="workspace">Memory of <see cref="GetDot2WorkspaceBytes{T}"/> bytes, on a line of the cache.</param>
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        internal static void MultiplyDot2<T, TArithmetic>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long rows, long columns, long shared, MicroKernelShape.VectorKind vectors, byte* workspace)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IKernelArithmetic<T>
        {
            if (rows <= 0 || columns <= 0)
            {
                return;
            }

            var count = rows * columns;
            var errors = (T*)workspace;
            var packed = (T*)(workspace + Align(count * sizeof(T)));
            NativeMemory.Clear(product, (nuint)(count * sizeof(T)));
            NativeMemory.Clear(errors, (nuint)(count * sizeof(T)));
            var lanes = Vector<T>.Count;
            for (long first = 0; first < shared; first += Dot2BlockDepth)
            {
                var last = Math.Min(shared, first + Dot2BlockDepth);
                for (long top = 0; top < rows; top += Dot2BlockHeight)
                {
                    var bottom = Math.Min(rows, top + Dot2BlockHeight);
                    var height = bottom - top;

                    // The block of the first matrix copied together, a step
                    // after another: read where it lies, each step is a
                    // column further on, a page of memory almost every time
                    // in a tall matrix, which doubled a large product's time.
                    for (var step = first; step < last; step++)
                    {
                        new ReadOnlySpan<T>(left + top + (step * leftColumnStride), (int)height).CopyTo(new Span<T>(packed + ((step - first) * height), (int)height));
                    }

                    // Addressed by the product's row, as the matrix is.
                    var block = packed - top;
                    long column = 0;

                    // Four columns at a time where there are four: four
                    // sums under way, since each waits on its own last
                    // addition.
                    for (; column + 4 <= columns; column += 4)
                    {
                        var b0 = right + (column * rightColumnStride);
                        var b1 = b0 + rightColumnStride;
                        var b2 = b1 + rightColumnStride;
                        var b3 = b2 + rightColumnStride;
                        var at = product + (column * rows);
                        var errorsAt = errors + (column * rows);

                        // The rows that vectors of 512 bits take, where the
                        // platform uses them; then narrower ones; then single.
                        var row = vectors == MicroKernelShape.VectorKind.Bits512
                            ? AddDot2FourColumnsWide<T, TArithmetic>(block, height, b0 + first, rightColumnStride, at, errorsAt, rows, top, bottom, last - first)
                            : top;
                        for (; row + lanes <= bottom; row += lanes)
                        {
                            var sum0 = Vector.Load(at + row);
                            var sum1 = Vector.Load(at + rows + row);
                            var sum2 = Vector.Load(at + (2 * rows) + row);
                            var sum3 = Vector.Load(at + (3 * rows) + row);
                            var error0 = Vector.Load(errorsAt + row);
                            var error1 = Vector.Load(errorsAt + rows + row);
                            var error2 = Vector.Load(errorsAt + (2 * rows) + row);
                            var error3 = Vector.Load(errorsAt + (3 * rows) + row);
                            var a = block + row;
                            for (var step = first; step < last; step++, a += height)
                            {
                                var rowsOfLeft = Vector.Load(a);
                                AddWithErrors<T, TArithmetic>(rowsOfLeft, new Vector<T>(b0[step]), ref sum0, ref error0);
                                AddWithErrors<T, TArithmetic>(rowsOfLeft, new Vector<T>(b1[step]), ref sum1, ref error1);
                                AddWithErrors<T, TArithmetic>(rowsOfLeft, new Vector<T>(b2[step]), ref sum2, ref error2);
                                AddWithErrors<T, TArithmetic>(rowsOfLeft, new Vector<T>(b3[step]), ref sum3, ref error3);
                            }

                            sum0.Store(at + row);
                            sum1.Store(at + rows + row);
                            sum2.Store(at + (2 * rows) + row);
                            sum3.Store(at + (3 * rows) + row);
                            error0.Store(errorsAt + row);
                            error1.Store(errorsAt + rows + row);
                            error2.Store(errorsAt + (2 * rows) + row);
                            error3.Store(errorsAt + (3 * rows) + row);
                        }

                        for (; row < bottom; row++)
                        {
                            for (var across = 0; across < 4; across++)
                            {
                                Scalar.AddDot2<T, TArithmetic>(left + row + (first * leftColumnStride), leftColumnStride, b0 + (across * rightColumnStride) + first, last - first, ref at[row + (across * rows)], ref errorsAt[row + (across * rows)]);
                            }
                        }
                    }

                    for (; column < columns; column++)
                    {
                        var b = right + (column * rightColumnStride);
                        var at = product + (column * rows);
                        var errorsAt = errors + (column * rows);
                        var row = top;
                        for (; row + lanes <= bottom; row += lanes)
                        {
                            var sum = Vector.Load(at + row);
                            var error = Vector.Load(errorsAt + row);
                            var a = block + row;
                            for (var step = first; step < last; step++, a += height)
                            {
                                AddWithErrors<T, TArithmetic>(Vector.Load(a), new Vector<T>(b[step]), ref sum, ref error);
                            }

                            sum.Store(at + row);
                            error.Store(errorsAt + row);
                        }

                        for (; row < bottom; row++)
                        {
                            Scalar.AddDot2<T, TArithmetic>(left + row + (first * leftColumnStride), leftColumnStride, b + first, last - first, ref at[row], ref errorsAt[row]);
                        }
                    }
                }
            }

            // An infinity or a not-a-number is given as it is: its error is
            // not a number, and would make a not-a-number of an infinity.
            for (long index = 0; index < count; index++)
            {
                if (T.IsFinite(product[index]))
                {
                    product[index] += errors[index];
                }
            }
        }

        // Four columns of one block, the rows from top that vectors of 512
        // bits take: as the loop it is called from takes them in narrower
        // ones. Gives the first row left.
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private static long AddDot2FourColumnsWide<T, TArithmetic>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, T* errors, long rows, long top, long bottom, long depth)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IKernelArithmetic<T>
        {
            var lanes = Vector512<T>.Count;
            var b0 = right;
            var b1 = b0 + rightColumnStride;
            var b2 = b1 + rightColumnStride;
            var b3 = b2 + rightColumnStride;
            var row = top;
            for (; row + lanes <= bottom; row += lanes)
            {
                var sum0 = Vector512.Load(product + row);
                var sum1 = Vector512.Load(product + rows + row);
                var sum2 = Vector512.Load(product + (2 * rows) + row);
                var sum3 = Vector512.Load(product + (3 * rows) + row);
                var error0 = Vector512.Load(errors + row);
                var error1 = Vector512.Load(errors + rows + row);
                var error2 = Vector512.Load(errors + (2 * rows) + row);
                var error3 = Vector512.Load(errors + (3 * rows) + row);
                var a = left + row;
                for (long step = 0; step < depth; step++, a += leftColumnStride)
                {
                    var rowsOfLeft = Vector512.Load(a);
                    AddWithErrors<T, TArithmetic>(rowsOfLeft, Vector512.Create(b0[step]), ref sum0, ref error0);
                    AddWithErrors<T, TArithmetic>(rowsOfLeft, Vector512.Create(b1[step]), ref sum1, ref error1);
                    AddWithErrors<T, TArithmetic>(rowsOfLeft, Vector512.Create(b2[step]), ref sum2, ref error2);
                    AddWithErrors<T, TArithmetic>(rowsOfLeft, Vector512.Create(b3[step]), ref sum3, ref error3);
                }

                sum0.Store(product + row);
                sum1.Store(product + rows + row);
                sum2.Store(product + (2 * rows) + row);
                sum3.Store(product + (3 * rows) + row);
                error0.Store(errors + row);
                error1.Store(errors + rows + row);
                error2.Store(errors + (2 * rows) + row);
                error3.Store(errors + (3 * rows) + row);
            }

            return row;
        }

        // The same of vectors of 512 bits.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void AddWithErrors<T, TArithmetic>(Vector512<T> left, Vector512<T> right, ref Vector512<T> sum, ref Vector512<T> error)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IKernelArithmetic<T>
        {
            var ofProduct = left * right;
            var lost = TArithmetic.MultiplyAdd(left, right, -ofProduct);
            var after = sum + ofProduct;
            var added = after - sum;
            error += lost + ((sum - (after - added)) + (ofProduct - added));
            sum = after;
        }

        // One product added to a sum, a vector of them, with the product's
        // own rounding error, which a product and a sum in one rounding
        // gives exactly, and the addition's, Knuth's TwoSum, both added to
        // the errors so far.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void AddWithErrors<T, TArithmetic>(Vector<T> left, Vector<T> right, ref Vector<T> sum, ref Vector<T> error)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IKernelArithmetic<T>
        {
            var ofProduct = left * right;
            var lost = TArithmetic.MultiplyAdd(left, right, -ofProduct);
            var after = sum + ofProduct;
            var added = after - sum;
            error += lost + ((sum - (after - added)) + (ofProduct - added));
            sum = after;
        }
    }

    /// <content>
    /// Dot2 one element at a time: what it means.
    /// </content>
    internal static partial class Scalar
    {
        /// <summary>Gives the sum of an element's products with every rounding error kept and added at the end.</summary>
        /// <typeparam name="T">The type of an element.</typeparam>
        /// <typeparam name="TArithmetic">The arithmetic, which is to round a product and a sum once.</typeparam>
        /// <param name="left">The element's row of the first matrix.</param>
        /// <param name="leftStride">How many elements lie from one step of it to the next.</param>
        /// <param name="right">The element's column of the second matrix.</param>
        /// <param name="length">How many products the sum has.</param>
        /// <returns>The sum; an infinity or a not-a-number as it came out, with no error added.</returns>
        internal static T SumDot2<T, TArithmetic>(T* left, long leftStride, T* right, long length)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IKernelArithmetic<T>
        {
            var sum = T.Zero;
            var error = T.Zero;
            AddDot2<T, TArithmetic>(left, leftStride, right, length, ref sum, ref error);
            return T.IsFinite(sum) ? sum + error : sum;
        }

        /// <summary>Adds so many of an element's products to its sum so far, with each product's own rounding error and each addition's added to its errors so far.</summary>
        /// <typeparam name="T">The type of an element.</typeparam>
        /// <typeparam name="TArithmetic">The arithmetic, which is to round a product and a sum once.</typeparam>
        /// <param name="left">The element's row of the first matrix, at the first product to add.</param>
        /// <param name="leftStride">How many elements lie from one step of it to the next.</param>
        /// <param name="right">The element's column of the second matrix, at the first product to add.</param>
        /// <param name="length">How many products to add.</param>
        /// <param name="sum">The sum so far.</param>
        /// <param name="error">The errors so far.</param>
        internal static void AddDot2<T, TArithmetic>(T* left, long leftStride, T* right, long length, ref T sum, ref T error)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IKernelArithmetic<T>
        {
            for (long step = 0; step < length; step++)
            {
                var ofProduct = left[step * leftStride] * right[step];
                var lost = TArithmetic.MultiplyAdd(left[step * leftStride], right[step], -ofProduct);
                var after = sum + ofProduct;
                var added = after - sum;
                error += lost + ((sum - (after - added)) + (ofProduct - added));
                sum = after;
            }
        }
    }
}
