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
/// <c>MATMUL</c> of thin products: a column by a row, one column in plain
/// loops, and one row with each sum's parts in turn.
/// </content>
internal static unsafe partial class MatrixProduct
{
    /// <content>
    /// The loops of the thin products.
    /// </content>
    internal static partial class Simd
    {
        // The columns a product of one row takes at once where each sum
        // goes from end to end: as many sums as a processor adds to at
        // once, each waiting on its own last addition.
        private const int RowColumns = 8;

        /// <summary>Gives the product of a column and a row, where each element is one product and nothing is summed: a vector of the column by each value of the row.</summary>
        /// <typeparam name="T">The type of an element, one the platform's vectors take.</typeparam>
        /// <typeparam name="TArithmetic">The arithmetic each product is taken in, and added to zero in as a sum of one product is.</typeparam>
        /// <param name="left">The first element of the column, whose elements lie one after another.</param>
        /// <param name="right">The first element of the row.</param>
        /// <param name="rightColumnStride">How many elements lie from one element of the row to the next.</param>
        /// <param name="product">The first element of the product, whose elements lie one after another, column after column; it shares no storage with either matrix.</param>
        /// <param name="rows">How many elements the column has, and rows the product.</param>
        /// <param name="columns">How many elements the row has, and columns the product.</param>
        /// <param name="vectors">The widest vectors the plan takes; the tests take each, whatever the platform has.</param>
        /// <remarks>
        /// Every order of one block gives such a sum as its one product
        /// added to zero, so one loop serves them all; the arithmetic still
        /// tells, since a product too small to hold rounds to a zero of its
        /// own sign fused, and to the zero it is added to otherwise.
        /// </remarks>
        internal static void MultiplyColumnByRow<T, TArithmetic>(T* left, T* right, long rightColumnStride, T* product, long rows, long columns, MicroKernelShape.VectorKind vectors)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IKernelArithmetic<T>
        {
            switch (ChooseSmallKind<T>(vectors, rows))
            {
                case MicroKernelShape.VectorKind.Bits512:
                    MultiplyColumnByRow<T, TArithmetic, Vector512<T>, KernelVector512<T>>(left, right, rightColumnStride, product, rows, columns);
                    break;
                case MicroKernelShape.VectorKind.Bits256:
                    MultiplyColumnByRow<T, TArithmetic, Vector256<T>, KernelVector256<T>>(left, right, rightColumnStride, product, rows, columns);
                    break;
                default:
                    MultiplyColumnByRow<T, TArithmetic, Vector128<T>, KernelVector128<T>>(left, right, rightColumnStride, product, rows, columns);
                    break;
            }
        }

        /// <summary>Gives the product of a matrix of one row and a matrix, each sum its parts added one after another, and one sum from end to end where a part is as long as the sum: plain loops over eight columns at a time, one element of the row after another.</summary>
        /// <typeparam name="T">The type of an element.</typeparam>
        /// <typeparam name="TArithmetic">The arithmetic each product and sum is taken in.</typeparam>
        /// <param name="left">The first element of the row.</param>
        /// <param name="leftColumnStride">How many elements lie from one element of the row to the next.</param>
        /// <param name="right">The first element of the second matrix, whose rows lie one after another.</param>
        /// <param name="rightColumnStride">How many elements lie from one column of the second matrix to the next.</param>
        /// <param name="product">The first element of the product, whose elements lie one after another; it shares no storage with either matrix.</param>
        /// <param name="columns">How many columns the second matrix and the product have.</param>
        /// <param name="shared">How many elements the row has, and rows the second matrix.</param>
        /// <param name="part">How many products a part of each sum has, one at least; as many as the sum has for one sum from end to end, which is the textbook's order.</param>
        /// <remarks>
        /// One row fills one element of a vector of rows, and a part taken
        /// from end to end waits on its own last addition, so no vector
        /// serves: what does is as many sums under way as the processor
        /// adds to at once, each a column's. Vectors along the sums were
        /// tried for strict arithmetic, the products worked out in them
        /// ahead and added from the stack, and came no faster on a
        /// processor of 512 bits. Where fewer columns are left, the first
        /// stands in for those not there to four or to eight, whose sums
        /// are worked out and not stored; no more than that, since a
        /// stand-in's additions take the place of one that is stored.
        /// </remarks>
        internal static void MultiplyRowInOrder<T, TArithmetic>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long columns, long shared, long part)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IKernelArithmetic<T>
        {
            // One part is one sum from end to end, and has a routine of
            // its own: the one of several parts keeps twice the sums in
            // registers, and saving those cost a short product a fifth of
            // its time.
            if (part >= shared)
            {
                MultiplyRowFromEndToEnd<T, TArithmetic>(left, leftColumnStride, right, rightColumnStride, product, columns, shared);
            }
            else
            {
                MultiplyRowInParts<T, TArithmetic>(left, leftColumnStride, right, rightColumnStride, product, columns, shared, part);
            }
        }

        /// <summary>Gives a product of few products one element at a time, each sum its parts added one after another: what the plain loops give, with no vector to set up.</summary>
        /// <typeparam name="T">The type of an element.</typeparam>
        /// <typeparam name="TArithmetic">The arithmetic each product and sum is taken in.</typeparam>
        /// <param name="left">The first element of the first matrix, whose rows lie one after another.</param>
        /// <param name="leftColumnStride">How many elements lie from one column of the first matrix to the next.</param>
        /// <param name="right">The first element of the second matrix, whose rows lie one after another.</param>
        /// <param name="rightColumnStride">How many elements lie from one column of the second matrix to the next.</param>
        /// <param name="product">The first element of the product, whose elements lie one after another, column after column; it shares no storage with either matrix.</param>
        /// <param name="rows">How many rows the first matrix and the product have.</param>
        /// <param name="columns">How many columns the second matrix and the product have.</param>
        /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
        /// <param name="part">How many products a part of each sum has, one at least.</param>
        internal static void MultiplyTinyInParts<T, TArithmetic>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long rows, long columns, long shared, long part)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IKernelArithmetic<T>
        {
            for (long column = 0; column < columns; column++)
            {
                var b = right + (column * rightColumnStride);
                for (long row = 0; row < rows; row++)
                {
                    var total = T.Zero;
                    var a = left + row;
                    for (long first = 0; first < shared; first += part)
                    {
                        var last = shared - first <= part ? shared : first + part;
                        var sum = T.Zero;
                        for (var step = first; step < last; step++, a += leftColumnStride)
                        {
                            sum = TArithmetic.MultiplyAdd(*a, b[step], sum);
                        }

                        total = first == 0 ? sum : total + sum;
                    }

                    product[row + (column * rows)] = total;
                }
            }
        }

        // One row by a matrix, each sum from end to end.
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private static void MultiplyRowFromEndToEnd<T, TArithmetic>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long columns, long shared)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IKernelArithmetic<T>
        {
            for (long column = 0; column < columns; column += RowColumns)
            {
                var count = columns - column;
                var b0 = right + (column * rightColumnStride);
                var b1 = count > 1 ? b0 + rightColumnStride : b0;
                var b2 = count > 2 ? b1 + rightColumnStride : b0;
                var b3 = count > 3 ? b2 + rightColumnStride : b0;
                var b4 = count > 4 ? b3 + rightColumnStride : b0;
                var b5 = count > 5 ? b4 + rightColumnStride : b0;
                var b6 = count > 6 ? b5 + rightColumnStride : b0;
                var b7 = count > 7 ? b6 + rightColumnStride : b0;
                T sum0 = T.Zero, sum1 = T.Zero, sum2 = T.Zero, sum3 = T.Zero, sum4 = T.Zero, sum5 = T.Zero, sum6 = T.Zero, sum7 = T.Zero;
                var a = left;
                if (count > 4)
                {
                    for (long step = 0; step < shared; step++, a += leftColumnStride)
                    {
                        var ofRow = *a;
                        sum0 = TArithmetic.MultiplyAdd(ofRow, b0[step], sum0);
                        sum1 = TArithmetic.MultiplyAdd(ofRow, b1[step], sum1);
                        sum2 = TArithmetic.MultiplyAdd(ofRow, b2[step], sum2);
                        sum3 = TArithmetic.MultiplyAdd(ofRow, b3[step], sum3);
                        sum4 = TArithmetic.MultiplyAdd(ofRow, b4[step], sum4);
                        sum5 = TArithmetic.MultiplyAdd(ofRow, b5[step], sum5);
                        sum6 = TArithmetic.MultiplyAdd(ofRow, b6[step], sum6);
                        sum7 = TArithmetic.MultiplyAdd(ofRow, b7[step], sum7);
                    }
                }
                else if (count > 1)
                {
                    for (long step = 0; step < shared; step++, a += leftColumnStride)
                    {
                        var ofRow = *a;
                        sum0 = TArithmetic.MultiplyAdd(ofRow, b0[step], sum0);
                        sum1 = TArithmetic.MultiplyAdd(ofRow, b1[step], sum1);
                        sum2 = TArithmetic.MultiplyAdd(ofRow, b2[step], sum2);
                        sum3 = TArithmetic.MultiplyAdd(ofRow, b3[step], sum3);
                    }
                }
                else
                {
                    for (long step = 0; step < shared; step++, a += leftColumnStride)
                    {
                        sum0 = TArithmetic.MultiplyAdd(*a, b0[step], sum0);
                    }
                }

                var at = product + column;
                at[0] = sum0;
                if (count > 1)
                {
                    at[1] = sum1;
                }

                if (count > 2)
                {
                    at[2] = sum2;
                }

                if (count > 3)
                {
                    at[3] = sum3;
                }

                if (count > 4)
                {
                    at[4] = sum4;
                }

                if (count > 5)
                {
                    at[5] = sum5;
                }

                if (count > 6)
                {
                    at[6] = sum6;
                }

                if (count > 7)
                {
                    at[7] = sum7;
                }
            }
        }

        // One row by a matrix, each sum several parts added one after
        // another.
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private static void MultiplyRowInParts<T, TArithmetic>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long columns, long shared, long part)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IKernelArithmetic<T>
        {
            for (long column = 0; column < columns; column += RowColumns)
            {
                var count = columns - column;
                var b0 = right + (column * rightColumnStride);
                var b1 = count > 1 ? b0 + rightColumnStride : b0;
                var b2 = count > 2 ? b1 + rightColumnStride : b0;
                var b3 = count > 3 ? b2 + rightColumnStride : b0;
                var b4 = count > 4 ? b3 + rightColumnStride : b0;
                var b5 = count > 5 ? b4 + rightColumnStride : b0;
                var b6 = count > 6 ? b5 + rightColumnStride : b0;
                var b7 = count > 7 ? b6 + rightColumnStride : b0;
                T total0 = T.Zero, total1 = T.Zero, total2 = T.Zero, total3 = T.Zero, total4 = T.Zero, total5 = T.Zero, total6 = T.Zero, total7 = T.Zero;
                var a = left;
                for (long first = 0; first < shared; first += part)
                {
                    var last = Math.Min(shared, first + part);
                    T sum0 = T.Zero, sum1 = T.Zero, sum2 = T.Zero, sum3 = T.Zero, sum4 = T.Zero, sum5 = T.Zero, sum6 = T.Zero, sum7 = T.Zero;
                    if (count > 4)
                    {
                        for (var step = first; step < last; step++, a += leftColumnStride)
                        {
                            var ofRow = *a;
                            sum0 = TArithmetic.MultiplyAdd(ofRow, b0[step], sum0);
                            sum1 = TArithmetic.MultiplyAdd(ofRow, b1[step], sum1);
                            sum2 = TArithmetic.MultiplyAdd(ofRow, b2[step], sum2);
                            sum3 = TArithmetic.MultiplyAdd(ofRow, b3[step], sum3);
                            sum4 = TArithmetic.MultiplyAdd(ofRow, b4[step], sum4);
                            sum5 = TArithmetic.MultiplyAdd(ofRow, b5[step], sum5);
                            sum6 = TArithmetic.MultiplyAdd(ofRow, b6[step], sum6);
                            sum7 = TArithmetic.MultiplyAdd(ofRow, b7[step], sum7);
                        }
                    }
                    else if (count > 1)
                    {
                        for (var step = first; step < last; step++, a += leftColumnStride)
                        {
                            var ofRow = *a;
                            sum0 = TArithmetic.MultiplyAdd(ofRow, b0[step], sum0);
                            sum1 = TArithmetic.MultiplyAdd(ofRow, b1[step], sum1);
                            sum2 = TArithmetic.MultiplyAdd(ofRow, b2[step], sum2);
                            sum3 = TArithmetic.MultiplyAdd(ofRow, b3[step], sum3);
                        }
                    }
                    else
                    {
                        for (var step = first; step < last; step++, a += leftColumnStride)
                        {
                            sum0 = TArithmetic.MultiplyAdd(*a, b0[step], sum0);
                        }
                    }

                    // The first part is the sum so far, and each later one
                    // is added to it, as the scalar backend has it.
                    total0 = first == 0 ? sum0 : total0 + sum0;
                    total1 = first == 0 ? sum1 : total1 + sum1;
                    total2 = first == 0 ? sum2 : total2 + sum2;
                    total3 = first == 0 ? sum3 : total3 + sum3;
                    total4 = first == 0 ? sum4 : total4 + sum4;
                    total5 = first == 0 ? sum5 : total5 + sum5;
                    total6 = first == 0 ? sum6 : total6 + sum6;
                    total7 = first == 0 ? sum7 : total7 + sum7;
                }

                var at = product + column;
                at[0] = total0;
                if (count > 1)
                {
                    at[1] = total1;
                }

                if (count > 2)
                {
                    at[2] = total2;
                }

                if (count > 3)
                {
                    at[3] = total3;
                }

                if (count > 4)
                {
                    at[4] = total4;
                }

                if (count > 5)
                {
                    at[5] = total5;
                }

                if (count > 6)
                {
                    at[6] = total6;
                }

                if (count > 7)
                {
                    at[7] = total7;
                }
            }
        }

        // A column by a row in vectors of one width. The rows that fill no
        // vector are taken under a mask where the processor has one, and
        // one element at a time where it does not.
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private static void MultiplyColumnByRow<T, TArithmetic, TVector, TWidth>(T* left, T* right, long rightColumnStride, T* product, long rows, long columns)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IKernelArithmetic<T>
            where TVector : unmanaged
            where TWidth : struct, IKernelVector<TVector, T>
        {
            var lanes = TWidth.Count;
            var whole = rows / lanes * lanes;
            var isMasked = whole < rows && TWidth.HasMasks;
            var mask = isMasked ? TWidth.CreateMask(rows - whole) : default;
            for (long column = 0; column < columns; column++)
            {
                var value = right[column * rightColumnStride];
                var ofRow = TWidth.Create(value);
                var at = product + (column * rows);
                long row = 0;
                for (; row + (4 * lanes) <= whole; row += 4 * lanes)
                {
                    var product0 = TWidth.MultiplyAdd<TArithmetic>(TWidth.Load(left + row), ofRow, default);
                    var product1 = TWidth.MultiplyAdd<TArithmetic>(TWidth.Load(left + row + lanes), ofRow, default);
                    var product2 = TWidth.MultiplyAdd<TArithmetic>(TWidth.Load(left + row + (2 * lanes)), ofRow, default);
                    var product3 = TWidth.MultiplyAdd<TArithmetic>(TWidth.Load(left + row + (3 * lanes)), ofRow, default);
                    TWidth.Store(product0, at + row);
                    TWidth.Store(product1, at + row + lanes);
                    TWidth.Store(product2, at + row + (2 * lanes));
                    TWidth.Store(product3, at + row + (3 * lanes));
                }

                for (; row < whole; row += lanes)
                {
                    TWidth.Store(TWidth.MultiplyAdd<TArithmetic>(TWidth.Load(left + row), ofRow, default), at + row);
                }

                if (isMasked)
                {
                    TWidth.StoreFirst(TWidth.MultiplyAdd<TArithmetic>(TWidth.LoadFirst(left + row, mask), ofRow, default), at + row, mask);
                    continue;
                }

                for (; row < rows; row++)
                {
                    at[row] = TArithmetic.MultiplyAdd(left[row], value, T.Zero);
                }
            }
        }

        // A small product with eight sums under way throughout, which is
        // what a processor works on at once, the order's parts added one
        // after another: the rows two vectors at a time by four columns,
        // and a vector of rows that makes no pair, whole or of the rows
        // that fill none, by eight columns. One vector by four columns
        // leaves half of what the processor could do idle. Where the
        // processor has no mask, the rows that fill no vector are taken
        // one element at a time.
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private static void MultiplySmallWide<T, TArithmetic, TVector, TWidth>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long rows, long columns, long shared, long part)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IKernelArithmetic<T>
            where TVector : unmanaged
            where TWidth : struct, IKernelVector<TVector, T>
        {
            var lanes = TWidth.Count;
            var whole = rows / lanes * lanes;
            var paired = rows / (2 * lanes) * (2 * lanes);
            var isMasked = whole < rows && TWidth.HasMasks;
            var mask = isMasked ? TWidth.CreateMask(rows - whole) : default;
            var vectored = isMasked ? rows : whole;
            for (long column = 0; paired > 0 && column < columns; column += 4)
            {
                var count = columns - column;
                var b0 = right + (column * rightColumnStride);
                var b1 = count > 1 ? b0 + rightColumnStride : b0;
                var b2 = count > 2 ? b1 + rightColumnStride : b0;
                var b3 = count > 3 ? b2 + rightColumnStride : b0;
                var at = product + (column * rows);
                for (long row = 0; row < paired; row += 2 * lanes)
                {
                    TVector total00 = default, total01 = default, total02 = default, total03 = default;
                    TVector total10 = default, total11 = default, total12 = default, total13 = default;
                    for (long first = 0; first < shared; first += part)
                    {
                        var last = Math.Min(shared, first + part);
                        TVector sum00 = default, sum01 = default, sum02 = default, sum03 = default;
                        TVector sum10 = default, sum11 = default, sum12 = default, sum13 = default;
                        var a = left + row + (first * leftColumnStride);
                        for (var step = first; step < last; step++, a += leftColumnStride)
                        {
                            var rows0 = TWidth.Load(a);
                            var rows1 = TWidth.Load(a + lanes);
                            var of0 = TWidth.Create(b0[step]);
                            var of1 = TWidth.Create(b1[step]);
                            var of2 = TWidth.Create(b2[step]);
                            var of3 = TWidth.Create(b3[step]);
                            sum00 = TWidth.MultiplyAdd<TArithmetic>(rows0, of0, sum00);
                            sum10 = TWidth.MultiplyAdd<TArithmetic>(rows1, of0, sum10);
                            sum01 = TWidth.MultiplyAdd<TArithmetic>(rows0, of1, sum01);
                            sum11 = TWidth.MultiplyAdd<TArithmetic>(rows1, of1, sum11);
                            sum02 = TWidth.MultiplyAdd<TArithmetic>(rows0, of2, sum02);
                            sum12 = TWidth.MultiplyAdd<TArithmetic>(rows1, of2, sum12);
                            sum03 = TWidth.MultiplyAdd<TArithmetic>(rows0, of3, sum03);
                            sum13 = TWidth.MultiplyAdd<TArithmetic>(rows1, of3, sum13);
                        }

                        total00 = first == 0 ? sum00 : TWidth.Add(total00, sum00);
                        total10 = first == 0 ? sum10 : TWidth.Add(total10, sum10);
                        total01 = first == 0 ? sum01 : TWidth.Add(total01, sum01);
                        total11 = first == 0 ? sum11 : TWidth.Add(total11, sum11);
                        total02 = first == 0 ? sum02 : TWidth.Add(total02, sum02);
                        total12 = first == 0 ? sum12 : TWidth.Add(total12, sum12);
                        total03 = first == 0 ? sum03 : TWidth.Add(total03, sum03);
                        total13 = first == 0 ? sum13 : TWidth.Add(total13, sum13);
                    }

                    TWidth.Store(total00, at + row);
                    TWidth.Store(total10, at + row + lanes);
                    if (count > 1)
                    {
                        TWidth.Store(total01, at + rows + row);
                        TWidth.Store(total11, at + rows + row + lanes);
                    }

                    if (count > 2)
                    {
                        TWidth.Store(total02, at + (2 * rows) + row);
                        TWidth.Store(total12, at + (2 * rows) + row + lanes);
                    }

                    if (count > 3)
                    {
                        TWidth.Store(total03, at + (3 * rows) + row);
                        TWidth.Store(total13, at + (3 * rows) + row + lanes);
                    }
                }
            }

            // A vector of rows that makes no pair, by eight columns: the
            // first column stands in for those not there.
            for (var row = paired; row < vectored; row += lanes)
            {
                var isWhole = row < whole;
                for (long column = 0; column < columns; column += 8)
                {
                    var count = columns - column;
                    var b0 = right + (column * rightColumnStride);
                    var b1 = count > 1 ? b0 + rightColumnStride : b0;
                    var b2 = count > 2 ? b1 + rightColumnStride : b0;
                    var b3 = count > 3 ? b2 + rightColumnStride : b0;
                    var b4 = count > 4 ? b3 + rightColumnStride : b0;
                    var b5 = count > 5 ? b4 + rightColumnStride : b0;
                    var b6 = count > 6 ? b5 + rightColumnStride : b0;
                    var b7 = count > 7 ? b6 + rightColumnStride : b0;
                    var at = product + (column * rows) + row;
                    TVector total0 = default, total1 = default, total2 = default, total3 = default;
                    TVector total4 = default, total5 = default, total6 = default, total7 = default;
                    for (long first = 0; first < shared; first += part)
                    {
                        var last = Math.Min(shared, first + part);
                        TVector sum0 = default, sum1 = default, sum2 = default, sum3 = default;
                        TVector sum4 = default, sum5 = default, sum6 = default, sum7 = default;
                        var a = left + row + (first * leftColumnStride);
                        if (count > 4 && isWhole)
                        {
                            for (var step = first; step < last; step++, a += leftColumnStride)
                            {
                                var ofRows = TWidth.Load(a);
                                sum0 = TWidth.MultiplyAdd<TArithmetic>(ofRows, TWidth.Create(b0[step]), sum0);
                                sum1 = TWidth.MultiplyAdd<TArithmetic>(ofRows, TWidth.Create(b1[step]), sum1);
                                sum2 = TWidth.MultiplyAdd<TArithmetic>(ofRows, TWidth.Create(b2[step]), sum2);
                                sum3 = TWidth.MultiplyAdd<TArithmetic>(ofRows, TWidth.Create(b3[step]), sum3);
                                sum4 = TWidth.MultiplyAdd<TArithmetic>(ofRows, TWidth.Create(b4[step]), sum4);
                                sum5 = TWidth.MultiplyAdd<TArithmetic>(ofRows, TWidth.Create(b5[step]), sum5);
                                sum6 = TWidth.MultiplyAdd<TArithmetic>(ofRows, TWidth.Create(b6[step]), sum6);
                                sum7 = TWidth.MultiplyAdd<TArithmetic>(ofRows, TWidth.Create(b7[step]), sum7);
                            }
                        }
                        else if (count > 4)
                        {
                            for (var step = first; step < last; step++, a += leftColumnStride)
                            {
                                var ofRows = TWidth.LoadFirst(a, mask);
                                sum0 = TWidth.MultiplyAdd<TArithmetic>(ofRows, TWidth.Create(b0[step]), sum0);
                                sum1 = TWidth.MultiplyAdd<TArithmetic>(ofRows, TWidth.Create(b1[step]), sum1);
                                sum2 = TWidth.MultiplyAdd<TArithmetic>(ofRows, TWidth.Create(b2[step]), sum2);
                                sum3 = TWidth.MultiplyAdd<TArithmetic>(ofRows, TWidth.Create(b3[step]), sum3);
                                sum4 = TWidth.MultiplyAdd<TArithmetic>(ofRows, TWidth.Create(b4[step]), sum4);
                                sum5 = TWidth.MultiplyAdd<TArithmetic>(ofRows, TWidth.Create(b5[step]), sum5);
                                sum6 = TWidth.MultiplyAdd<TArithmetic>(ofRows, TWidth.Create(b6[step]), sum6);
                                sum7 = TWidth.MultiplyAdd<TArithmetic>(ofRows, TWidth.Create(b7[step]), sum7);
                            }
                        }
                        else
                        {
                            // Four columns or fewer: four sums, since a
                            // stand-in's operations take the place of
                            // those that are stored.
                            for (var step = first; step < last; step++, a += leftColumnStride)
                            {
                                var ofRows = isWhole ? TWidth.Load(a) : TWidth.LoadFirst(a, mask);
                                sum0 = TWidth.MultiplyAdd<TArithmetic>(ofRows, TWidth.Create(b0[step]), sum0);
                                sum1 = TWidth.MultiplyAdd<TArithmetic>(ofRows, TWidth.Create(b1[step]), sum1);
                                sum2 = TWidth.MultiplyAdd<TArithmetic>(ofRows, TWidth.Create(b2[step]), sum2);
                                sum3 = TWidth.MultiplyAdd<TArithmetic>(ofRows, TWidth.Create(b3[step]), sum3);
                            }
                        }

                        total0 = first == 0 ? sum0 : TWidth.Add(total0, sum0);
                        total1 = first == 0 ? sum1 : TWidth.Add(total1, sum1);
                        total2 = first == 0 ? sum2 : TWidth.Add(total2, sum2);
                        total3 = first == 0 ? sum3 : TWidth.Add(total3, sum3);
                        total4 = first == 0 ? sum4 : TWidth.Add(total4, sum4);
                        total5 = first == 0 ? sum5 : TWidth.Add(total5, sum5);
                        total6 = first == 0 ? sum6 : TWidth.Add(total6, sum6);
                        total7 = first == 0 ? sum7 : TWidth.Add(total7, sum7);
                    }

                    StoreSmall<T, TVector, TWidth>(total0, at, isWhole, mask);
                    if (count > 1)
                    {
                        StoreSmall<T, TVector, TWidth>(total1, at + rows, isWhole, mask);
                    }

                    if (count > 2)
                    {
                        StoreSmall<T, TVector, TWidth>(total2, at + (2 * rows), isWhole, mask);
                    }

                    if (count > 3)
                    {
                        StoreSmall<T, TVector, TWidth>(total3, at + (3 * rows), isWhole, mask);
                    }

                    if (count > 4)
                    {
                        StoreSmall<T, TVector, TWidth>(total4, at + (4 * rows), isWhole, mask);
                    }

                    if (count > 5)
                    {
                        StoreSmall<T, TVector, TWidth>(total5, at + (5 * rows), isWhole, mask);
                    }

                    if (count > 6)
                    {
                        StoreSmall<T, TVector, TWidth>(total6, at + (6 * rows), isWhole, mask);
                    }

                    if (count > 7)
                    {
                        StoreSmall<T, TVector, TWidth>(total7, at + (7 * rows), isWhole, mask);
                    }
                }
            }

            for (var row = vectored; row < rows; row++)
            {
                for (long column = 0; column < columns; column++)
                {
                    var b = right + (column * rightColumnStride);
                    var total = T.Zero;
                    var a = left + row;
                    for (long first = 0; first < shared; first += part)
                    {
                        var last = Math.Min(shared, first + part);
                        var sum = T.Zero;
                        for (var step = first; step < last; step++, a += leftColumnStride)
                        {
                            sum = TArithmetic.MultiplyAdd(*a, b[step], sum);
                        }

                        total = first == 0 ? sum : total + sum;
                    }

                    product[row + (column * rows)] = total;
                }
            }
        }

        // Stores a vector of a small product's sums: whole, or its first
        // elements under a mask.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void StoreSmall<T, TVector, TWidth>(TVector sums, T* at, bool isWhole, TVector mask)
            where T : unmanaged, INumber<T>
            where TVector : unmanaged
            where TWidth : struct, IKernelVector<TVector, T>
        {
            if (isWhole)
            {
                TWidth.Store(sums, at);
            }
            else
            {
                TWidth.StoreFirst(sums, at, mask);
            }
        }

        // One column of a small product, the order's parts added one after
        // another: four vectors of rows at a time, four sums under way,
        // where four columns at a time would leave three of them to
        // stand-ins. Where fewer vectors of rows are left, the first
        // stands in for those not there; the rows that fill no vector are
        // taken after, under a mask or one at a time.
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private static void MultiplySmallColumn<T, TArithmetic, TVector, TWidth>(T* left, long leftColumnStride, T* right, T* product, long rows, long shared, long part)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IKernelArithmetic<T>
            where TVector : unmanaged
            where TWidth : struct, IKernelVector<TVector, T>
        {
            var lanes = TWidth.Count;
            var whole = rows / lanes * lanes;
            long row = 0;
            for (; row < whole; row += 4 * lanes)
            {
                var count = (whole - row) / lanes;
                var row1 = count > 1 ? row + lanes : row;
                var row2 = count > 2 ? row + (2 * lanes) : row;
                var row3 = count > 3 ? row + (3 * lanes) : row;
                TVector total0 = default, total1 = default, total2 = default, total3 = default;
                for (long first = 0; first < shared; first += part)
                {
                    var last = Math.Min(shared, first + part);
                    TVector sum0 = default, sum1 = default, sum2 = default, sum3 = default;
                    var a = left + (first * leftColumnStride);
                    for (var step = first; step < last; step++, a += leftColumnStride)
                    {
                        var ofColumn = TWidth.Create(right[step]);
                        sum0 = TWidth.MultiplyAdd<TArithmetic>(TWidth.Load(a + row), ofColumn, sum0);
                        sum1 = TWidth.MultiplyAdd<TArithmetic>(TWidth.Load(a + row1), ofColumn, sum1);
                        sum2 = TWidth.MultiplyAdd<TArithmetic>(TWidth.Load(a + row2), ofColumn, sum2);
                        sum3 = TWidth.MultiplyAdd<TArithmetic>(TWidth.Load(a + row3), ofColumn, sum3);
                    }

                    total0 = first == 0 ? sum0 : TWidth.Add(total0, sum0);
                    total1 = first == 0 ? sum1 : TWidth.Add(total1, sum1);
                    total2 = first == 0 ? sum2 : TWidth.Add(total2, sum2);
                    total3 = first == 0 ? sum3 : TWidth.Add(total3, sum3);
                }

                TWidth.Store(total0, product + row);
                if (count > 1)
                {
                    TWidth.Store(total1, product + row1);
                }

                if (count > 2)
                {
                    TWidth.Store(total2, product + row2);
                }

                if (count > 3)
                {
                    TWidth.Store(total3, product + row3);
                }
            }

            if (whole < rows && TWidth.HasMasks)
            {
                var mask = TWidth.CreateMask(rows - whole);
                TVector total = default;
                for (long first = 0; first < shared; first += part)
                {
                    var last = Math.Min(shared, first + part);
                    TVector sum = default;
                    var a = left + whole + (first * leftColumnStride);
                    for (var step = first; step < last; step++, a += leftColumnStride)
                    {
                        sum = TWidth.MultiplyAdd<TArithmetic>(TWidth.LoadFirst(a, mask), TWidth.Create(right[step]), sum);
                    }

                    total = first == 0 ? sum : TWidth.Add(total, sum);
                }

                TWidth.StoreFirst(total, product + whole, mask);
                return;
            }

            for (row = whole; row < rows; row++)
            {
                var total = T.Zero;
                for (long first = 0; first < shared; first += part)
                {
                    var last = Math.Min(shared, first + part);
                    var sum = T.Zero;
                    var a = left + row + (first * leftColumnStride);
                    for (var step = first; step < last; step++, a += leftColumnStride)
                    {
                        sum = TArithmetic.MultiplyAdd(*a, right[step], sum);
                    }

                    total = first == 0 ? sum : total + sum;
                }

                product[row] = total;
            }
        }
    }
}
