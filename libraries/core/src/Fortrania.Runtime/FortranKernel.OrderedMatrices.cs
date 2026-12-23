// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace Fortrania.Runtime;

/// <content>
/// <c>MATMUL</c> with each element's sum taken in a
/// <see cref="SummationOrder"/>, on each backend.
/// </content>
internal static unsafe partial class FortranKernel
{
    /// <content>
    /// <c>MATMUL</c> in an order: packed, and taken by the micro-kernels
    /// written for orders.
    /// </content>
    internal static partial class Simd
    {
        // The rows of the first matrix a block takes here: with a block of
        // 256 of the shared dimension, half of a second cache of a megabyte,
        // which was the faster against 512 beside two libraries of linear
        // algebra.
        private const long OrderedBlockHeight = 256;

        // The bytes of a line of the cache, which the packed areas start on.
        private const int CacheLine = 64;

        // How many products a product of matrices takes before packing pays
        // for itself where sums follow an order; below it, the plain loops
        // or small tiles read the matrices where they lie. In vectors of
        // 512 bits, 176 a side: the 128 found for the tiles stood when
        // the loops took the sizes below it and a first matrix was copied
        // onto the cache's lines, and packing then took a fifth to a
        // quarter longer than the loops from 130 to 160 a side, and a
        // tenth longer than the tiles. Past 176 the tiles fall behind
        // packing, by a tenth at 188, and the loops are level with it to
        // 216. Narrower vectors keep what was found for them, not
        // measured again.
        private const long OrderedPackingVolumeWide = 176L * 176 * 176;
        private const long OrderedPackingVolumeNarrower = 128L * 128 * 128;

        // How many products a product of matrices takes at most to be taken
        // by plain loops, where its order allows: below it the tiles cost
        // more to set up than they gain.
        private const long OrderedSmallVolume = 24L * 24 * 24;

        // How many elements of padded rows the small tiles keep on the stack.
        private const int PaddedLimit = 4096;

        // How many elements a product may have and still take tiers of
        // several groups, or a cascade of many parts, by plain loops.
        // Measured against the small tiles, a cascade of parts of eight:
        // a third of their time at 3 by 3 elements of 64 products and at
        // 4 by 4 of 128, and one element in a quarter; but 1.7 times
        // theirs at 8 by 8 of 32 and of 128.
        private const long FewElements = 16;

        // How many elements a product may have and take a sum of several
        // blocks by plain loops, a block at a time: each block's sums but
        // the first's are kept on the stack before they are added.
        private const long SmallBlocksElements = 1024;

        // The levels a cascade's count of parts can carry to.
        private const int FoldLevels = 64;

        // The lanes of the one order in stripes that has a routine here.
        private const int StripeLanes = 8;

        /// <summary>Gives the product of two matrices, each element's sum taken in the order given, with the vectors of the platform.</summary>
        /// <typeparam name="T">The type of an element, one the platform's vectors take.</typeparam>
        /// <typeparam name="TArithmetic">The arithmetic each product and sum is taken in.</typeparam>
        /// <param name="left">The first element of the first matrix, whose rows lie one after another.</param>
        /// <param name="leftColumnStride">How many elements lie from one column of the first matrix to the next.</param>
        /// <param name="right">The first element of the second matrix, whose rows lie one after another.</param>
        /// <param name="rightColumnStride">How many elements lie from one column of the second matrix to the next.</param>
        /// <param name="product">The first element of the product, whose elements lie one after another, column after column; it shares no storage with either matrix.</param>
        /// <param name="rows">How many rows the first matrix and the product have.</param>
        /// <param name="columns">How many columns the second matrix and the product have.</param>
        /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
        /// <param name="order">The order of each element's sum; of parts, tiers or a cascade, not compensated.</param>
        /// <param name="maxVectorBitWidth">The most bits a vector may have: what the workspace was sized by, since a plan of wider vectors may want more of it.</param>
        /// <param name="workspace">Memory of as many bytes as <see cref="PlanOrdered{T}"/> asks for these sizes, this order and these vectors, on a line of the cache; nothing where it asks for none.</param>
        public static void MultiplyMatrices<T, TArithmetic>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long rows, long columns, long shared, SummationOrder order, int maxVectorBitWidth, byte* workspace)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
        {
            var plan = PlanOrdered<T>(rows, columns, shared, order, maxVectorBitWidth);
            if (plan.Routine == MatrixProductRoutine.Dot2)
            {
                MultiplyDot2<T, TArithmetic>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, plan.Vectors, workspace);
            }
            else if (plan.Routine == MatrixProductRoutine.OrderedCompensated)
            {
                MultiplyOrderedCompensated<T, TArithmetic>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, order, plan.Vectors, workspace);
            }
            else if (plan.Routine == MatrixProductRoutine.OrderedStriped)
            {
                MultiplyStriped<T, TArithmetic>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, order, plan.Vectors, FortranKernelVectors.HasThirtyTwoRegisters);
            }
            else if (plan.Routine == MatrixProductRoutine.OrderedTiny)
            {
                Scalar.MultiplyMatrices<T, TArithmetic>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared);
            }
            else if (plan.Routine == MatrixProductRoutine.OrderedTinyInParts)
            {
                MultiplyTinyInParts<T, TArithmetic>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, order.PartLength);
            }
            else if (plan.Routine == MatrixProductRoutine.OrderedRowInOrder)
            {
                MultiplyRowInOrder<T, TArithmetic>(left, leftColumnStride, right, rightColumnStride, product, columns, shared, order.PartLength > 0 ? order.PartLength : Math.Max(shared, 1));
            }
            else if (plan.Routine == MatrixProductRoutine.OrderedColumnByRow)
            {
                MultiplyColumnByRow<T, TArithmetic>(left, right, rightColumnStride, product, rows, columns, plan.Vectors);
            }
            else if (plan.Routine == MatrixProductRoutine.OrderedScalar)
            {
                Scalar.MultiplyMatrices<T, TArithmetic>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, order);
            }
            else if (plan.Routine == MatrixProductRoutine.OrderedSmall)
            {
                MultiplyOrderedSmall<T, TArithmetic>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, order, plan.Vectors);
            }
            else if (plan.Routine == MatrixProductRoutine.OrderedPacked)
            {
                MultiplyOrdered<T, TArithmetic>(left, 1, leftColumnStride, right, 1, rightColumnStride, product, rows, columns, shared, order, plan.Vectors, workspace);
            }
            else
            {
                MultiplyOrderedInPlace<T, TArithmetic>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, order, plan.Vectors);
            }
        }

        /// <summary>Plans a product of matrices whose sums follow an order: small tiles over the matrices where they lie, or packing, for one large enough to pay for it.</summary>
        /// <typeparam name="T">The type of an element, one the platform's vectors take.</typeparam>
        /// <param name="rows">How many rows the first matrix and the product have.</param>
        /// <param name="columns">How many columns the second matrix and the product have.</param>
        /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
        /// <param name="order">The order of each element's sum.</param>
        /// <param name="maxVectorBitWidth">The most bits a vector may have.</param>
        /// <returns>The plan, with the bytes of workspace its routine wants.</returns>
        internal static MatrixProductPlan PlanOrdered<T>(long rows, long columns, long shared, SummationOrder order, int maxVectorBitWidth)
            where T : unmanaged, INumber<T>
        {
            var vectors = FortranKernelVectors.ChooseKind<T>(maxVectorBitWidth);
            if (order.Kind == SummationKind.Compensated)
            {
                return new(MatrixProductRoutine.Dot2, order, vectors, GetDot2WorkspaceBytes<T>(rows, columns));
            }

            vectors = NarrowToRows<T>(vectors, rows);

            if (order.Kind == SummationKind.Stripes)
            {
                // Eight lanes in one block is what the levels come to and
                // what there is a routine for; any other the scalar
                // backend takes, which defines them all.
                return IsEightLanesInOneBlock(order, shared)
                    ? new(MatrixProductRoutine.OrderedStriped, order, vectors, 0)
                    : new(MatrixProductRoutine.OrderedScalar, order, default, 0);
            }

            if (order.IsCompensatedOver(shared) && rows > 0 && columns > 0)
            {
                // The sums of a block, the errors, and what the routine that
                // takes a block wants, which is most for a whole block.
                var matrix = Align(rows * columns * sizeof(T));
                var block = PlanOrdered<T>(rows, columns, order.BlockDepth, order with { CompensationBlockCount = 0 }, maxVectorBitWidth);
                return new(MatrixProductRoutine.OrderedCompensated, order, vectors, (2 * matrix) + block.WorkspaceBytes);
            }

            if (shared == 1 && rows >= ColumnByRowRows && IsOneBlock(order, shared))
            {
                return new(MatrixProductRoutine.OrderedColumnByRow, order, vectors, 0);
            }

            // The smallest products go one element at a time, where the
            // order is its parts in turn; and a product of one row of such
            // an order takes eight columns at a time, as strict arithmetic
            // does.
            if (rows * columns * shared <= TinyVolume && IsPartsInTurn(order, shared))
            {
                // A sum no longer than a part is one sum from end to end,
                // which the scalar backend's plainest loop gives.
                return new(order.PartLength == 0 || shared <= order.PartLength ? MatrixProductRoutine.OrderedTiny : MatrixProductRoutine.OrderedTinyInParts, order, vectors, 0);
            }

            if (rows == 1 && shared > 1 && IsPartsInTurn(order, shared))
            {
                return new(MatrixProductRoutine.OrderedRowInOrder, order, vectors, 0);
            }

            // A sum of one product is that product added to zero in every
            // order of one block, so a column by a row has one routine.
            if (shared == 1 && IsOneBlock(order, shared))
            {
                return new(MatrixProductRoutine.OrderedColumnByRow, order, vectors, 0);
            }

            // Plain loops for a very small product: wherever the order is
            // its parts in turn; and for any other order of one block
            // where the product has few elements, since the tiles spend
            // most of such a product's time setting up.
            var isForLoops = IsPartsInTurn(order, shared) || IsBlocksOfPartsInTurn(order, rows, columns, shared);
            if (rows * columns * shared <= OrderedSmallVolume
                && (isForLoops || (rows * columns <= FewElements && IsOneBlock(order, shared))))
            {
                return new(MatrixProductRoutine.OrderedSmall, order, vectors, GetOnLinesWorkspaceBytes<T>(rows, columns, shared, FewestColumnsForAFusedCopy, vectors));
            }

            // With registers for eight sums and their rows, the plain
            // loops keep eight under way, and were faster than the small
            // tiles up to where packing begins: seven tenths of their
            // time at 32 a side, 0.85 at 64, and a few hundredths under
            // theirs at 96 and at 128.
            var packingVolume = vectors == MicroKernelShape.VectorKind.Bits512 ? OrderedPackingVolumeWide : OrderedPackingVolumeNarrower;
            if (FortranKernelVectors.HasThirtyTwoRegisters && rows * columns * shared < packingVolume && isForLoops)
            {
                return new(MatrixProductRoutine.OrderedSmall, order, vectors, GetOnLinesWorkspaceBytes<T>(rows, columns, shared, FewestColumnsForAFusedCopy, vectors));
            }

            return rows * columns * shared >= packingVolume
                ? new(MatrixProductRoutine.OrderedPacked, order, vectors, GetOrderedWorkspaceBytes<T>(rows, columns, shared, order, vectors))
                : new(MatrixProductRoutine.OrderedInPlace, order, vectors, GetOnLinesWorkspaceBytes<T>(rows, columns, shared, FewestColumnsForAFusedCopy, vectors));
        }

        // The vectors for a product of so few rows that they fill a
        // narrower vector exactly and a wider one by half or less: the
        // narrower, whose loops then read the rows where they lie with
        // every sum they can keep under way. In the wider the rows were
        // one vector padded with zeros: four rows of doubles by eight
        // columns took five times as long so, and eight rows of singles
        // twice. With rows between, the wider was the faster under its
        // mask, so those keep it. A width changes no bit.
        private static MicroKernelShape.VectorKind NarrowToRows<T>(MicroKernelShape.VectorKind vectors, long rows)
        {
            if (vectors == MicroKernelShape.VectorKind.Bits512 && rows == Vector256<T>.Count)
            {
                return MicroKernelShape.VectorKind.Bits256;
            }

            return vectors != MicroKernelShape.VectorKind.Bits128 && rows == Vector128<T>.Count
                ? MicroKernelShape.VectorKind.Bits128
                : vectors;
        }

        /// <summary>Gives how many bytes of workspace <see cref="MultiplyOrdered{T, TArithmetic}"/> wants for a product of these sizes in this order.</summary>
        /// <typeparam name="T">The type of an element, one the platform's vectors take.</typeparam>
        /// <param name="rows">How many rows the first matrix and the product have.</param>
        /// <param name="columns">How many columns the second matrix and the product have.</param>
        /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
        /// <param name="order">The order of each element's sum.</param>
        /// <param name="vectors">The vectors the micro-kernels work in.</param>
        /// <returns>The bytes, a whole number of lines of the cache.</returns>
        internal static long GetOrderedWorkspaceBytes<T>(long rows, long columns, long shared, SummationOrder order, MicroKernelShape.VectorKind vectors)
            where T : unmanaged, INumber<T>
        {
            if (rows <= 0 || columns <= 0 || shared <= 0)
            {
                return 0;
            }

            var areas = GetOrderedAreas<T>(rows, columns, shared, order, vectors);
            return areas.Left + areas.Right + areas.Scratch + areas.Edge;
        }

        // The bytes of each area of the workspace, in the order they lie in:
        // a block of the first matrix packed, with a panel more for rows
        // padded; a block of the second; what the micro-kernels hold of a
        // tile's sums, for a cascade a tile for every level its parts can
        // carry to and for tiers a group's and a block's; and a tile of the
        // product for an edge.
        private static (long Left, long Right, long Scratch, long Edge) GetOrderedAreas<T>(long rows, long columns, long shared, SummationOrder order, MicroKernelShape.VectorKind vectors)
            where T : unmanaged, INumber<T>
        {
            var tile = GetTile(MicroKernelShape.OrderedTiles, vectors);
            var lanes = MicroKernelShape.GetLaneCount<T>(vectors);
            var tall = tile.Rows * lanes;
            var wide = tile.Columns;
            var deepest = checked((int)Math.Min(order.BlockDepth > 0 ? order.BlockDepth : shared, shared));
            var part = order.PartLength > 0 ? Math.Min(order.PartLength, deepest) : deepest;
            var levels = order.Kind == SummationKind.Cascade ? BitOperations.Log2((uint)((deepest + part - 1) / part)) + 2 : 2;
            var blockHeight = Math.Max(tall, OrderedBlockHeight / tall * tall);
            var panels = (Math.Min(BlockWidth, columns) + wide - 1) / wide;
            return (
                Align((Math.Min(blockHeight, rows) + tall) * deepest * sizeof(T)),
                Align(panels * wide * deepest * sizeof(T)),
                Align((long)levels * tile.Rows * wide * lanes * sizeof(T)),
                Align((long)tall * wide * sizeof(T)));
        }

        /// <summary>Gives the product of two matrices in an order whose blocks are added with their rounding errors kept: each block's sums taken by the routine that would take them alone, then added to the product by Knuth's TwoSum, the errors gathered beside it and added at the end.</summary>
        /// <typeparam name="T">The type of an element, one the platform's vectors take.</typeparam>
        /// <typeparam name="TArithmetic">The arithmetic each product and sum is taken in.</typeparam>
        /// <param name="left">The first element of the first matrix, whose rows lie one after another.</param>
        /// <param name="leftColumnStride">How many elements lie from one column of the first matrix to the next.</param>
        /// <param name="right">The first element of the second matrix, whose rows lie one after another.</param>
        /// <param name="rightColumnStride">How many elements lie from one column of the second matrix to the next.</param>
        /// <param name="product">The first element of the product, whose elements lie one after another, column after column; it shares no storage with either matrix.</param>
        /// <param name="rows">How many rows the first matrix and the product have.</param>
        /// <param name="columns">How many columns the second matrix and the product have.</param>
        /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
        /// <param name="order">An order that is compensated over a sum of this length.</param>
        /// <param name="workspace">Memory of the bytes <see cref="PlanOrdered{T}"/> asks for these sizes and this order, on a line of the cache.</param>
        /// <remarks>
        /// The adding is here and not in the micro-kernels, which would
        /// read and write the product and its errors once where this does
        /// so twice: simpler by far, every path serving unchanged, and to
        /// be moved there if the cost, measured, asks for it.
        /// </remarks>
        internal static void MultiplyOrderedCompensated<T, TArithmetic>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long rows, long columns, long shared, SummationOrder order, MicroKernelShape.VectorKind vectors, byte* workspace)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
        {
            if (rows <= 0 || columns <= 0)
            {
                return;
            }

            var count = rows * columns;
            var matrix = Align(count * sizeof(T));
            var sums = (T*)workspace;
            var errors = (T*)(workspace + matrix);
            var ofBlocks = workspace + (2 * matrix);
            var plain = order with { CompensationBlockCount = 0 };
            for (long first = 0; first < shared; first += order.BlockDepth)
            {
                // The first block's sums are the product so far, with no
                // error; each later block's are taken apart and added.
                var depth = Math.Min(order.BlockDepth, shared - first);

                // In the vectors the plan was made with and no wider: the
                // workspace is what a block of those wants, and a block
                // planned for the widest the process has wrote past it.
                MultiplyMatrices<T, TArithmetic>(left + (first * leftColumnStride), leftColumnStride, right + first, rightColumnStride, first == 0 ? product : sums, rows, columns, depth, plain, (int)vectors, ofBlocks);
                if (first == 0)
                {
                    NativeMemory.Clear(errors, (nuint)(count * sizeof(T)));
                }
                else
                {
                    AddWithErrors(product, sums, errors, count);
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

        // Adds a block's sums to the product, each addition's own rounding
        // error worked out and added to the errors so far: element by
        // element, so a vector of them gives each the scalar's bits.
        private static void AddWithErrors<T>(T* product, T* sums, T* errors, long count)
            where T : unmanaged, INumber<T>
        {
            long index = 0;
            for (; index + Vector<T>.Count <= count; index += Vector<T>.Count)
            {
                var before = Vector.Load(product + index);
                var ofBlock = Vector.Load(sums + index);
                var after = before + ofBlock;
                var added = after - before;
                (Vector.Load(errors + index) + ((before - (after - added)) + (ofBlock - added))).Store(errors + index);
                after.Store(product + index);
            }

            for (; index < count; index++)
            {
                var before = product[index];
                var ofBlock = sums[index];
                var after = before + ofBlock;
                var added = after - before;
                errors[index] += (before - (after - added)) + (ofBlock - added);
                product[index] = after;
            }
        }

        /// <summary>Says whether a sum of this length in this order is one block of parts, tiers or a cascade: what <c>MultiplyOrderedSmall</c> takes.</summary>
        /// <param name="order">The order.</param>
        /// <param name="shared">How many products the sum has.</param>
        /// <returns>Whether the sum is no longer than a block of the order, and the order one of those three kinds.</returns>
        internal static bool IsOneBlock(SummationOrder order, long shared) =>
            order.Kind is SummationKind.Parts or SummationKind.Tiers or SummationKind.Cascade && (order.BlockDepth == 0 || shared <= order.BlockDepth);

        /// <summary>Says whether a sum of this length in this order is its parts added one after another, and nothing more: one block, and within it one group of tiers, or the three parts at most that a cascade folds in that order.</summary>
        /// <param name="order">The order.</param>
        /// <param name="shared">How many products the sum has.</param>
        /// <returns>Whether the plainest of the small product's loops give the order's bits for such a sum.</returns>
        internal static bool IsPartsInTurn(SummationOrder order, long shared)
        {
            if (order.BlockDepth > 0 && shared > order.BlockDepth)
            {
                return false;
            }

            return order.Kind switch
            {
                SummationKind.Parts => true,
                SummationKind.Tiers => shared <= order.GroupLength,
                SummationKind.Cascade => shared <= 3L * order.PartLength,
                _ => false,
            };
        }

        /// <summary>Says whether a sum of this length in this order is several blocks, each its parts added one after another, of a product of few enough elements: what <c>MultiplyOrderedSmall</c> takes a block at a time.</summary>
        /// <param name="order">The order.</param>
        /// <param name="rows">How many rows the product has.</param>
        /// <param name="columns">How many columns the product has.</param>
        /// <param name="shared">How many products each sum has.</param>
        /// <returns>Whether the plain loops take it, block after block.</returns>
        internal static bool IsBlocksOfPartsInTurn(SummationOrder order, long rows, long columns, long shared) =>
            order.BlockDepth > 0 && shared > order.BlockDepth && rows * columns <= SmallBlocksElements && IsPartsInTurn(order, order.BlockDepth);

        /// <summary>Says whether a sum of this length in this order is one part and nothing more: one sum from end to end, as a sum nobody ordered is.</summary>
        /// <param name="order">The order.</param>
        /// <param name="shared">How many products the sum has.</param>
        /// <returns>Whether the order is its parts in turn for such a sum, and the sum no longer than a part.</returns>
        internal static bool IsOnePart(SummationOrder order, long shared) =>
            IsPartsInTurn(order, shared) && (order.PartLength == 0 || shared <= order.PartLength);

        /// <summary>Gives a very small product of two matrices in the order given, where the order is its parts added one after another: plain loops, a vector of rows at a time, with no tile, no scratch and nothing to set up, which were most of such a product's time; the rows that fill no vector under a mask, where the processor has one.</summary>
        /// <typeparam name="T">The type of an element, one the platform's vectors take.</typeparam>
        /// <typeparam name="TArithmetic">The arithmetic each product and sum is taken in.</typeparam>
        /// <param name="left">The first element of the first matrix, whose rows lie one after another.</param>
        /// <param name="leftColumnStride">How many elements lie from one column of the first matrix to the next.</param>
        /// <param name="right">The first element of the second matrix, whose rows lie one after another.</param>
        /// <param name="rightColumnStride">How many elements lie from one column of the second matrix to the next.</param>
        /// <param name="product">The first element of the product, whose elements lie one after another, column after column; it shares no storage with either matrix.</param>
        /// <param name="rows">How many rows the first matrix and the product have.</param>
        /// <param name="columns">How many columns the second matrix and the product have.</param>
        /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
        /// <param name="order">An order that <see cref="IsPartsInTurn"/> holds of for this length.</param>
        /// <param name="vectors">The widest vectors the plan takes; the tests take each, whatever the platform has.</param>
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        internal static void MultiplyOrderedSmall<T, TArithmetic>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long rows, long columns, long shared, SummationOrder order, MicroKernelShape.VectorKind vectors)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T> =>
            MultiplyOrderedSmall<T, TArithmetic>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, order, vectors, FortranKernelVectors.HasThirtyTwoRegisters);

        /// <summary>Gives a very small product of two matrices in the order given, by plain loops, with the rows taken two vectors at a time or one as it is told.</summary>
        /// <typeparam name="T">The type of an element, one the platform's vectors take.</typeparam>
        /// <typeparam name="TArithmetic">The arithmetic each product and sum is taken in.</typeparam>
        /// <param name="left">The first element of the first matrix, whose rows lie one after another.</param>
        /// <param name="leftColumnStride">How many elements lie from one column of the first matrix to the next.</param>
        /// <param name="right">The first element of the second matrix, whose rows lie one after another.</param>
        /// <param name="rightColumnStride">How many elements lie from one column of the second matrix to the next.</param>
        /// <param name="product">The first element of the product, whose elements lie one after another, column after column; it shares no storage with either matrix.</param>
        /// <param name="rows">How many rows the first matrix and the product have.</param>
        /// <param name="columns">How many columns the second matrix and the product have.</param>
        /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
        /// <param name="order">An order that <see cref="IsOneBlock"/> holds of for this length.</param>
        /// <param name="vectors">The widest vectors the plan takes; the tests take each, whatever the platform has.</param>
        /// <param name="usePairsOfRows">Whether rows that fill more than one vector are taken two vectors at a time, which pays where the processor has registers for sixteen sums: <see cref="FortranKernelVectors.HasThirtyTwoRegisters"/>. The tests take both, whatever the processor.</param>
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        internal static void MultiplyOrderedSmall<T, TArithmetic>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long rows, long columns, long shared, SummationOrder order, MicroKernelShape.VectorKind vectors, bool usePairsOfRows)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
        {
            RequireBlocksInTurn(order, shared);
            if (!IsOneBlock(order, shared))
            {
                MultiplySmallInBlocks<T, TArithmetic>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, order, vectors, usePairsOfRows);
                return;
            }

            var kind = ChooseSmallKind<T>(vectors, rows);
            if (!IsPartsInTurn(order, shared))
            {
                switch (kind)
                {
                    case MicroKernelShape.VectorKind.Bits512:
                        MultiplySmallFolded<T, TArithmetic, Vector512<T>, KernelVector512<T>>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, order);
                        break;
                    case MicroKernelShape.VectorKind.Bits256:
                        MultiplySmallFolded<T, TArithmetic, Vector256<T>, KernelVector256<T>>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, order);
                        break;
                    default:
                        MultiplySmallFolded<T, TArithmetic, Vector128<T>, KernelVector128<T>>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, order);
                        break;
                }

                return;
            }

            var part = order.PartLength > 0 ? order.PartLength : Math.Max(shared, 1);

            // The loops take four columns at a time, a vector of rows
            // shared among them. One column left alone has none to share
            // it with, and takes four vectors of rows at once instead,
            // where the rows fill two and more: a routine of its own,
            // called from here so that the loops of four are the same
            // code with it and without. With fewer rows it gained
            // nothing, and its call cost a tenth of such a product's
            // time.
            var grouped = columns % 4 == 1 && rows >= 2 * MicroKernelShape.GetLaneCount<T>(kind) ? columns - 1 : columns;
            var alone = right + (grouped * rightColumnStride);
            var ofAlone = product + (grouped * rows);

            // Eight sums under way where the product has them, on a
            // processor with registers for them: two vectors of rows by
            // four columns, or one by eight. With one vector of rows and
            // four columns or fewer there are no more than four to have.
            var isWide = usePairsOfRows && (rows > MicroKernelShape.GetLaneCount<T>(kind) || grouped > 4);
            switch (kind)
            {
                case MicroKernelShape.VectorKind.Bits512:
                    if (isWide)
                    {
                        MultiplySmallWide<T, TArithmetic, Vector512<T>, KernelVector512<T>>(left, leftColumnStride, right, rightColumnStride, product, rows, grouped, shared, part);
                    }
                    else
                    {
                        MultiplySmall<T, TArithmetic, Vector512<T>, KernelVector512<T>>(left, leftColumnStride, right, rightColumnStride, product, rows, grouped, shared, part);
                    }

                    if (grouped < columns)
                    {
                        MultiplySmallColumn<T, TArithmetic, Vector512<T>, KernelVector512<T>>(left, leftColumnStride, alone, ofAlone, rows, shared, part);
                    }

                    break;
                case MicroKernelShape.VectorKind.Bits256:
                    if (isWide)
                    {
                        MultiplySmallWide<T, TArithmetic, Vector256<T>, KernelVector256<T>>(left, leftColumnStride, right, rightColumnStride, product, rows, grouped, shared, part);
                    }
                    else
                    {
                        MultiplySmall<T, TArithmetic, Vector256<T>, KernelVector256<T>>(left, leftColumnStride, right, rightColumnStride, product, rows, grouped, shared, part);
                    }

                    if (grouped < columns)
                    {
                        MultiplySmallColumn<T, TArithmetic, Vector256<T>, KernelVector256<T>>(left, leftColumnStride, alone, ofAlone, rows, shared, part);
                    }

                    break;
                default:
                    if (isWide)
                    {
                        MultiplySmallWide<T, TArithmetic, Vector128<T>, KernelVector128<T>>(left, leftColumnStride, right, rightColumnStride, product, rows, grouped, shared, part);
                    }
                    else
                    {
                        MultiplySmall<T, TArithmetic, Vector128<T>, KernelVector128<T>>(left, leftColumnStride, right, rightColumnStride, product, rows, grouped, shared, part);
                    }

                    if (grouped < columns)
                    {
                        MultiplySmallColumn<T, TArithmetic, Vector128<T>, KernelVector128<T>>(left, leftColumnStride, alone, ofAlone, rows, shared, part);
                    }

                    break;
            }
        }

        // A small product whose sums are of several blocks: each block a
        // product of its own by the same loops, the first's the product so
        // far and each later one's added to it, as the order has blocks.
        // The tiles took such a product in three times the loops' time
        // where it has few rows and columns, having more to set up for
        // every block than the block has to do.
        [SkipLocalsInit]
        private static void MultiplySmallInBlocks<T, TArithmetic>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long rows, long columns, long shared, SummationOrder order, MicroKernelShape.VectorKind vectors, bool usePairsOfRows)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
        {
            var count = rows * columns;
            if (order.Kind is not (SummationKind.Parts or SummationKind.Tiers or SummationKind.Cascade) || count > SmallBlocksElements)
            {
                throw new ArgumentException($"The order {order} over {shared} products of {rows} rows by {columns} columns is not blocks this routine takes in turn.", nameof(order));
            }

            if (count <= 0)
            {
                return;
            }

            var ofBlock = stackalloc T[(int)count];
            for (long first = 0; first < shared; first += order.BlockDepth)
            {
                var depth = Math.Min(order.BlockDepth, shared - first);
                MultiplyOrderedSmall<T, TArithmetic>(left + (first * leftColumnStride), leftColumnStride, right + first, rightColumnStride, first == 0 ? product : ofBlock, rows, columns, depth, order, vectors, usePairsOfRows);
                if (first == 0)
                {
                    continue;
                }

                for (long index = 0; index < count; index++)
                {
                    product[index] += ofBlock[index];
                }
            }
        }

        // The vectors a small product's rows are taken in: the narrowest
        // that hold every row, of those no wider than planned, and the
        // planned where none does. Four rows then fill a vector of four,
        // which a wider would take under a mask, a little slower.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static MicroKernelShape.VectorKind ChooseSmallKind<T>(MicroKernelShape.VectorKind vectors, long rows)
            where T : unmanaged
        {
            if (vectors > MicroKernelShape.VectorKind.Bits128 && rows <= MicroKernelShape.GetLaneCount<T>(MicroKernelShape.VectorKind.Bits128))
            {
                return MicroKernelShape.VectorKind.Bits128;
            }

            return vectors > MicroKernelShape.VectorKind.Bits256 && rows <= MicroKernelShape.GetLaneCount<T>(MicroKernelShape.VectorKind.Bits256)
                ? MicroKernelShape.VectorKind.Bits256
                : vectors;
        }

        // A small product by plain loops in vectors of one width, the
        // order's parts added one after another.
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private static void MultiplySmall<T, TArithmetic, TVector, TWidth>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long rows, long columns, long shared, long part)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
            where TVector : unmanaged
            where TWidth : struct, IKernelVector<TVector, T>
        {
            var lanes = TWidth.Count;
            var whole = rows / lanes * lanes;

            // The rows that fill no vector are taken as one all the same
            // where the processor reads and stores a vector's first
            // elements alone, and one element at a time where it does not.
            var isMasked = whole < rows && TWidth.HasMasks;
            var mask = isMasked ? TWidth.CreateMask(rows - whole) : default;
            var vectored = isMasked ? rows : whole;

            // Four columns at a time: four sums under way, since one alone
            // waits out each operation before the next. Where fewer are
            // left, the first stands in for those that are not there, whose
            // sums are worked out and not stored, so that one loop serves:
            // they cost no time, as the sums wait on one another and not on
            // the processor.
            for (long column = 0; column < columns; column += 4)
            {
                var count = columns - column;
                var b0 = right + (column * rightColumnStride);
                var b1 = count > 1 ? b0 + rightColumnStride : b0;
                var b2 = count > 2 ? b1 + rightColumnStride : b0;
                var b3 = count > 3 ? b2 + rightColumnStride : b0;
                var at = product + (column * rows);
                long row = 0;
                for (; row < vectored; row += lanes)
                {
                    var isWhole = row < whole;
                    TVector total0 = default, total1 = default, total2 = default, total3 = default;
                    for (long first = 0; first < shared; first += part)
                    {
                        var last = Math.Min(shared, first + part);
                        TVector sum0 = default, sum1 = default, sum2 = default, sum3 = default;
                        var a = left + row + (first * leftColumnStride);
                        for (var step = first; step < last; step++, a += leftColumnStride)
                        {
                            var rowsOfLeft = isWhole ? TWidth.Load(a) : TWidth.LoadFirst(a, mask);
                            sum0 = TWidth.MultiplyAdd<TArithmetic>(rowsOfLeft, TWidth.Create(b0[step]), sum0);
                            sum1 = TWidth.MultiplyAdd<TArithmetic>(rowsOfLeft, TWidth.Create(b1[step]), sum1);
                            sum2 = TWidth.MultiplyAdd<TArithmetic>(rowsOfLeft, TWidth.Create(b2[step]), sum2);
                            sum3 = TWidth.MultiplyAdd<TArithmetic>(rowsOfLeft, TWidth.Create(b3[step]), sum3);
                        }

                        total0 = first == 0 ? sum0 : TWidth.Add(total0, sum0);
                        total1 = first == 0 ? sum1 : TWidth.Add(total1, sum1);
                        total2 = first == 0 ? sum2 : TWidth.Add(total2, sum2);
                        total3 = first == 0 ? sum3 : TWidth.Add(total3, sum3);
                    }

                    if (isWhole)
                    {
                        TWidth.Store(total0, at + row);
                        if (count > 1)
                        {
                            TWidth.Store(total1, at + rows + row);
                        }

                        if (count > 2)
                        {
                            TWidth.Store(total2, at + (2 * rows) + row);
                        }

                        if (count > 3)
                        {
                            TWidth.Store(total3, at + (3 * rows) + row);
                        }
                    }
                    else
                    {
                        TWidth.StoreFirst(total0, at + row, mask);
                        if (count > 1)
                        {
                            TWidth.StoreFirst(total1, at + rows + row, mask);
                        }

                        if (count > 2)
                        {
                            TWidth.StoreFirst(total2, at + (2 * rows) + row, mask);
                        }

                        if (count > 3)
                        {
                            TWidth.StoreFirst(total3, at + (3 * rows) + row, mask);
                        }
                    }
                }

                for (; row < rows; row++)
                {
                    T total0 = T.Zero, total1 = T.Zero, total2 = T.Zero, total3 = T.Zero;
                    for (long first = 0; first < shared; first += part)
                    {
                        var last = Math.Min(shared, first + part);
                        T sum0 = T.Zero, sum1 = T.Zero, sum2 = T.Zero, sum3 = T.Zero;
                        var a = left + row + (first * leftColumnStride);
                        for (var step = first; step < last; step++, a += leftColumnStride)
                        {
                            sum0 = TArithmetic.MultiplyAdd(*a, b0[step], sum0);
                            sum1 = TArithmetic.MultiplyAdd(*a, b1[step], sum1);
                            sum2 = TArithmetic.MultiplyAdd(*a, b2[step], sum2);
                            sum3 = TArithmetic.MultiplyAdd(*a, b3[step], sum3);
                        }

                        total0 = first == 0 ? sum0 : total0 + sum0;
                        total1 = first == 0 ? sum1 : total1 + sum1;
                        total2 = first == 0 ? sum2 : total2 + sum2;
                        total3 = first == 0 ? sum3 : total3 + sum3;
                    }

                    at[row] = total0;
                    if (count > 1)
                    {
                        at[rows + row] = total1;
                    }

                    if (count > 2)
                    {
                        at[(2 * rows) + row] = total2;
                    }

                    if (count > 3)
                    {
                        at[(3 * rows) + row] = total3;
                    }
                }
            }
        }

        // The same for an order whose block is more than its parts in
        // turn: tiers of several groups, or a cascade of more than three
        // parts. Each part is summed as above; what becomes of it then is
        // the order's, as the scalar backend has it: added to its group and
        // the group to the block, or folded into the sums held of as many
        // parts, as a counter in binary carries.
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private static void MultiplySmallFolded<T, TArithmetic, TVector, TWidth>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long rows, long columns, long shared, SummationOrder order)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
            where TVector : unmanaged
            where TWidth : struct, IKernelVector<TVector, T>
        {
            var lanes = TWidth.Count;
            var whole = rows / lanes * lanes;
            var isMasked = whole < rows && TWidth.HasMasks;
            var mask = isMasked ? TWidth.CreateMask(rows - whole) : default;
            var vectored = isMasked ? rows : whole;
            var part = order.PartLength > 0 ? order.PartLength : Math.Max(shared, 1);
            var isCascade = order.Kind == SummationKind.Cascade;
            var group = order.Kind == SummationKind.Tiers ? order.GroupLength : Math.Max(shared, 1);

            // What a cascade holds of the parts so far, for each of the
            // four columns: a sum for every level a count of 64 bits can
            // carry to, though a product this small reaches few.
            var held = stackalloc TVector[4 * FoldLevels];
            var heldOfOne = stackalloc T[FoldLevels];
            for (long column = 0; column < columns; column += 4)
            {
                var count = columns - column;
                var b0 = right + (column * rightColumnStride);
                var b1 = count > 1 ? b0 + rightColumnStride : b0;
                var b2 = count > 2 ? b1 + rightColumnStride : b0;
                var b3 = count > 3 ? b2 + rightColumnStride : b0;
                var at = product + (column * rows);
                long row = 0;
                for (; row < vectored; row += lanes)
                {
                    var isWhole = row < whole;
                    TVector total0 = default, total1 = default, total2 = default, total3 = default;
                    long parts = 0;
                    for (long outer = 0; outer < shared; outer += group)
                    {
                        var end = Math.Min(shared, outer + group);
                        TVector ofGroup0 = default, ofGroup1 = default, ofGroup2 = default, ofGroup3 = default;
                        for (var first = outer; first < end; first += part)
                        {
                            var last = Math.Min(end, first + part);
                            TVector sum0 = default, sum1 = default, sum2 = default, sum3 = default;
                            var a = left + row + (first * leftColumnStride);
                            for (var step = first; step < last; step++, a += leftColumnStride)
                            {
                                var rowsOfLeft = isWhole ? TWidth.Load(a) : TWidth.LoadFirst(a, mask);
                                sum0 = TWidth.MultiplyAdd<TArithmetic>(rowsOfLeft, TWidth.Create(b0[step]), sum0);
                                sum1 = TWidth.MultiplyAdd<TArithmetic>(rowsOfLeft, TWidth.Create(b1[step]), sum1);
                                sum2 = TWidth.MultiplyAdd<TArithmetic>(rowsOfLeft, TWidth.Create(b2[step]), sum2);
                                sum3 = TWidth.MultiplyAdd<TArithmetic>(rowsOfLeft, TWidth.Create(b3[step]), sum3);
                            }

                            if (isCascade)
                            {
                                var level = held;
                                for (var bits = parts; (bits & 1) == 1; bits >>= 1, level += 4)
                                {
                                    sum0 = TWidth.Add(level[0], sum0);
                                    sum1 = TWidth.Add(level[1], sum1);
                                    sum2 = TWidth.Add(level[2], sum2);
                                    sum3 = TWidth.Add(level[3], sum3);
                                }

                                level[0] = sum0;
                                level[1] = sum1;
                                level[2] = sum2;
                                level[3] = sum3;
                                parts++;
                            }
                            else
                            {
                                ofGroup0 = first == outer ? sum0 : TWidth.Add(ofGroup0, sum0);
                                ofGroup1 = first == outer ? sum1 : TWidth.Add(ofGroup1, sum1);
                                ofGroup2 = first == outer ? sum2 : TWidth.Add(ofGroup2, sum2);
                                ofGroup3 = first == outer ? sum3 : TWidth.Add(ofGroup3, sum3);
                            }
                        }

                        if (!isCascade)
                        {
                            total0 = outer == 0 ? ofGroup0 : TWidth.Add(total0, ofGroup0);
                            total1 = outer == 0 ? ofGroup1 : TWidth.Add(total1, ofGroup1);
                            total2 = outer == 0 ? ofGroup2 : TWidth.Add(total2, ofGroup2);
                            total3 = outer == 0 ? ofGroup3 : TWidth.Add(total3, ofGroup3);
                        }
                    }

                    // What a cascade holds at the end, from the longest
                    // held to the shortest.
                    if (isCascade && parts > 0)
                    {
                        var top = BitOperations.Log2((ulong)parts);
                        var level = held + (4 * top);
                        total0 = level[0];
                        total1 = level[1];
                        total2 = level[2];
                        total3 = level[3];
                        for (var below = top - 1; below >= 0; below--)
                        {
                            if (((parts >> below) & 1) == 1)
                            {
                                level = held + (4 * below);
                                total0 = TWidth.Add(total0, level[0]);
                                total1 = TWidth.Add(total1, level[1]);
                                total2 = TWidth.Add(total2, level[2]);
                                total3 = TWidth.Add(total3, level[3]);
                            }
                        }
                    }

                    if (isWhole)
                    {
                        TWidth.Store(total0, at + row);
                        if (count > 1)
                        {
                            TWidth.Store(total1, at + rows + row);
                        }

                        if (count > 2)
                        {
                            TWidth.Store(total2, at + (2 * rows) + row);
                        }

                        if (count > 3)
                        {
                            TWidth.Store(total3, at + (3 * rows) + row);
                        }
                    }
                    else
                    {
                        TWidth.StoreFirst(total0, at + row, mask);
                        if (count > 1)
                        {
                            TWidth.StoreFirst(total1, at + rows + row, mask);
                        }

                        if (count > 2)
                        {
                            TWidth.StoreFirst(total2, at + (2 * rows) + row, mask);
                        }

                        if (count > 3)
                        {
                            TWidth.StoreFirst(total3, at + (3 * rows) + row, mask);
                        }
                    }
                }

                // The rows left where the processor has no mask, one
                // element at a time, by the scalar backend's own sums.
                for (; row < rows; row++)
                {
                    for (long across = 0; across < Math.Min(count, 4); across++)
                    {
                        at[(across * rows) + row] = shared <= 0
                            ? T.Zero
                            : Scalar.SumBlock<T, TArithmetic>(left + row, leftColumnStride, b0 + (across * rightColumnStride), shared, order, heldOfOne);
                    }
                }
            }
        }

        /// <summary>Says whether <see cref="MultiplyStriped{T, TArithmetic}"/> takes a sum of a given length in an order: eight lanes, in one block.</summary>
        /// <param name="order">The order.</param>
        /// <param name="shared">How many products each sum has.</param>
        /// <returns>Whether the order is of eight lanes and the sum is no longer than a block of it.</returns>
        internal static bool IsEightLanesInOneBlock(SummationOrder order, long shared) =>
            order is { Kind: SummationKind.Stripes, PartLength: StripeLanes } && (order.BlockDepth == 0 || shared <= order.BlockDepth);

        /// <summary>Gives the product of two matrices each of whose sums is taken in eight lanes along it: the vectors along the rows, every vector of rows keeping eight sums, one for each lane; and along the sum where the product has one row.</summary>
        /// <typeparam name="T">The type of an element, one the platform's vectors take.</typeparam>
        /// <typeparam name="TArithmetic">The arithmetic each product and sum is taken in.</typeparam>
        /// <param name="left">The first element of the first matrix, whose rows lie one after another.</param>
        /// <param name="leftColumnStride">How many elements lie from one column of the first matrix to the next.</param>
        /// <param name="right">The first element of the second matrix, whose rows lie one after another.</param>
        /// <param name="rightColumnStride">How many elements lie from one column of the second matrix to the next.</param>
        /// <param name="product">The first element of the product, whose elements lie one after another, column after column; it shares no storage with either matrix.</param>
        /// <param name="rows">How many rows the first matrix and the product have.</param>
        /// <param name="columns">How many columns the second matrix and the product have.</param>
        /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
        /// <param name="order">An order that <see cref="IsEightLanesInOneBlock"/> holds of for this length.</param>
        /// <param name="vectors">The widest vectors the plan takes; the tests take each, whatever the platform has.</param>
        /// <param name="usePairsOfRows">Whether a column's rows are taken two vectors at a time, which pays where the processor has registers for sixteen sums: <see cref="FortranKernelVectors.HasThirtyTwoRegisters"/>. The tests take both, whatever the processor.</param>
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        internal static void MultiplyStriped<T, TArithmetic>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long rows, long columns, long shared, SummationOrder order, MicroKernelShape.VectorKind vectors, bool usePairsOfRows)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
        {
            if (!IsEightLanesInOneBlock(order, shared))
            {
                throw new ArgumentException($"The order {order} over {shared} products is not eight lanes in one block, which is all this routine takes.", nameof(order));
            }

            if (rows == 1)
            {
                MultiplyStripedOfOneRow<T, TArithmetic>(left, leftColumnStride, right, rightColumnStride, product, columns, shared, vectors);
                return;
            }

            switch (ChooseSmallKind<T>(vectors, rows))
            {
                case MicroKernelShape.VectorKind.Bits512:
                    MultiplyStripedRows<T, TArithmetic, Vector512<T>, KernelVector512<T>>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, usePairsOfRows);
                    break;
                case MicroKernelShape.VectorKind.Bits256:
                    MultiplyStripedRows<T, TArithmetic, Vector256<T>, KernelVector256<T>>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, usePairsOfRows);
                    break;
                default:
                    MultiplyStripedRows<T, TArithmetic, Vector128<T>, KernelVector128<T>>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, usePairsOfRows);
                    break;
            }
        }

        // The same in vectors of one width. A lane of the sum is a sum of
        // its own for every row, so eight are under way for each vector of
        // rows, which is as many as the processor works on at once: a
        // product of one column waits on nothing.
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private static void MultiplyStripedRows<T, TArithmetic, TVector, TWidth>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long rows, long columns, long shared, bool usePairsOfRows)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
            where TVector : unmanaged
            where TWidth : struct, IKernelVector<TVector, T>
        {
            var lanes = TWidth.Count;
            var whole = rows / lanes * lanes;
            var isMasked = whole < rows && TWidth.HasMasks;
            var mask = isMasked ? TWidth.CreateMask(rows - whole) : default;
            var vectored = isMasked ? rows : whole;
            var eights = shared / StripeLanes * StripeLanes;
            for (long column = 0; column < columns; column++)
            {
                var b = right + (column * rightColumnStride);
                var at = product + (column * rows);
                var row = usePairsOfRows
                    ? MultiplyStripedRowsInPairs<T, TArithmetic, TVector, TWidth>(left, leftColumnStride, b, at, whole, shared)
                    : 0;
                for (; row < vectored; row += lanes)
                {
                    var isWhole = row < whole;
                    TVector sum0 = default, sum1 = default, sum2 = default, sum3 = default;
                    TVector sum4 = default, sum5 = default, sum6 = default, sum7 = default;
                    var a = left + row;
                    long step = 0;
                    for (; step < eights; step += StripeLanes, a += StripeLanes * leftColumnStride)
                    {
                        sum0 = TWidth.MultiplyAdd<TArithmetic>(LoadRows<T, TVector, TWidth>(a, isWhole, mask), TWidth.Create(b[step]), sum0);
                        sum1 = TWidth.MultiplyAdd<TArithmetic>(LoadRows<T, TVector, TWidth>(a + leftColumnStride, isWhole, mask), TWidth.Create(b[step + 1]), sum1);
                        sum2 = TWidth.MultiplyAdd<TArithmetic>(LoadRows<T, TVector, TWidth>(a + (2 * leftColumnStride), isWhole, mask), TWidth.Create(b[step + 2]), sum2);
                        sum3 = TWidth.MultiplyAdd<TArithmetic>(LoadRows<T, TVector, TWidth>(a + (3 * leftColumnStride), isWhole, mask), TWidth.Create(b[step + 3]), sum3);
                        sum4 = TWidth.MultiplyAdd<TArithmetic>(LoadRows<T, TVector, TWidth>(a + (4 * leftColumnStride), isWhole, mask), TWidth.Create(b[step + 4]), sum4);
                        sum5 = TWidth.MultiplyAdd<TArithmetic>(LoadRows<T, TVector, TWidth>(a + (5 * leftColumnStride), isWhole, mask), TWidth.Create(b[step + 5]), sum5);
                        sum6 = TWidth.MultiplyAdd<TArithmetic>(LoadRows<T, TVector, TWidth>(a + (6 * leftColumnStride), isWhole, mask), TWidth.Create(b[step + 6]), sum6);
                        sum7 = TWidth.MultiplyAdd<TArithmetic>(LoadRows<T, TVector, TWidth>(a + (7 * leftColumnStride), isWhole, mask), TWidth.Create(b[step + 7]), sum7);
                    }

                    // The products past the last eight, each to its lane.
                    var rest = shared - step;
                    if (rest > 0)
                    {
                        sum0 = TWidth.MultiplyAdd<TArithmetic>(LoadRows<T, TVector, TWidth>(a, isWhole, mask), TWidth.Create(b[step]), sum0);
                    }

                    if (rest > 1)
                    {
                        sum1 = TWidth.MultiplyAdd<TArithmetic>(LoadRows<T, TVector, TWidth>(a + leftColumnStride, isWhole, mask), TWidth.Create(b[step + 1]), sum1);
                    }

                    if (rest > 2)
                    {
                        sum2 = TWidth.MultiplyAdd<TArithmetic>(LoadRows<T, TVector, TWidth>(a + (2 * leftColumnStride), isWhole, mask), TWidth.Create(b[step + 2]), sum2);
                    }

                    if (rest > 3)
                    {
                        sum3 = TWidth.MultiplyAdd<TArithmetic>(LoadRows<T, TVector, TWidth>(a + (3 * leftColumnStride), isWhole, mask), TWidth.Create(b[step + 3]), sum3);
                    }

                    if (rest > 4)
                    {
                        sum4 = TWidth.MultiplyAdd<TArithmetic>(LoadRows<T, TVector, TWidth>(a + (4 * leftColumnStride), isWhole, mask), TWidth.Create(b[step + 4]), sum4);
                    }

                    if (rest > 5)
                    {
                        sum5 = TWidth.MultiplyAdd<TArithmetic>(LoadRows<T, TVector, TWidth>(a + (5 * leftColumnStride), isWhole, mask), TWidth.Create(b[step + 5]), sum5);
                    }

                    if (rest > 6)
                    {
                        sum6 = TWidth.MultiplyAdd<TArithmetic>(LoadRows<T, TVector, TWidth>(a + (6 * leftColumnStride), isWhole, mask), TWidth.Create(b[step + 6]), sum6);
                    }

                    // The lanes to one as the scalar backend adds them: the
                    // halves together, and again, and the two that are left.
                    var total = TWidth.Add(
                        TWidth.Add(TWidth.Add(sum0, sum4), TWidth.Add(sum2, sum6)),
                        TWidth.Add(TWidth.Add(sum1, sum5), TWidth.Add(sum3, sum7)));
                    if (isWhole)
                    {
                        TWidth.Store(total, at + row);
                    }
                    else
                    {
                        TWidth.StoreFirst(total, at + row, mask);
                    }
                }

                for (; row < rows; row++)
                {
                    at[row] = Scalar.SumStripes<T, TArithmetic>(left + row, leftColumnStride, b, shared, StripeLanes);
                }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static TVector LoadRows<T, TVector, TWidth>(T* at, bool isWhole, TVector mask)
            where T : unmanaged, INumber<T>
            where TVector : unmanaged
            where TWidth : struct, IKernelVector<TVector, T> =>
            isWhole ? TWidth.Load(at) : TWidth.LoadFirst(at, mask);

        // The first rows of a column two vectors at a time, for where the
        // processor has registers for sixteen sums and what feeds them:
        // each value of the vector is spread once for both, where a vector
        // of rows alone spreads it again for every one, and reading is
        // what such a product waits on. A routine of its own, since a
        // second loop of this size in one routine slowed the first.
        // Gives the row it reached.
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        [SkipLocalsInit]
        private static long MultiplyStripedRowsInPairs<T, TArithmetic, TVector, TWidth>(T* left, long leftColumnStride, T* b, T* at, long whole, long shared)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
            where TVector : unmanaged
            where TWidth : struct, IKernelVector<TVector, T>
        {
            var lanes = TWidth.Count;
            var eights = shared / StripeLanes * StripeLanes;
            var held = stackalloc TVector[2 * StripeLanes];
            long row = 0;
            for (; row + (2 * lanes) <= whole; row += 2 * lanes)
            {
                TVector sum0 = default, sum1 = default, sum2 = default, sum3 = default;
                TVector sum4 = default, sum5 = default, sum6 = default, sum7 = default;
                TVector next0 = default, next1 = default, next2 = default, next3 = default;
                TVector next4 = default, next5 = default, next6 = default, next7 = default;
                var a = left + row;
                long step = 0;
                for (; step < eights; step += StripeLanes, a += StripeLanes * leftColumnStride)
                {
                    var spread = TWidth.Create(b[step]);
                    sum0 = TWidth.MultiplyAdd<TArithmetic>(TWidth.Load(a), spread, sum0);
                    next0 = TWidth.MultiplyAdd<TArithmetic>(TWidth.Load(a + lanes), spread, next0);
                    spread = TWidth.Create(b[step + 1]);
                    sum1 = TWidth.MultiplyAdd<TArithmetic>(TWidth.Load(a + leftColumnStride), spread, sum1);
                    next1 = TWidth.MultiplyAdd<TArithmetic>(TWidth.Load(a + leftColumnStride + lanes), spread, next1);
                    spread = TWidth.Create(b[step + 2]);
                    sum2 = TWidth.MultiplyAdd<TArithmetic>(TWidth.Load(a + (2 * leftColumnStride)), spread, sum2);
                    next2 = TWidth.MultiplyAdd<TArithmetic>(TWidth.Load(a + (2 * leftColumnStride) + lanes), spread, next2);
                    spread = TWidth.Create(b[step + 3]);
                    sum3 = TWidth.MultiplyAdd<TArithmetic>(TWidth.Load(a + (3 * leftColumnStride)), spread, sum3);
                    next3 = TWidth.MultiplyAdd<TArithmetic>(TWidth.Load(a + (3 * leftColumnStride) + lanes), spread, next3);
                    spread = TWidth.Create(b[step + 4]);
                    sum4 = TWidth.MultiplyAdd<TArithmetic>(TWidth.Load(a + (4 * leftColumnStride)), spread, sum4);
                    next4 = TWidth.MultiplyAdd<TArithmetic>(TWidth.Load(a + (4 * leftColumnStride) + lanes), spread, next4);
                    spread = TWidth.Create(b[step + 5]);
                    sum5 = TWidth.MultiplyAdd<TArithmetic>(TWidth.Load(a + (5 * leftColumnStride)), spread, sum5);
                    next5 = TWidth.MultiplyAdd<TArithmetic>(TWidth.Load(a + (5 * leftColumnStride) + lanes), spread, next5);
                    spread = TWidth.Create(b[step + 6]);
                    sum6 = TWidth.MultiplyAdd<TArithmetic>(TWidth.Load(a + (6 * leftColumnStride)), spread, sum6);
                    next6 = TWidth.MultiplyAdd<TArithmetic>(TWidth.Load(a + (6 * leftColumnStride) + lanes), spread, next6);
                    spread = TWidth.Create(b[step + 7]);
                    sum7 = TWidth.MultiplyAdd<TArithmetic>(TWidth.Load(a + (7 * leftColumnStride)), spread, sum7);
                    next7 = TWidth.MultiplyAdd<TArithmetic>(TWidth.Load(a + (7 * leftColumnStride) + lanes), spread, next7);
                }

                // The products past the last eight, each to its lane, from
                // memory: they are seven at most.
                held[0] = sum0;
                held[1] = sum1;
                held[2] = sum2;
                held[3] = sum3;
                held[4] = sum4;
                held[5] = sum5;
                held[6] = sum6;
                held[7] = sum7;
                held[8] = next0;
                held[9] = next1;
                held[10] = next2;
                held[11] = next3;
                held[12] = next4;
                held[13] = next5;
                held[14] = next6;
                held[15] = next7;
                for (; step < shared; step++, a += leftColumnStride)
                {
                    var lane = step - eights;
                    var spread = TWidth.Create(b[step]);
                    held[lane] = TWidth.MultiplyAdd<TArithmetic>(TWidth.Load(a), spread, held[lane]);
                    held[StripeLanes + lane] = TWidth.MultiplyAdd<TArithmetic>(TWidth.Load(a + lanes), spread, held[StripeLanes + lane]);
                }

                // The lanes to one as the scalar backend adds them.
                TWidth.Store(
                    TWidth.Add(
                        TWidth.Add(TWidth.Add(held[0], held[4]), TWidth.Add(held[2], held[6])),
                        TWidth.Add(TWidth.Add(held[1], held[5]), TWidth.Add(held[3], held[7]))),
                    at + row);
                TWidth.Store(
                    TWidth.Add(
                        TWidth.Add(TWidth.Add(held[8], held[12]), TWidth.Add(held[10], held[14])),
                        TWidth.Add(TWidth.Add(held[9], held[13]), TWidth.Add(held[11], held[15]))),
                    at + row + lanes);
            }

            return row;
        }

        // A product of one row, its vectors along the sum: the eight lanes
        // of a sum are then the eight elements of a vector of 512 bits,
        // two vectors of 256 or four of 128, where along the rows one row
        // fills one element of a vector and leaves the rest idle. The row
        // is read as elements one after another, so one that lies further
        // apart is copied together first; one too long for the stack, and
        // elements so small that no vector holds as few as eight, go to
        // the scalar backend.
        [SkipLocalsInit]
        private static void MultiplyStripedOfOneRow<T, TArithmetic>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long columns, long shared, MicroKernelShape.VectorKind vectors)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
        {
            var widest = StripeLanes * 8 * sizeof(T);
            if (widest < (int)MicroKernelShape.VectorKind.Bits128 || (leftColumnStride != 1 && shared > PaddedLimit))
            {
                for (long column = 0; column < columns; column++)
                {
                    product[column] = Scalar.SumStripes<T, TArithmetic>(left, leftColumnStride, right + (column * rightColumnStride), shared, StripeLanes);
                }

                return;
            }

            var row = left;
            if (leftColumnStride != 1 && shared > 0)
            {
                var together = stackalloc T[(int)shared];
                for (long step = 0; step < shared; step++)
                {
                    together[step] = left[step * leftColumnStride];
                }

                row = together;
            }

            // The widest vectors eight lanes fill, of those planned: eight
            // elements of single precision are 256 bits.
            switch (Math.Min((int)vectors, widest))
            {
                case (int)MicroKernelShape.VectorKind.Bits512:
                    MultiplyStripedAlong<T, TArithmetic, Vector512<T>, KernelVector512<T>>(row, right, rightColumnStride, product, columns, shared);
                    break;
                case (int)MicroKernelShape.VectorKind.Bits256:
                    MultiplyStripedAlong<T, TArithmetic, Vector256<T>, KernelVector256<T>>(row, right, rightColumnStride, product, columns, shared);
                    break;
                default:
                    MultiplyStripedAlong<T, TArithmetic, Vector128<T>, KernelVector128<T>>(row, right, rightColumnStride, product, columns, shared);
                    break;
            }
        }

        // The same in vectors of one width, four sums of vectors under
        // way: of four columns where a sum's lanes fill one vector, of two
        // where they fill two, of one where they fill four. One alone
        // would wait out each operation before the next. Columns that
        // make no such group are taken as one all the same, the first
        // standing in for those not there, whose sums are worked out and
        // not stored.
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        [SkipLocalsInit]
        private static void MultiplyStripedAlong<T, TArithmetic, TVector, TWidth>(T* row, T* right, long rightColumnStride, T* product, long columns, long shared)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
            where TVector : unmanaged
            where TWidth : struct, IKernelVector<TVector, T>
        {
            var count = TWidth.Count;
            var vectorsOfASum = StripeLanes / count;
            var group = 4 / vectorsOfASum;
            var eights = shared / StripeLanes * StripeLanes;

            // Where in a sum's eight lanes each of the four vectors lies.
            var offset1 = (1 % vectorsOfASum) * count;
            var offset2 = (2 % vectorsOfASum) * count;
            var offset3 = (3 % vectorsOfASum) * count;
            var lanes = stackalloc T[4 * StripeLanes];
            for (long column = 0; column < columns; column += group)
            {
                // The column each of the four vectors is of.
                var b0 = right + (column * rightColumnStride);
                var b1 = column + (1 / vectorsOfASum) < columns ? b0 + (1 / vectorsOfASum * rightColumnStride) : b0;
                var b2 = column + (2 / vectorsOfASum) < columns ? b0 + (2 / vectorsOfASum * rightColumnStride) : b0;
                var b3 = column + (3 / vectorsOfASum) < columns ? b0 + (3 / vectorsOfASum * rightColumnStride) : b0;
                TVector sum0 = default, sum1 = default, sum2 = default, sum3 = default;
                for (long step = 0; step < eights; step += StripeLanes)
                {
                    sum0 = TWidth.MultiplyAdd<TArithmetic>(TWidth.Load(row + step), TWidth.Load(b0 + step), sum0);
                    sum1 = TWidth.MultiplyAdd<TArithmetic>(TWidth.Load(row + step + offset1), TWidth.Load(b1 + step + offset1), sum1);
                    sum2 = TWidth.MultiplyAdd<TArithmetic>(TWidth.Load(row + step + offset2), TWidth.Load(b2 + step + offset2), sum2);
                    sum3 = TWidth.MultiplyAdd<TArithmetic>(TWidth.Load(row + step + offset3), TWidth.Load(b3 + step + offset3), sum3);
                }

                TWidth.Store(sum0, lanes);
                TWidth.Store(sum1, lanes + count);
                TWidth.Store(sum2, lanes + (2 * count));
                TWidth.Store(sum3, lanes + (3 * count));
                for (var across = 0; across < group && column + across < columns; across++)
                {
                    // The products past the last eight, each to its lane,
                    // and the lanes to one as the scalar backend adds them:
                    // the halves together, and again, and the two left.
                    var lane = lanes + (across * StripeLanes);
                    var b = b0 + (across * rightColumnStride);
                    for (var step = eights; step < shared; step++)
                    {
                        lane[step - eights] = TArithmetic.MultiplyAdd(row[step], b[step], lane[step - eights]);
                    }

                    product[column + across] = ((lane[0] + lane[4]) + (lane[2] + lane[6])) + ((lane[1] + lane[5]) + (lane[3] + lane[7]));
                }
            }
        }

        /// <summary>Gives the product of two matrices in the order given, by small tiles that read both matrices where they lie.</summary>
        /// <typeparam name="T">The type of an element, one the platform's vectors take.</typeparam>
        /// <typeparam name="TArithmetic">The arithmetic each product and sum is taken in.</typeparam>
        /// <param name="left">The first element of the first matrix, whose rows lie one after another.</param>
        /// <param name="leftColumnStride">How many elements lie from one column of the first matrix to the next.</param>
        /// <param name="right">The first element of the second matrix, whose rows lie one after another.</param>
        /// <param name="rightColumnStride">How many elements lie from one column of the second matrix to the next.</param>
        /// <param name="product">The first element of the product, whose elements lie one after another, column after column; it shares no storage with either matrix.</param>
        /// <param name="rows">How many rows the first matrix and the product have.</param>
        /// <param name="columns">How many columns the second matrix and the product have.</param>
        /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
        /// <param name="order">The order of each element's sum; of parts, tiers or a cascade, not compensated.</param>
        /// <param name="vectors">The vectors the micro-kernels work in; the tests take either, whatever the platform has.</param>
        internal static void MultiplyOrderedInPlace<T, TArithmetic>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long rows, long columns, long shared, SummationOrder order, MicroKernelShape.VectorKind vectors)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T> =>
            MultiplyOrderedInPlace<T, TArithmetic>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, order, vectors, useMasks: true);

        /// <summary>Gives the product of two matrices in the order given, by small tiles that read both matrices where they lie, the rows that fill no vector read under a mask or padded as it is told.</summary>
        /// <typeparam name="T">The type of an element, one the platform's vectors take.</typeparam>
        /// <typeparam name="TArithmetic">The arithmetic each product and sum is taken in.</typeparam>
        /// <param name="left">The first element of the first matrix, whose rows lie one after another.</param>
        /// <param name="leftColumnStride">How many elements lie from one column of the first matrix to the next.</param>
        /// <param name="right">The first element of the second matrix, whose rows lie one after another.</param>
        /// <param name="rightColumnStride">How many elements lie from one column of the second matrix to the next.</param>
        /// <param name="product">The first element of the product, whose elements lie one after another, column after column; it shares no storage with either matrix.</param>
        /// <param name="rows">How many rows the first matrix and the product have.</param>
        /// <param name="columns">How many columns the second matrix and the product have.</param>
        /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
        /// <param name="order">The order of each element's sum; of parts, tiers or a cascade, not compensated.</param>
        /// <param name="vectors">The vectors the micro-kernels work in; the tests take either, whatever the platform has.</param>
        /// <param name="useMasks">Whether the rows that fill no vector are read under a mask, where the processor has one for such vectors. The tests take both, whatever the processor.</param>
        // What is taken of the stack is written before it is read, so it is
        // not cleared first: clearing it was a part of a small product's time.
        [SkipLocalsInit]
        internal static void MultiplyOrderedInPlace<T, TArithmetic>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long rows, long columns, long shared, SummationOrder order, MicroKernelShape.VectorKind vectors, bool useMasks)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
        {
            RequireBlocksInTurn(order, shared);
            if (rows <= 0 || columns <= 0)
            {
                return;
            }

            if (shared <= 0)
            {
                NativeMemory.Clear(product, (nuint)(rows * columns * sizeof(T)));
                return;
            }

            var tile = GetTile(MicroKernelShape.OrderedInPlaceTiles, vectors);
            var lanes = MicroKernelShape.GetLaneCount<T>(vectors);
            var tall = tile.Rows * lanes;
            var wide = tile.Columns;
            var deepest = checked((int)Math.Min(order.BlockDepth > 0 ? order.BlockDepth : shared, shared));
            var part = order.PartLength > 0 ? Math.Min(order.PartLength, deepest) : deepest;
            var group = order.Kind == SummationKind.Tiers ? order.GroupLength : deepest;
            var isCascade = order.Kind == SummationKind.Cascade;
            var levels = isCascade ? BitOperations.Log2((uint)((deepest + part - 1) / part)) + 2 : 2;

            // A few kilobytes at most: a tile of eight sums for each level.
            var scratch = stackalloc T[levels * tile.Rows * wide * lanes];
            var held = stackalloc T[64];

            // The rows no vector takes are read under a mask where they
            // lie, where the processor has one, and their tile of the
            // product taken apart, so that a vector serves them too. Where
            // it has none they are padded to one vector with zeros first,
            // block by block: a copy that took as long as the sums of a
            // product of four columns, and half as long as those of eight.
            // And where a block is too deep for the stack, an element at a
            // time.
            var isMasked = useMasks && HasMasks<T>(vectors);
            var isPadding = !isMasked && (long)lanes * deepest <= PaddedLimit;
            var padded = stackalloc T[isPadding ? lanes * deepest : 1];
            var edge = stackalloc T[lanes * wide];
            var tiled = (int)(rows / tall * tall);
            var vectored = (int)(rows / lanes * lanes);
            var whole = columns / wide * wide;
            for (long first = 0; first < shared; first += deepest)
            {
                var depth = (int)Math.Min(deepest, shared - first);
                var isFirst = first == 0;
                var a = left + (first * leftColumnStride);
                var rest = (int)(rows - vectored);
                if (isPadding && rest > 0)
                {
                    PackLeftPadded(vectors, a + vectored, 1, leftColumnStride, padded, rest, lanes, depth);
                }

                for (long column = 0; column < columns; column += column < whole ? wide : 1)
                {
                    var isOneColumn = column >= whole;
                    var b = right + first + (column * rightColumnStride);
                    var at = product + (column * rows);
                    if (tiled > 0)
                    {
                        AddOrderedInPlace<T, TArithmetic>(isCascade, vectors, false, isOneColumn, a, tall, leftColumnStride, b, rightColumnStride, at, rows, tiled, depth, part, group, isFirst, scratch);
                    }

                    if (vectored > tiled)
                    {
                        AddOrderedInPlace<T, TArithmetic>(isCascade, vectors, true, isOneColumn, a + tiled, lanes, leftColumnStride, b, rightColumnStride, at + tiled, rows, vectored - tiled, depth, part, group, isFirst, scratch);
                    }

                    if (rest == 0)
                    {
                        continue;
                    }

                    var columnsTaken = isOneColumn ? 1 : wide;
                    if (isMasked || isPadding)
                    {
                        if (!isFirst)
                        {
                            new Span<T>(edge, lanes * wide).Clear();
                            for (var across = 0; across < columnsTaken; across++)
                            {
                                new ReadOnlySpan<T>(at + vectored + (across * rows), rest).CopyTo(new Span<T>(edge + (across * lanes), rest));
                            }
                        }

                        if (isMasked)
                        {
                            AddOrderedInPlaceUnderMask<T, TArithmetic>(isCascade, vectors, isOneColumn, a + vectored, 0, leftColumnStride, b, rightColumnStride, edge, lanes, lanes, depth, part, group, isFirst, scratch, rest);
                        }
                        else
                        {
                            AddOrderedInPlace<T, TArithmetic>(isCascade, vectors, true, isOneColumn, padded, 0, lanes, b, rightColumnStride, edge, lanes, lanes, depth, part, group, isFirst, scratch);
                        }

                        for (var across = 0; across < columnsTaken; across++)
                        {
                            new ReadOnlySpan<T>(edge + (across * lanes), rest).CopyTo(new Span<T>(at + vectored + (across * rows), rest));
                        }

                        continue;
                    }

                    // An element at a time, by the order's definition.
                    for (var across = 0; across < columnsTaken; across++)
                    {
                        for (long row = vectored; row < rows; row++)
                        {
                            var ofBlock = Scalar.SumBlock<T, TArithmetic>(a + row, leftColumnStride, b + (across * rightColumnStride), depth, order, held);
                            var element = at + row + (across * rows);
                            *element = isFirst ? ofBlock : *element + ofBlock;
                        }
                    }
                }
            }
        }

        /// <summary>Gives the product of two matrices in the order given, by micro-kernels of the kind of vector given.</summary>
        /// <typeparam name="T">The type of an element, one the platform's vectors take.</typeparam>
        /// <typeparam name="TArithmetic">The arithmetic each product and sum is taken in.</typeparam>
        /// <param name="left">The first element of the first matrix.</param>
        /// <param name="leftRowStride">How many elements lie from one row of the first matrix to the next: one where they lie together, and any other number, below zero too, where packing is to bring them together.</param>
        /// <param name="leftColumnStride">How many elements lie from one column of the first matrix to the next.</param>
        /// <param name="right">The first element of the second matrix.</param>
        /// <param name="rightRowStride">How many elements lie from one row of the second matrix to the next, as of the first.</param>
        /// <param name="rightColumnStride">How many elements lie from one column of the second matrix to the next.</param>
        /// <param name="product">The first element of the product, whose elements lie one after another, column after column; it shares no storage with either matrix.</param>
        /// <param name="rows">How many rows the first matrix and the product have.</param>
        /// <param name="columns">How many columns the second matrix and the product have.</param>
        /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
        /// <param name="order">The order of each element's sum; of parts, tiers or a cascade, not compensated.</param>
        /// <param name="vectors">The vectors the micro-kernels work in; the tests take either, whatever the platform has.</param>
        /// <param name="workspace">Memory of <see cref="GetOrderedWorkspaceBytes{T}"/> bytes, on a line of the cache: the caller's, so that whoever calls says where memory comes from, and may keep it from one call to the next.</param>
        internal static void MultiplyOrdered<T, TArithmetic>(T* left, long leftRowStride, long leftColumnStride, T* right, long rightRowStride, long rightColumnStride, T* product, long rows, long columns, long shared, SummationOrder order, MicroKernelShape.VectorKind vectors, byte* workspace)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
        {
            RequireBlocksInTurn(order, shared);
            if (rows <= 0 || columns <= 0)
            {
                return;
            }

            if (shared <= 0)
            {
                NativeMemory.Clear(product, (nuint)(rows * columns * sizeof(T)));
                return;
            }

            var tile = GetTile(MicroKernelShape.OrderedTiles, vectors);
            var lanes = MicroKernelShape.GetLaneCount<T>(vectors);
            var tall = tile.Rows * lanes;
            var wide = tile.Columns;

            // The lengths the micro-kernels take: a part no longer than a
            // block, and a group that is the block where the order has none.
            var deepest = checked((int)Math.Min(order.BlockDepth > 0 ? order.BlockDepth : shared, shared));
            var part = order.PartLength > 0 ? Math.Min(order.PartLength, deepest) : deepest;
            var group = order.Kind == SummationKind.Tiers ? order.GroupLength : deepest;
            var isCascade = order.Kind == SummationKind.Cascade;

            // A cascade holds a tile's sums for every level its parts can
            // carry to; tiers hold a group's and a block's.
            var levels = isCascade ? BitOperations.Log2((uint)((deepest + part - 1) / part)) + 2 : 2;
            var blockHeight = Math.Max(tall, OrderedBlockHeight / tall * tall);
            var panels = (Math.Min(BlockWidth, columns) + wide - 1) / wide;

            // The four areas of the workspace, each on a line of the cache.
            var areas = GetOrderedAreas<T>(rows, columns, shared, order, vectors);
            var packedLeft = (T*)workspace;
            var packedRight = (T*)(workspace + areas.Left);
            var scratch = (T*)(workspace + areas.Left + areas.Right);
            var edge = (T*)(workspace + areas.Left + areas.Right + areas.Scratch);
            for (long across = 0; across < columns; across += BlockWidth)
            {
                var width = Math.Min(BlockWidth, columns - across);
                for (long first = 0; first < shared; first += deepest)
                {
                    var depth = (int)Math.Min(deepest, shared - first);

                    // The first block's sums are stored, and the later
                    // ones' added: the product is never cleared.
                    var isFirst = first == 0;
                    for (long panelStart = 0; panelStart < width; panelStart += wide)
                    {
                        PackRightPadded(right + (first * rightRowStride) + ((across + panelStart) * rightColumnStride), rightRowStride, rightColumnStride, packedRight + (panelStart * depth), wide, (int)Math.Min(wide, width - panelStart), depth);
                    }

                    for (long top = 0; top < rows; top += blockHeight)
                    {
                        var height = (int)Math.Min(blockHeight, rows - top);
                        var tiled = height / tall * tall;
                        var rest = height - tiled;
                        var block = left + (top * leftRowStride) + (first * leftColumnStride);
                        PackLeft(block, leftRowStride, leftColumnStride, packedLeft, tiled, tall, depth, vectors);
                        if (rest > 0)
                        {
                            PackLeftPadded(vectors, block + (tiled * leftRowStride), leftRowStride, leftColumnStride, packedLeft + ((long)tiled * depth), rest, tall, depth);
                        }

                        for (long panelStart = 0; panelStart < width; panelStart += wide)
                        {
                            var panel = packedRight + (panelStart * depth);
                            var at = product + top + ((across + panelStart) * rows);
                            var valid = (int)Math.Min(wide, width - panelStart);
                            if (valid == wide)
                            {
                                AddOrdered<T, TArithmetic>(isCascade, vectors, packedLeft, (long)tall * depth, tall, panel, at, rows, tiled, depth, part, group, isFirst, scratch);
                            }
                            else
                            {
                                for (var row = 0; row < tiled; row += tall)
                                {
                                    AddEdgeTile<T, TArithmetic>(isCascade, vectors, packedLeft + ((long)row * depth), panel, at + row, rows, tall, valid, tall, wide, depth, part, group, isFirst, scratch, edge);
                                }
                            }

                            if (rest > 0)
                            {
                                AddEdgeTile<T, TArithmetic>(isCascade, vectors, packedLeft + ((long)tiled * depth), panel, at + tiled, rows, rest, valid, tall, wide, depth, part, group, isFirst, scratch, edge);
                            }
                        }
                    }
                }
            }
        }

        // A length in bytes rounded up to whole lines of the cache.
        private static long Align(long bytes) => (bytes + CacheLine - 1) / CacheLine * CacheLine;

        // The micro-kernel of the order's kind.
        private static void AddOrdered<T, TArithmetic>(bool isCascade, MicroKernelShape.VectorKind vectors, T* left, long leftTileStride, long leftStepStride, T* right, T* product, long productStride, int height, int depth, int part, int group, bool isFirst, T* scratch)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
        {
            if (isCascade)
            {
                AddCascade<T, TArithmetic>(vectors, left, leftTileStride, leftStepStride, right, product, productStride, height, depth, part, group, isFirst, scratch);
            }
            else
            {
                AddTiers<T, TArithmetic>(vectors, left, leftTileStride, leftStepStride, right, product, productStride, height, depth, part, group, isFirst, scratch);
            }
        }

        // The tile the micro-kernels of a list take for the kind of vector given.
        private static MicroKernelShape GetTile(IReadOnlyList<MicroKernelShape> tiles, MicroKernelShape.VectorKind vectors)
        {
            foreach (var tile in tiles)
            {
                if (tile.Vectors == vectors)
                {
                    return tile;
                }
            }

            throw new ArgumentOutOfRangeException(nameof(vectors));
        }

        // The micro-kernel of the order's kind that reads the matrices where
        // they lie: the tile, or what takes the rows or the columns it leaves.
        private static void AddOrderedInPlace<T, TArithmetic>(bool isCascade, MicroKernelShape.VectorKind vectors, bool isOneVectorTall, bool isOneColumnWide, T* left, long leftTileStride, long leftStepStride, T* right, long rightColumnStride, T* product, long productStride, int height, int depth, int part, int group, bool isFirst, T* scratch)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
        {
            if (isCascade)
            {
                AddCascadeInPlace<T, TArithmetic>(vectors, isOneVectorTall, isOneColumnWide, left, leftTileStride, leftStepStride, right, rightColumnStride, product, productStride, height, depth, part, group, isFirst, scratch);
            }
            else
            {
                AddTiersInPlace<T, TArithmetic>(vectors, isOneVectorTall, isOneColumnWide, left, leftTileStride, leftStepStride, right, rightColumnStride, product, productStride, height, depth, part, group, isFirst, scratch);
            }
        }

        // The same for one vector of rows of which the first matrix has
        // only the first, read under a mask.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void AddOrderedInPlaceUnderMask<T, TArithmetic>(bool isCascade, MicroKernelShape.VectorKind vectors, bool isOneColumnWide, T* left, long leftTileStride, long leftStepStride, T* right, long rightColumnStride, T* product, long productStride, int height, int depth, int part, int group, bool isFirst, T* scratch, int rows)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
        {
            if (isCascade)
            {
                AddCascadeInPlaceUnderMask<T, TArithmetic>(vectors, isOneColumnWide, left, leftTileStride, leftStepStride, right, rightColumnStride, product, productStride, height, depth, part, group, isFirst, scratch, rows);
            }
            else
            {
                AddTiersInPlaceUnderMask<T, TArithmetic>(vectors, isOneColumnWide, left, leftTileStride, leftStepStride, right, rightColumnStride, product, productStride, height, depth, part, group, isFirst, scratch, rows);
            }
        }

        // Whether the processor reads a vector's first elements alone, in
        // vectors of the kind given.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool HasMasks<T>(MicroKernelShape.VectorKind vectors)
            where T : unmanaged, INumber<T> =>
            vectors switch
            {
                MicroKernelShape.VectorKind.Bits512 => KernelVector512<T>.HasMasks,
                MicroKernelShape.VectorKind.Bits256 => KernelVector256<T>.HasMasks,
                MicroKernelShape.VectorKind.Bits128 => KernelVector128<T>.HasMasks,
                _ => false,
            };

        // A tile that the product's edge cuts, in rows or in columns: taken
        // whole in a tile of its own, by the micro-kernel that takes every
        // other, so that an element at the edge has the order of any other;
        // what the product has of it is copied in before and out after.
        // The panels it reads are packed with zeros past the edge.
        private static void AddEdgeTile<T, TArithmetic>(bool isCascade, MicroKernelShape.VectorKind vectors, T* left, T* right, T* product, long productStride, int validRows, int validColumns, int tall, int wide, int depth, int part, int group, bool isFirst, T* scratch, T* edge)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
        {
            if (!isFirst)
            {
                // Zeros where the product has nothing, so that no chance
                // value is added to, slowly, as one too small for the type.
                NativeMemory.Clear(edge, (nuint)((long)tall * wide * sizeof(T)));
                for (var column = 0; column < validColumns; column++)
                {
                    new ReadOnlySpan<T>(product + (column * productStride), validRows).CopyTo(new Span<T>(edge + ((long)column * tall), validRows));
                }
            }

            AddOrdered<T, TArithmetic>(isCascade, vectors, left, 0, tall, right, edge, tall, tall, depth, part, group, isFirst, scratch);
            for (var column = 0; column < validColumns; column++)
            {
                new ReadOnlySpan<T>(edge + ((long)column * tall), validRows).CopyTo(new Span<T>(product + (column * productStride), validRows));
            }
        }

        // Fewer rows of a block of the first matrix than a tile is tall,
        // copied into one panel as PackLeft copies whole ones, with zeros
        // for the rows the block has not.
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private static void PackLeftPadded<T>(MicroKernelShape.VectorKind vectors, T* block, long rowStride, long columnStride, T* packed, int height, int tall, int depth)
            where T : unmanaged, INumber<T>
        {
            // Rows that lie together go a vector at a time, the last under
            // a mask, and each is stored as wide as the tile reads it:
            // copied in smaller pieces, every vector the tile first read
            // waited on its pieces, and a product of four rows took five
            // times as long as one of eight.
            if (rowStride == 1)
            {
                if (vectors == MicroKernelShape.VectorKind.Bits512 && KernelVector512<T>.HasMasks)
                {
                    PackLeftPaddedUnderMask<T, Vector512<T>, KernelVector512<T>>(block, columnStride, packed, height, tall, depth);
                    return;
                }

                if (vectors == MicroKernelShape.VectorKind.Bits256 && KernelVector256<T>.HasMasks)
                {
                    PackLeftPaddedUnderMask<T, Vector256<T>, KernelVector256<T>>(block, columnStride, packed, height, tall, depth);
                    return;
                }

                if (vectors == MicroKernelShape.VectorKind.Bits128 && KernelVector128<T>.HasMasks)
                {
                    PackLeftPaddedUnderMask<T, Vector128<T>, KernelVector128<T>>(block, columnStride, packed, height, tall, depth);
                    return;
                }
            }

            for (var step = 0; step < depth; step++)
            {
                var into = new Span<T>(packed + ((long)step * tall), tall);
                if (rowStride == 1)
                {
                    new ReadOnlySpan<T>(block + (step * columnStride), height).CopyTo(into);
                }
                else
                {
                    // Rows that lie apart, brought together.
                    var from = block + (step * columnStride);
                    for (var row = 0; row < height; row++)
                    {
                        into[row] = from[row * rowStride];
                    }
                }

                into[height..].Clear();
            }
        }

        // The same in vectors of one width, which the panel is a whole
        // number of: what the mask leaves out is not read, and is zero in
        // what is stored.
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private static void PackLeftPaddedUnderMask<T, TVector, TWidth>(T* block, long columnStride, T* packed, int height, int tall, int depth)
            where T : unmanaged, INumber<T>
            where TVector : unmanaged
            where TWidth : struct, IKernelVector<TVector, T>
        {
            var lanes = TWidth.Count;
            var whole = height / lanes * lanes;
            var mask = TWidth.CreateMask(height - whole);
            for (var step = 0; step < depth; step++)
            {
                var from = block + (step * columnStride);
                var into = packed + ((long)step * tall);
                var row = 0;
                for (; row < whole; row += lanes)
                {
                    TWidth.Store(TWidth.Load(from + row), into + row);
                }

                if (row < height)
                {
                    TWidth.Store(TWidth.LoadFirst(from + row, mask), into + row);
                    row += lanes;
                }

                for (; row < tall; row += lanes)
                {
                    TWidth.Store(default, into + row);
                }
            }
        }

        // As PackRight, of so many columns of the block, with zeros for
        // the columns a panel is wider than the block has left.
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private static void PackRightPadded<T>(T* block, long rowStride, long columnStride, T* packed, int wide, int valid, int depth)
            where T : unmanaged
        {
            for (var step = 0; step < depth; step++)
            {
                var into = packed + ((long)step * wide);
                for (var column = 0; column < valid; column++)
                {
                    into[column] = block[(step * rowStride) + (column * columnStride)];
                }

                for (var column = valid; column < wide; column++)
                {
                    into[column] = default;
                }
            }
        }
    }

    /// <content>
    /// <c>MATMUL</c> in an order, one element at a time: what each order
    /// means.
    /// </content>
    internal static partial class Scalar
    {
        /// <summary>Gives the product of two matrices one element at a time, each element's sum taken in the order given: the definition of the order, which the other backends are held to.</summary>
        /// <typeparam name="T">The type of an element.</typeparam>
        /// <typeparam name="TArithmetic">The arithmetic each product and sum is taken in.</typeparam>
        /// <param name="left">The first element of the first matrix, whose rows lie one after another.</param>
        /// <param name="leftColumnStride">How many elements lie from one column of the first matrix to the next.</param>
        /// <param name="right">The first element of the second matrix, whose rows lie one after another.</param>
        /// <param name="rightColumnStride">How many elements lie from one column of the second matrix to the next.</param>
        /// <param name="product">The first element of the product, whose elements lie one after another, column after column.</param>
        /// <param name="rows">How many rows the first matrix and the product have.</param>
        /// <param name="columns">How many columns the second matrix and the product have.</param>
        /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
        /// <param name="order">The order of each element's sum; of parts, tiers or a cascade, not compensated.</param>
        public static void MultiplyMatrices<T, TArithmetic>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long rows, long columns, long shared, SummationOrder order)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
        {
            // What a cascade holds of the parts so far: a sum for every
            // level a count of 64 bits can carry to.
            var held = stackalloc T[64];
            for (long column = 0; column < columns; column++)
            {
                for (long row = 0; row < rows; row++)
                {
                    product[row + (column * rows)] = SumProducts<T, TArithmetic>(left + row, leftColumnStride, right + (column * rightColumnStride), shared, order, held);
                }
            }
        }

        // One element: its products block after block, each block's sum
        // taken in the order's way from nothing, the first block's kept and
        // each later one's added to the blocks' before it.
        private static T SumProducts<T, TArithmetic>(T* left, long leftStride, T* right, long length, SummationOrder order, T* held)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
        {
            if (order.Kind == SummationKind.Compensated)
            {
                return SumDot2<T, TArithmetic>(left, leftStride, right, length);
            }

            var deepest = order.BlockDepth > 0 ? order.BlockDepth : Math.Max(length, 1);
            var isCompensated = order.IsCompensatedOver(length);
            var total = T.Zero;
            var error = T.Zero;
            for (long first = 0; first < length; first += deepest)
            {
                var ofBlock = SumBlock<T, TArithmetic>(left + (first * leftStride), leftStride, right + first, Math.Min(deepest, length - first), order, held);
                if (first == 0)
                {
                    total = ofBlock;
                }
                else if (isCompensated)
                {
                    // The addition's own rounding error, Knuth's TwoSum.
                    var after = total + ofBlock;
                    var added = after - total;
                    error += (total - (after - added)) + (ofBlock - added);
                    total = after;
                }
                else
                {
                    total += ofBlock;
                }
            }

            // An infinity or a not-a-number is given as it is.
            return isCompensated && T.IsFinite(total) ? total + error : total;
        }

        /// <summary>Gives the sum of one block of an element's products, taken from nothing in the order's way.</summary>
        /// <typeparam name="T">The type of an element.</typeparam>
        /// <typeparam name="TArithmetic">The arithmetic each product and sum is taken in.</typeparam>
        /// <param name="left">The element's row of the first matrix, at the block's first step.</param>
        /// <param name="leftStride">How many elements lie from one step of it to the next.</param>
        /// <param name="right">The element's column of the second matrix, at the block's first step.</param>
        /// <param name="depth">How many products the block holds.</param>
        /// <param name="order">The order; its depth is the caller's to have divided the sum by.</param>
        /// <param name="held">Room for 64 values, which a cascade holds its parts' sums in.</param>
        /// <returns>The block's sum.</returns>
        internal static T SumBlock<T, TArithmetic>(T* left, long leftStride, T* right, long depth, SummationOrder order, T* held)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
        {
            if (order.Kind == SummationKind.Stripes)
            {
                return SumStripes<T, TArithmetic>(left, leftStride, right, depth, order.PartLength);
            }

            var part = order.PartLength > 0 ? order.PartLength : depth;
            return order.Kind == SummationKind.Cascade
                ? SumCascade<T, TArithmetic>(left, leftStride, right, depth, part, held)
                : SumTiers<T, TArithmetic>(left, leftStride, right, depth, part, order.Kind == SummationKind.Tiers ? order.GroupLength : depth);
        }

        /// <summary>Gives the sum of an element's products taken in stripes: so many lanes, each the products that many apart added one after another from nothing, and the lanes added the halves together until one is left.</summary>
        /// <typeparam name="T">The type of an element.</typeparam>
        /// <typeparam name="TArithmetic">The arithmetic each product and sum is taken in.</typeparam>
        /// <param name="left">The element's row of the first matrix, at the first step.</param>
        /// <param name="leftStride">How many elements lie from one step of it to the next.</param>
        /// <param name="right">The element's column of the second matrix, at the first step.</param>
        /// <param name="depth">How many products there are.</param>
        /// <param name="lanes">How many lanes, a power of two.</param>
        /// <returns>The sum.</returns>
        internal static T SumStripes<T, TArithmetic>(T* left, long leftStride, T* right, long depth, int lanes)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
        {
            var lane = stackalloc T[lanes];
            new Span<T>(lane, lanes).Clear();
            for (long step = 0; step < depth; step++)
            {
                var at = step & (lanes - 1);
                lane[at] = TArithmetic.MultiplyAdd(left[step * leftStride], right[step], lane[at]);
            }

            for (var width = lanes; width > 1; width /= 2)
            {
                for (var index = 0; index < width / 2; index++)
                {
                    lane[index] += lane[index + (width / 2)];
                }
            }

            return lane[0];
        }

        // A block in parts and tiers: each part one sum from nothing; the
        // parts of a group added one after another, and the groups likewise.
        private static T SumTiers<T, TArithmetic>(T* left, long leftStride, T* right, long depth, long part, long group)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
        {
            var ofBlock = T.Zero;
            for (long outer = 0; outer < depth; outer += group)
            {
                var end = Math.Min(depth, outer + group);
                var ofGroup = T.Zero;
                for (var first = outer; first < end; first += part)
                {
                    var ofPart = SumPart<T, TArithmetic>(left, leftStride, right, first, Math.Min(end, first + part));
                    ofGroup = first == outer ? ofPart : ofGroup + ofPart;
                }

                ofBlock = outer == 0 ? ofGroup : ofBlock + ofGroup;
            }

            return ofBlock;
        }

        // A block as a cascade: each part one sum from nothing, folded
        // into the sums held of as many parts as a counter in binary
        // carries, the earlier first; what is held at the end added from
        // the longest held to the shortest.
        private static T SumCascade<T, TArithmetic>(T* left, long leftStride, T* right, long depth, long part, T* held)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
        {
            long count = 0;
            for (long first = 0; first < depth; first += part)
            {
                var ofPart = SumPart<T, TArithmetic>(left, leftStride, right, first, Math.Min(depth, first + part));
                var level = 0;
                for (var bits = count; (bits & 1) == 1; bits >>= 1, level++)
                {
                    ofPart = held[level] + ofPart;
                }

                held[level] = ofPart;
                count++;
            }

            var top = BitOperations.Log2((ulong)count);
            var ofBlock = held[top];
            for (var below = top - 1; below >= 0; below--)
            {
                if (((count >> below) & 1) == 1)
                {
                    ofBlock += held[below];
                }
            }

            return ofBlock;
        }

        // One part: its products added one after another, from nothing.
        private static T SumPart<T, TArithmetic>(T* left, long leftStride, T* right, long first, long last)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
        {
            var sum = T.Zero;
            for (var step = first; step < last; step++)
            {
                sum = TArithmetic.MultiplyAdd(left[step * leftStride], right[step], sum);
            }

            return sum;
        }
    }

    // The routines that add blocks one after another take no order that
    // asks for more over this length: that is MultiplyOrderedCompensated's,
    // or MultiplyDot2's.
    // Written into each of them, the refusal apart, since a very small
    // product takes about as long as a few calls do.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void RequireBlocksInTurn(SummationOrder order, long shared)
    {
        if (order.Kind is SummationKind.Compensated or SummationKind.Stripes || order.IsCompensatedOver(shared))
        {
            ThrowKeepsErrors(order, shared);
        }
    }

    [DoesNotReturn]
    private static void ThrowKeepsErrors(SummationOrder order, long shared) =>
        throw new ArgumentException($"The order {order} over {shared} products keeps errors or takes the sum in lanes, neither of which this routine does.", nameof(order));
}
