// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Fortrania.Runtime;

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
internal static unsafe partial class FortranKernel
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
        GetGatheredWorkspaceBytes<T>(plan, leftRowStride, rightRowStride, rows, columns, shared, GatheredBlockBytes / sizeof(T));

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
        MultiplyGathered(plan, left, leftRowStride, leftColumnStride, right, rightRowStride, rightColumnStride, product, rows, columns, shared, GatheredBlockBytes / sizeof(T), workspace);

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
    internal static long GetGatheredWorkspaceBytes<T>(MatrixProductPlan plan, long leftRowStride, long rightRowStride, long rows, long columns, long shared, long blockElements)
        where T : unmanaged, INumber<T>
    {
        var isLeftApart = leftRowStride != 1 && rows > 1;
        var isRightApart = rightRowStride != 1 && shared > 1;
        if (rows <= 0 || columns <= 0 || shared <= 0 || (!isLeftApart && !isRightApart))
        {
            return plan.WorkspaceBytes;
        }

        // A packed product needs no more than its plan asks: its packing
        // reads with the step.
        if (plan.Routine is MatrixProductRoutine.Packed or MatrixProductRoutine.OrderedPacked)
        {
            return plan.WorkspaceBytes;
        }

        if (plan.Routine == MatrixProductRoutine.OrderedCompensated)
        {
            return Simd.GetCompensatedApartWorkspaceBytes<T>(plan, leftRowStride, rightRowStride, rows, columns, shared, blockElements);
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
    internal static void MultiplyGathered<T>(MatrixProductPlan plan, T* left, long leftRowStride, long leftColumnStride, T* right, long rightRowStride, long rightColumnStride, T* product, long rows, long columns, long shared, long blockElements, byte* workspace)
        where T : unmanaged, INumber<T>
    {
        // One row has no next row to lie apart from, nor has one product
        // in each sum a next row of the second matrix.
        var isLeftApart = leftRowStride != 1 && rows > 1;
        var isRightApart = rightRowStride != 1 && shared > 1;
        if (rows <= 0 || columns <= 0 || shared <= 0 || (!isLeftApart && !isRightApart))
        {
            MultiplyAsPlanned(plan, left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, workspace);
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

        // A long sum is taken a block of its depth at a time, each block's
        // sums added with their errors: each block is a product of its
        // own, packed or brought together as any other.
        if (plan.Routine == MatrixProductRoutine.OrderedCompensated)
        {
            Simd.MultiplyOrderedCompensatedApart(plan, left, leftRowStride, leftColumnStride, right, rightRowStride, rightColumnStride, product, rows, columns, shared, blockElements, workspace);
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
            Gather(left, leftRowStride, leftColumnStride, leftBlock, rows, shared);
        }

        for (long across = 0; across < columns; across += width)
        {
            var wide = Math.Min(width, columns - across);
            var second = right + (across * rightColumnStride);
            var secondStride = rightColumnStride;
            if (isRightApart)
            {
                Gather(second, rightRowStride, rightColumnStride, rightBlock, shared, wide);
                second = rightBlock;
                secondStride = shared;
            }

            if (!isLeftApart)
            {
                MultiplyAsPlanned(plan, left, leftColumnStride, second, secondStride, product + (across * rows), rows, wide, shared, workspace);
                continue;
            }

            if (isLeftWhole)
            {
                MultiplyAsPlanned(plan, leftBlock, rows, second, secondStride, product + (across * rows), rows, wide, shared, workspace);
                continue;
            }

            // A routine stores a product whose columns lie as far apart
            // as it has rows, so a block of rows has its product worked
            // out beside and copied to its rows of the whole.
            for (long top = 0; top < rows; top += height)
            {
                var tall = Math.Min(height, rows - top);
                Gather(left + (top * leftRowStride), leftRowStride, leftColumnStride, leftBlock, tall, shared);
                MultiplyAsPlanned(plan, leftBlock, tall, second, secondStride, productBlock, tall, wide, shared, workspace);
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
    // columns as far apart as it has rows.
    private static void Gather<T>(T* source, long rowStride, long columnStride, T* target, long rows, long columns)
        where T : unmanaged
    {
        for (long column = 0; column < columns; column++)
        {
            var from = source + (column * columnStride);
            var to = target + (column * rows);
            for (long row = 0; row < rows; row++)
            {
                to[row] = from[row * rowStride];
            }
        }
    }

    // The plan's routine on one block. Not written in line: the entry it
    // calls is, and is long.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void MultiplyAsPlanned<T>(MatrixProductPlan plan, T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long rows, long columns, long shared, byte* workspace)
        where T : unmanaged, INumber<T> =>
        MultiplyMatrices(plan, left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, workspace);

    private static long AlignGathered(long bytes) => (bytes + GatheredCacheLine - 1) / GatheredCacheLine * GatheredCacheLine;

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
        internal static long GetCompensatedApartWorkspaceBytes<T>(MatrixProductPlan plan, long leftRowStride, long rightRowStride, long rows, long columns, long shared, long blockElements)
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
        internal static void MultiplyOrderedCompensatedApart<T>(MatrixProductPlan plan, T* left, long leftRowStride, long leftColumnStride, T* right, long rightRowStride, long rightColumnStride, T* product, long rows, long columns, long shared, long blockElements, byte* workspace)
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
                MultiplyGathered(block, left + (first * leftColumnStride), leftRowStride, leftColumnStride, right + (first * rightRowStride), rightRowStride, rightColumnStride, first == 0 ? product : sums, rows, columns, depth, blockElements, ofBlocks);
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
