// SPDX-License-Identifier: Apache-2.0
// Part of Dracocephalum.Numerics: kernels of numerical work over many elements at once.

#nullable enable

using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

namespace Dracocephalum.Numerics.Kernels;

/// <content>
/// The product of matrices whose rows lie apart, as those of a section
/// with a step in its first dimension do: blocks of them are brought
/// together in the workspace, and the routine the plan names is run on
/// each.
/// </content>
/// <remarks>
/// Splitting a product by its rows, or by the columns of the second
/// matrix, changes no bit: each element is a sum of its own along the
/// shared dimension, whichever elements are worked on beside it. So how
/// much is brought together at a time is speed's alone. The plan is made
/// from the whole product and its routine run block after block, never
/// planned again for a block, since an order goes by the whole shape.
/// </remarks>
internal static unsafe partial class MatrixProduct
{
    // How many bytes of a matrix are brought together at a time: what
    // lies in the processor's second cache with room to spare. A column
    // of the second matrix longer than this is brought together whole,
    // since a sum is not to be split.
    private const long GatheredBlockBytes = 512 * 1024;

    private const long GatheredCacheLine = 64;

    /// <summary>Gives how many bytes of workspace a product wants where rows of its matrices lie apart: what its plan asks for, and the blocks brought together.</summary>
    /// <typeparam name="T">The type of an element.</typeparam>
    /// <param name="plan">The plan <see cref="PlanMultiplyMatrices{T}"/> made for these sizes.</param>
    /// <param name="leftRowStride">How many elements lie from one row of the first matrix to the next.</param>
    /// <param name="rightRowStride">How many elements lie from one row of the second matrix to the next.</param>
    /// <param name="rows">How many rows the first matrix and the product have.</param>
    /// <param name="columns">How many columns the second matrix and the product have.</param>
    /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
    /// <returns>The bytes, a whole number of lines of the cache; the plan's own where no rows lie apart.</returns>
    public static long GetWorkspaceBytes<T>(MatrixProductPlan plan, long leftRowStride, long rightRowStride, long rows, long columns, long shared)
        where T : unmanaged, INumber<T> =>
        GetGatheredWorkspaceBytes<T>(in plan, leftRowStride, rightRowStride, rows, columns, shared, GatheredBlockBytes / sizeof(T));

    /// <summary>Gives the product of two matrices as planned, the rows of either lying any whole number of elements apart.</summary>
    /// <typeparam name="T">The type of an element.</typeparam>
    /// <param name="plan">The plan <see cref="PlanMultiplyMatrices{T}"/> made for these sizes.</param>
    /// <param name="left">The first element of the first matrix.</param>
    /// <param name="leftRowStride">How many elements lie from one row of the first matrix to the next; below zero where the rows are taken backwards.</param>
    /// <param name="leftColumnStride">How many elements lie from one column of the first matrix to the next.</param>
    /// <param name="right">The first element of the second matrix.</param>
    /// <param name="rightRowStride">How many elements lie from one row of the second matrix to the next; below zero where the rows are taken backwards.</param>
    /// <param name="rightColumnStride">How many elements lie from one column of the second matrix to the next.</param>
    /// <param name="product">The first element of the product, whose elements lie one after another, column after column; it shares no storage with either matrix.</param>
    /// <param name="rows">How many rows the first matrix and the product have.</param>
    /// <param name="columns">How many columns the second matrix and the product have.</param>
    /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
    /// <param name="workspace">Memory of <see cref="GetWorkspaceBytes{T}"/> bytes, on a line of the cache; nothing where that is none.</param>
    public static void MultiplyMatrices<T>(MatrixProductPlan plan, T* left, long leftRowStride, long leftColumnStride, T* right, long rightRowStride, long rightColumnStride, T* product, long rows, long columns, long shared, byte* workspace)
        where T : unmanaged, INumber<T> =>
        MultiplyGathered(in plan, left, leftRowStride, leftColumnStride, right, rightRowStride, rightColumnStride, product, rows, columns, shared, GatheredBlockBytes / sizeof(T), workspace);

    /// <summary>Gives how many bytes of workspace <see cref="MultiplyGathered{T}"/> wants, with blocks of a size the caller says.</summary>
    /// <typeparam name="T">The type of an element.</typeparam>
    /// <param name="plan">The plan made for these sizes.</param>
    /// <param name="leftRowStride">How many elements lie from one row of the first matrix to the next.</param>
    /// <param name="rightRowStride">How many elements lie from one row of the second matrix to the next.</param>
    /// <param name="rows">How many rows the first matrix and the product have.</param>
    /// <param name="columns">How many columns the second matrix and the product have.</param>
    /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
    /// <param name="blockElements">How many elements of a matrix are brought together at a time, where a column is no longer.</param>
    /// <returns>The bytes, a whole number of lines of the cache.</returns>
    internal static long GetGatheredWorkspaceBytes<T>(in MatrixProductPlan plan, long leftRowStride, long rightRowStride, long rows, long columns, long shared, long blockElements)
        where T : unmanaged, INumber<T>
    {
        var isLeftApart = leftRowStride != 1 && rows > 1;
        var isRightApart = rightRowStride != 1 && shared > 1;
        if (rows <= 0 || columns <= 0 || shared <= 0 || (!isLeftApart && !isRightApart))
        {
            return plan.WorkspaceBytes;
        }

        // A packed product needs no more than its plan asks, its packing
        // reading with the step; nor one taken an element at a time,
        // which is read where it lies.
        if (plan.Routine is MatrixProductRoutine.Packed or MatrixProductRoutine.OrderedPacked or MatrixProductRoutine.Scalar or MatrixProductRoutine.Tiny or MatrixProductRoutine.OrderedTiny or MatrixProductRoutine.Widened)
        {
            return plan.WorkspaceBytes;
        }

        if (plan.Routine == MatrixProductRoutine.OrderedCompensated)
        {
            return Simd.GetCompensatedApartWorkspaceBytes<T>(in plan, leftRowStride, rightRowStride, rows, columns, shared, blockElements);
        }

        ChooseGatheredBlocks(rows, columns, shared, isLeftApart, isRightApart, blockElements, out var height, out var width);
        return AlignGathered(plan.WorkspaceBytes)
            + (isLeftApart ? AlignGathered(height * shared * sizeof(T)) : 0)
            + (isRightApart ? AlignGathered(width * shared * sizeof(T)) : 0)
            + (height < rows ? AlignGathered(height * width * sizeof(T)) : 0);
    }

    /// <summary>Gives the product of two matrices as planned, the rows of either lying apart, bringing together blocks of a size the caller says: the tests take small ones, so that every shape is taken in several.</summary>
    /// <typeparam name="T">The type of an element.</typeparam>
    /// <param name="plan">The plan made for these sizes.</param>
    /// <param name="left">The first element of the first matrix.</param>
    /// <param name="leftRowStride">How many elements lie from one row of the first matrix to the next.</param>
    /// <param name="leftColumnStride">How many elements lie from one column of the first matrix to the next.</param>
    /// <param name="right">The first element of the second matrix.</param>
    /// <param name="rightRowStride">How many elements lie from one row of the second matrix to the next.</param>
    /// <param name="rightColumnStride">How many elements lie from one column of the second matrix to the next.</param>
    /// <param name="product">The first element of the product, whose elements lie one after another, column after column.</param>
    /// <param name="rows">How many rows the first matrix and the product have.</param>
    /// <param name="columns">How many columns the second matrix and the product have.</param>
    /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
    /// <param name="blockElements">How many elements of a matrix are brought together at a time, where a column is no longer.</param>
    /// <param name="workspace">Memory of <see cref="GetGatheredWorkspaceBytes{T}"/> bytes for the same blocks, on a line of the cache.</param>
    internal static void MultiplyGathered<T>(in MatrixProductPlan plan, T* left, long leftRowStride, long leftColumnStride, T* right, long rightRowStride, long rightColumnStride, T* product, long rows, long columns, long shared, long blockElements, byte* workspace)
        where T : unmanaged, INumber<T>
    {
        // One row has no next row to lie apart from, nor has one product
        // in each sum a next row of the second matrix.
        var isLeftApart = leftRowStride != 1 && rows > 1;
        var isRightApart = rightRowStride != 1 && shared > 1;
        if (rows <= 0 || columns <= 0 || shared <= 0 || (!isLeftApart && !isRightApart))
        {
            MultiplyAsPlanned(in plan, left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, workspace);
            return;
        }

        // The smallest products are read where they lie, an element at
        // a time as they are taken: bringing nine elements together
        // costs more than their product.
        if (plan.Routine is MatrixProductRoutine.Scalar or MatrixProductRoutine.Tiny)
        {
            Scalar.MultiplyMatricesApart<T, StrictArithmetic<T>>(left, leftRowStride, leftColumnStride, right, rightRowStride, rightColumnStride, product, rows, columns, shared);
            return;
        }

        if (plan.Routine == MatrixProductRoutine.OrderedTiny)
        {
            Scalar.MultiplyMatricesApart<T, FusedArithmetic<T>>(left, leftRowStride, leftColumnStride, right, rightRowStride, rightColumnStride, product, rows, columns, shared);
            return;
        }

        // Packing copies a block of each matrix whatever is done, and
        // reads it with the step: nothing more is copied or kept.
        if (plan.Routine == MatrixProductRoutine.Packed)
        {
            Simd.MultiplyPacked<T, StrictArithmetic<T>>(left, leftRowStride, leftColumnStride, right, rightRowStride, rightColumnStride, product, rows, columns, shared, plan.Vectors, workspace);
            return;
        }

        if (plan.Routine == MatrixProductRoutine.OrderedPacked)
        {
            Simd.MultiplyOrdered<T, FusedArithmetic<T>>(left, leftRowStride, leftColumnStride, right, rightRowStride, rightColumnStride, product, rows, columns, shared, plan.Order, plan.Vectors, workspace);
            return;
        }

        // Singles summed in doubles are converted block by block
        // whatever is done, and read with the step as they are.
        if (plan.Routine == MatrixProductRoutine.Widened)
        {
            MultiplyWidened(in plan, (float*)left, leftRowStride, leftColumnStride, (float*)right, rightRowStride, rightColumnStride, (float*)product, rows, columns, shared, WidenedBlockElements, workspace);
            return;
        }

        // A long sum is taken a block of its depth at a time, each block's
        // sums added with their errors: each block is a product of its
        // own, packed or brought together as any other.
        if (plan.Routine == MatrixProductRoutine.OrderedCompensated)
        {
            Simd.MultiplyOrderedCompensatedApart(in plan, left, leftRowStride, leftColumnStride, right, rightRowStride, rightColumnStride, product, rows, columns, shared, blockElements, workspace);
            return;
        }

        ChooseGatheredBlocks(rows, columns, shared, isLeftApart, isRightApart, blockElements, out var height, out var width);
        var at = workspace + AlignGathered(plan.WorkspaceBytes);
        var leftBlock = (T*)at;
        at += isLeftApart ? AlignGathered(height * shared * sizeof(T)) : 0;
        var rightBlock = (T*)at;
        at += isRightApart ? AlignGathered(width * shared * sizeof(T)) : 0;
        var productBlock = (T*)at;

        // The whole of the first matrix, where a block holds it, is
        // brought together once and its product stored where it belongs.
        var isLeftWhole = isLeftApart && height == rows;
        if (isLeftWhole)
        {
            Gather(left, leftRowStride, leftColumnStride, leftBlock, rows, shared, plan.Vectors);
        }

        for (long across = 0; across < columns; across += width)
        {
            var wide = Math.Min(width, columns - across);
            var second = right + (across * rightColumnStride);
            var secondStride = rightColumnStride;
            if (isRightApart)
            {
                Gather(second, rightRowStride, rightColumnStride, rightBlock, shared, wide, plan.Vectors);
                second = rightBlock;
                secondStride = shared;
            }

            if (!isLeftApart)
            {
                MultiplyAsPlanned(in plan, left, leftColumnStride, second, secondStride, product + (across * rows), rows, wide, shared, workspace);
                continue;
            }

            if (isLeftWhole)
            {
                MultiplyAsPlanned(in plan, leftBlock, rows, second, secondStride, product + (across * rows), rows, wide, shared, workspace);
                continue;
            }

            // A routine stores a product whose columns lie as far apart
            // as it has rows, so a block of rows has its product worked
            // out beside and copied to its rows of the whole.
            for (long top = 0; top < rows; top += height)
            {
                var tall = Math.Min(height, rows - top);
                Gather(left + (top * leftRowStride), leftRowStride, leftColumnStride, leftBlock, tall, shared, plan.Vectors);
                MultiplyAsPlanned(in plan, leftBlock, tall, second, secondStride, productBlock, tall, wide, shared, workspace);
                for (long column = 0; column < wide; column++)
                {
                    Buffer.MemoryCopy(productBlock + (column * tall), product + top + ((across + column) * rows), tall * sizeof(T), tall * sizeof(T));
                }
            }
        }
    }

    // How many rows of the first matrix and columns of the second are
    // taken at a time: all of them where the matrix's rows lie together,
    // and else as many as a block holds, one at the least.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void ChooseGatheredBlocks(long rows, long columns, long shared, bool isLeftApart, bool isRightApart, long blockElements, out long height, out long width)
    {
        // Most matrices fit a block whole, and are not to pay for a
        // division to be told so: two of them cost a product of 3 by 3
        // more than its arithmetic.
        height = !isLeftApart || rows * shared <= blockElements ? rows : Math.Clamp(blockElements / shared, 1, rows);
        width = !isRightApart || columns * shared <= blockElements ? columns : Math.Clamp(blockElements / shared, 1, columns);

        // A block of rows has a block of the product beside it, which is
        // to be no larger than the others.
        if (height < rows)
        {
            width = Math.Min(width, Math.Max(blockElements / height, 1));
        }
    }

    // Brings a block together: its rows one after another, and its
    // columns as far apart as it has rows. Every other row, and rows
    // taken backwards, are the sections a program mostly writes, and
    // are read a vector at a time and put in order there: half a cycle
    // an element where one at a time takes two, on the machine measured
    // on. The processor's own instruction for reading elements that lie
    // apart took eight. Which way is chosen here, once: chosen for each
    // column, it cost a short column more than it saved.
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static void Gather<T>(T* source, long rowStride, long columnStride, T* target, long rows, long columns, MicroKernelShape.VectorKind vectors)
        where T : unmanaged
    {
        if (Vector256.IsHardwareAccelerated && rowStride is 2 or -1 or -2)
        {
            // A product reads what is brought together in vectors as
            // wide as it takes, straight after, and a vector read from
            // what two narrower ones have just stored waits for both to
            // reach memory: an 8 by 8 by 8 product spent more on that
            // wait than on its arithmetic. So the widest are stored.
            if (sizeof(T) == sizeof(long) && rows >= Vector512<long>.Count && Avx512F.IsSupported && vectors == MicroKernelShape.VectorKind.Bits512)
            {
                GatherEightBytesWide((long*)source, rowStride, columnStride, (long*)target, rows, columns);
                return;
            }

            if (sizeof(T) == sizeof(long) && rows >= Vector256<long>.Count)
            {
                GatherEightBytes((long*)source, rowStride, columnStride, (long*)target, rows, columns);
                return;
            }

            if (sizeof(T) == sizeof(int) && rows >= Vector256<int>.Count)
            {
                GatherFourBytes((int*)source, rowStride, columnStride, (int*)target, rows, columns);
                return;
            }
        }

        for (long column = 0; column < columns; column++)
        {
            // Four at a time: read and stored one by one, the processor
            // spends more on the loop than on the elements.
            var at = source + (column * columnStride);
            var to = target + (column * rows);
            long row = 0;
            for (; row + 4 <= rows; row += 4)
            {
                var first = at[0];
                var second = at[rowStride];
                var third = at[2 * rowStride];
                var fourth = at[3 * rowStride];
                to[row] = first;
                to[row + 1] = second;
                to[row + 2] = third;
                to[row + 3] = fourth;
                at += 4 * rowStride;
            }

            for (; row < rows; row++)
            {
                to[row] = *at;
                at += rowStride;
            }
        }
    }

    // Elements of eight bytes, whatever they hold, four to a vector, of
    // columns of four rows and more. Every other element is taken from
    // two vectors that share an element, the first and third of one and
    // the second and fourth of the other, so that the last element read
    // is the last one wanted, and nothing is read that is not the
    // matrix's. The rows that fill no vector are taken as a vector that
    // ends with the column's last row, over rows taken already: one at
    // a time they cost a short column most of its time.
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static void GatherEightBytes(long* source, long rowStride, long columnStride, long* target, long rows, long columns)
    {
        const int Lanes = 4;
        var isBackwards = rowStride < 0;
        if (rowStride == -1)
        {
            var reversed = Vector256.Create(3L, 2, 1, 0);
            for (long column = 0; column < columns; column++)
            {
                var from = source + (column * columnStride) - (Lanes - 1);
                var to = target + (column * rows);
                long row = 0;
                for (; row + Lanes <= rows; row += Lanes)
                {
                    Vector256.Shuffle(Vector256.Load(from - row), reversed).Store(to + row);
                }

                if (row < rows)
                {
                    Vector256.Shuffle(Vector256.Load(from - (rows - Lanes)), reversed).Store(to + rows - Lanes);
                }
            }

            return;
        }

        // Where each vector begins from the first element wanted, and
        // which two of its elements are wanted, in order.
        var near = isBackwards ? -3 : 0;
        var far = isBackwards ? -6 : 3;
        var ofNear = isBackwards ? Vector256.Create(3L, 1, 0, 0) : Vector256.Create(0L, 2, 0, 0);
        var ofFar = isBackwards ? Vector256.Create(2L, 0, 0, 0) : Vector256.Create(1L, 3, 0, 0);
        for (long column = 0; column < columns; column++)
        {
            var from = source + (column * columnStride);
            var to = target + (column * rows);
            long row = 0;
            for (; row + Lanes <= rows; row += Lanes)
            {
                var at = from + (row * rowStride);
                Vector256.Create(Vector256.Shuffle(Vector256.Load(at + near), ofNear).GetLower(), Vector256.Shuffle(Vector256.Load(at + far), ofFar).GetLower()).Store(to + row);
            }

            if (row < rows)
            {
                var at = from + ((rows - Lanes) * rowStride);
                Vector256.Create(Vector256.Shuffle(Vector256.Load(at + near), ofNear).GetLower(), Vector256.Shuffle(Vector256.Load(at + far), ofFar).GetLower()).Store(to + rows - Lanes);
            }
        }
    }

    // The same in vectors of 512 bits, eight elements to each, of
    // columns of eight rows and more, by the processor's instruction
    // that takes any eight elements of two vectors: written with the
    // platform's own shuffle of one vector, each vector's elements were
    // checked and the halves joined, and a column waited on the one
    // before.
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static void GatherEightBytesWide(long* source, long rowStride, long columnStride, long* target, long rows, long columns)
    {
        const int Lanes = 8;
        if (rowStride == -1)
        {
            var reversed = Vector512.Create(7L, 6, 5, 4, 3, 2, 1, 0);
            for (long column = 0; column < columns; column++)
            {
                var from = source + (column * columnStride) - (Lanes - 1);
                var to = target + (column * rows);
                long row = 0;
                for (; row + Lanes <= rows; row += Lanes)
                {
                    Avx512F.PermuteVar8x64(Vector512.Load(from - row), reversed).Store(to + row);
                }

                if (row < rows)
                {
                    Avx512F.PermuteVar8x64(Vector512.Load(from - (rows - Lanes)), reversed).Store(to + rows - Lanes);
                }
            }

            return;
        }

        // Where each vector begins from the first element wanted, and
        // which elements of the two are wanted, in order, the second
        // vector's counted on from the first's eight.
        var isBackwards = rowStride < 0;
        var near = isBackwards ? -7 : 0;
        var far = isBackwards ? -14 : 7;
        var wanted = isBackwards ? Vector512.Create(7L, 5, 3, 1, 14, 12, 10, 8) : Vector512.Create(0L, 2, 4, 6, 9, 11, 13, 15);
        for (long column = 0; column < columns; column++)
        {
            var from = source + (column * columnStride);
            var to = target + (column * rows);
            long row = 0;
            for (; row + Lanes <= rows; row += Lanes)
            {
                var at = from + (row * rowStride);
                Avx512F.PermuteVar8x64x2(Vector512.Load(at + near), wanted, Vector512.Load(at + far)).Store(to + row);
            }

            if (row < rows)
            {
                var at = from + ((rows - Lanes) * rowStride);
                Avx512F.PermuteVar8x64x2(Vector512.Load(at + near), wanted, Vector512.Load(at + far)).Store(to + rows - Lanes);
            }
        }
    }

    // Elements of four bytes, eight to a vector, as of eight bytes.
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static void GatherFourBytes(int* source, long rowStride, long columnStride, int* target, long rows, long columns)
    {
        const int Lanes = 8;
        var isBackwards = rowStride < 0;
        if (rowStride == -1)
        {
            var reversed = Vector256.Create(7, 6, 5, 4, 3, 2, 1, 0);
            for (long column = 0; column < columns; column++)
            {
                var from = source + (column * columnStride) - (Lanes - 1);
                var to = target + (column * rows);
                long row = 0;
                for (; row + Lanes <= rows; row += Lanes)
                {
                    Vector256.Shuffle(Vector256.Load(from - row), reversed).Store(to + row);
                }

                if (row < rows)
                {
                    Vector256.Shuffle(Vector256.Load(from - (rows - Lanes)), reversed).Store(to + rows - Lanes);
                }
            }

            return;
        }

        var near = isBackwards ? -7 : 0;
        var far = isBackwards ? -14 : 7;
        var ofNear = isBackwards ? Vector256.Create(7, 5, 3, 1, 0, 0, 0, 0) : Vector256.Create(0, 2, 4, 6, 0, 0, 0, 0);
        var ofFar = isBackwards ? Vector256.Create(6, 4, 2, 0, 0, 0, 0, 0) : Vector256.Create(1, 3, 5, 7, 0, 0, 0, 0);
        for (long column = 0; column < columns; column++)
        {
            var from = source + (column * columnStride);
            var to = target + (column * rows);
            long row = 0;
            for (; row + Lanes <= rows; row += Lanes)
            {
                var at = from + (row * rowStride);
                Vector256.Create(Vector256.Shuffle(Vector256.Load(at + near), ofNear).GetLower(), Vector256.Shuffle(Vector256.Load(at + far), ofFar).GetLower()).Store(to + row);
            }

            if (row < rows)
            {
                var at = from + ((rows - Lanes) * rowStride);
                Vector256.Create(Vector256.Shuffle(Vector256.Load(at + near), ofNear).GetLower(), Vector256.Shuffle(Vector256.Load(at + far), ofFar).GetLower()).Store(to + rows - Lanes);
            }
        }
    }

    // The plan's routine on one block. Not written in line: the entry it
    // calls is, and is long.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void MultiplyAsPlanned<T>(in MatrixProductPlan plan, T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long rows, long columns, long shared, byte* workspace)
        where T : unmanaged, INumber<T> =>
        MultiplyMatrices(plan, left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, workspace);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static long AlignGathered(long bytes) => (bytes + GatheredCacheLine - 1) / GatheredCacheLine * GatheredCacheLine;

    /// <content>
    /// The product of matrices whose rows lie apart, one element at a
    /// time and read where they lie.
    /// </content>
    internal static partial class Scalar
    {
        /// <summary>Gives the product of two matrices one element at a time, as <see cref="MultiplyMatrices{T, TArithmetic}(T*, long, T*, long, T*, long, long, long)"/> gives it, the rows of either lying any whole number of elements apart.</summary>
        /// <typeparam name="T">The type of an element.</typeparam>
        /// <typeparam name="TArithmetic">The arithmetic each product and sum is taken in.</typeparam>
        /// <param name="left">The first element of the first matrix.</param>
        /// <param name="leftRowStride">How many elements lie from one row of the first matrix to the next.</param>
        /// <param name="leftColumnStride">How many elements lie from one column of the first matrix to the next.</param>
        /// <param name="right">The first element of the second matrix.</param>
        /// <param name="rightRowStride">How many elements lie from one row of the second matrix to the next.</param>
        /// <param name="rightColumnStride">How many elements lie from one column of the second matrix to the next.</param>
        /// <param name="product">The first element of the product, whose elements lie one after another, column after column.</param>
        /// <param name="rows">How many rows the first matrix and the product have.</param>
        /// <param name="columns">How many columns the second matrix and the product have.</param>
        /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
        public static void MultiplyMatricesApart<T, TArithmetic>(T* left, long leftRowStride, long leftColumnStride, T* right, long rightRowStride, long rightColumnStride, T* product, long rows, long columns, long shared)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IKernelArithmetic<T>
        {
            for (long column = 0; column < columns; column++)
            {
                var second = right + (column * rightColumnStride);
                for (long row = 0; row < rows; row++)
                {
                    var first = left + (row * leftRowStride);
                    var sum = T.Zero;
                    for (long step = 0; step < shared; step++)
                    {
                        sum = TArithmetic.MultiplyAdd(first[step * leftColumnStride], second[step * rightRowStride], sum);
                    }

                    product[row + (column * rows)] = sum;
                }
            }
        }
    }

    /// <content>
    /// A long sum whose blocks are added with their errors, of matrices
    /// whose rows lie apart.
    /// </content>
    internal static partial class Simd
    {
        /// <summary>Gives how many bytes of workspace <see cref="MultiplyOrderedCompensatedApart{T}"/> wants: the two matrices beside the product, and the most a block of the sum wants.</summary>
        /// <typeparam name="T">The type of an element.</typeparam>
        /// <param name="plan">The plan made for these sizes, whose routine is the compensated one.</param>
        /// <param name="leftRowStride">How many elements lie from one row of the first matrix to the next.</param>
        /// <param name="rightRowStride">How many elements lie from one row of the second matrix to the next.</param>
        /// <param name="rows">How many rows the first matrix and the product have.</param>
        /// <param name="columns">How many columns the second matrix and the product have.</param>
        /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
        /// <param name="blockElements">How many elements of a matrix are brought together at a time.</param>
        /// <returns>The bytes, a whole number of lines of the cache.</returns>
        internal static long GetCompensatedApartWorkspaceBytes<T>(in MatrixProductPlan plan, long leftRowStride, long rightRowStride, long rows, long columns, long shared, long blockElements)
            where T : unmanaged, INumber<T>
        {
            // Every block is as deep as the order says but the last, which
            // may want more for being planned another way.
            var plain = plan.Order with { CompensationBlockCount = 0 };
            var depth = Math.Min(plan.Order.BlockDepth, shared);
            var last = shared % plan.Order.BlockDepth;
            var ofBlocks = GetGatheredWorkspaceBytes<T>(PlanOrdered<T>(rows, columns, depth, plain, (int)plan.Vectors), leftRowStride, rightRowStride, rows, columns, depth, blockElements);
            if (last > 0)
            {
                ofBlocks = Math.Max(ofBlocks, GetGatheredWorkspaceBytes<T>(PlanOrdered<T>(rows, columns, last, plain, (int)plan.Vectors), leftRowStride, rightRowStride, rows, columns, last, blockElements));
            }

            return (2 * Align(rows * columns * sizeof(T))) + Align(ofBlocks);
        }

        /// <summary>Gives the product of two matrices whose rows lie apart, each sum's blocks added with their errors, as <see cref="MultiplyOrderedCompensated{T, TArithmetic}"/> gives it of rows that lie together.</summary>
        /// <typeparam name="T">The type of an element.</typeparam>
        /// <param name="plan">The plan made for these sizes, whose routine is the compensated one.</param>
        /// <param name="left">The first element of the first matrix.</param>
        /// <param name="leftRowStride">How many elements lie from one row of the first matrix to the next.</param>
        /// <param name="leftColumnStride">How many elements lie from one column of the first matrix to the next.</param>
        /// <param name="right">The first element of the second matrix.</param>
        /// <param name="rightRowStride">How many elements lie from one row of the second matrix to the next.</param>
        /// <param name="rightColumnStride">How many elements lie from one column of the second matrix to the next.</param>
        /// <param name="product">The first element of the product, whose elements lie one after another, column after column.</param>
        /// <param name="rows">How many rows the first matrix and the product have.</param>
        /// <param name="columns">How many columns the second matrix and the product have.</param>
        /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
        /// <param name="blockElements">How many elements of a matrix are brought together at a time.</param>
        /// <param name="workspace">Memory of <see cref="GetCompensatedApartWorkspaceBytes{T}"/> bytes, on a line of the cache.</param>
        internal static void MultiplyOrderedCompensatedApart<T>(in MatrixProductPlan plan, T* left, long leftRowStride, long leftColumnStride, T* right, long rightRowStride, long rightColumnStride, T* product, long rows, long columns, long shared, long blockElements, byte* workspace)
            where T : unmanaged, INumber<T>
        {
            var order = plan.Order;
            var count = rows * columns;
            var matrix = Align(count * sizeof(T));
            var sums = (T*)workspace;
            var errors = (T*)(workspace + matrix);
            var ofBlocks = workspace + (2 * matrix);
            var plain = order with { CompensationBlockCount = 0 };
            for (long first = 0; first < shared; first += order.BlockDepth)
            {
                // A block is planned as the product of its depth that it
                // is: the order is the whole sum's, and a block's part of
                // it goes by the block's own length.
                var depth = Math.Min(order.BlockDepth, shared - first);
                var block = PlanOrdered<T>(rows, columns, depth, plain, (int)plan.Vectors);
                MultiplyGathered(in block, left + (first * leftColumnStride), leftRowStride, leftColumnStride, right + (first * rightRowStride), rightRowStride, rightColumnStride, first == 0 ? product : sums, rows, columns, depth, blockElements, ofBlocks);
                if (first == 0)
                {
                    NativeMemory.Clear(errors, (nuint)(count * sizeof(T)));
                }
                else
                {
                    AddWithErrors(product, sums, errors, count);
                }
            }

            // An infinity or a not-a-number is given as it is, as of rows
            // that lie together.
            for (long index = 0; index < count; index++)
            {
                if (T.IsFinite(product[index]))
                {
                    product[index] += errors[index];
                }
            }
        }
    }
}
