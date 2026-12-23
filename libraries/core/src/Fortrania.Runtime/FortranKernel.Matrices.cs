// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace Fortrania.Runtime;

/// <content>
/// <c>MATMUL</c>: the product of two matrices, on each backend.
/// </content>
internal static unsafe partial class FortranKernel
{
    // The part of the shared dimension a block of the SIMD backend takes:
    // what of each matrix stays in the processor's caches while the tiles
    // of the product are worked through. It changes no bit: every element
    // has its products added in order whatever the blocks. 128 was the
    // fastest of 128, 256, 384 and 512 with packing, on a processor of 512
    // bits. A sum taken in an order has blocks of its own, the order's.
    private const long BlockDepth = 128;

    /// <content>
    /// <c>MATMUL</c> blocked for the cache and tiled for the registers.
    /// </content>
    internal static partial class Simd
    {
        // The rows of the first matrix a block takes.
        private const long BlockHeight = 512;

        // The columns of the second matrix a block takes when it is packed,
        // so that what is packed of it stays in the largest cache.
        private const long BlockWidth = 4096;

        // How many products a product of matrices takes before packing pays
        // for itself, for each kind of vector; below it, the tiles read the
        // matrices where they lie, faster while what they read fits the
        // caches. Measured in one process against the tiles, on a processor
        // of 512 bits: packing came even at about 192 by 192 by 192 in vectors
        // of 512 bits and at about 320 in vectors of 256, and is taken a
        // little after.
        private const long PackingVolumeWide = 192L * 192 * 192;
        private const long PackingVolumeNarrower = 352L * 352 * 352;

        // How many products a product of matrices of few rows may take and
        // still go by plain loops. Measured against the tiles in vectors of
        // 512 bits: from two fifths of their time to all of it up to 16 by
        // 16 by 16, a quarter at 3 by 24 by 24, and more than theirs from
        // 24 by 24 by 24, as at 100 rows by 4 by 4.
        private const long SmallVolume = 16L * 16 * 16;

        // How many products a product may take and go by the plain loops
        // that keep eight sums under way, on a processor with 32
        // registers. Measured against the tiles in vectors of 512 bits,
        // cubes of 16 to 128 a side: four fifths of their time at 32 and
        // at 64, nine tenths at 16, 24 and 40, and a few hundredths
        // under theirs at 96 and at 128, past which nothing was tried.
        private const long WideVolume = 128L * 128 * 128;

        // How many products a product of matrices may take and go one
        // element at a time: fewer cost more to set vectors up for than
        // vectors save. Measured against the plain loops in vectors of 512
        // bits, in either arithmetic: half their time at 2 by 2 by 2 and
        // at 3 rows by one column by 3, two thirds at 4 by one by 4,
        // about theirs at 3 by 3 by 3, and more than theirs from 4 by 3
        // by 4.
        private const long TinyVolume = 27;

        // The rows from which a column by a row is its own routine's
        // however few its products: 4 by 4 took a fifth longer one
        // element at a time.
        private const long ColumnByRowRows = 4;

        /// <summary>Gives the product of two matrices, as <c>MATMUL</c> does, with the vectors of the platform.</summary>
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
        /// <param name="maxVectorBitWidth">The most bits a vector may have: what the workspace was sized by.</param>
        /// <param name="workspace">Memory of as many bytes as <see cref="PlanStrict{T}"/> asks for these sizes and these vectors, on a line of the cache; nothing where it asks for none.</param>
        public static void MultiplyMatrices<T, TArithmetic>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long rows, long columns, long shared, int maxVectorBitWidth, byte* workspace)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
        {
            var plan = PlanStrict<T>(rows, columns, shared, maxVectorBitWidth);
            if (plan.Routine == MatrixProductRoutine.Packed)
            {
                MultiplyPacked<T, TArithmetic>(left, 1, leftColumnStride, right, 1, rightColumnStride, product, rows, columns, shared, plan.Vectors, workspace);
            }
            else if (plan.Routine == MatrixProductRoutine.Tiny)
            {
                Scalar.MultiplyMatrices<T, TArithmetic>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared);
            }
            else if (plan.Routine == MatrixProductRoutine.ColumnByRow)
            {
                MultiplyColumnByRow<T, TArithmetic>(left, right, rightColumnStride, product, rows, columns, plan.Vectors);
            }
            else if (plan.Routine == MatrixProductRoutine.RowInOrder)
            {
                MultiplyRowInOrder<T, TArithmetic>(left, leftColumnStride, right, rightColumnStride, product, columns, shared, Math.Max(shared, 1));
            }
            else if (plan.Routine == MatrixProductRoutine.Small)
            {
                MultiplyOrderedSmall<T, TArithmetic>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, default, plan.Vectors);
            }
            else
            {
                MultiplyTiled<T, TArithmetic>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, plan.Vectors);
            }
        }

        /// <summary>Plans a product of matrices in the textbook's order: the tiles over the matrices where they lie, or packing, for one large enough to pay for it.</summary>
        /// <typeparam name="T">The type of an element, one the platform's vectors take.</typeparam>
        /// <param name="rows">How many rows the first matrix and the product have.</param>
        /// <param name="columns">How many columns the second matrix and the product have.</param>
        /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
        /// <param name="maxVectorBitWidth">The most bits a vector may have.</param>
        /// <returns>The plan, with the bytes of workspace its routine wants.</returns>
        internal static MatrixProductPlan PlanStrict<T>(long rows, long columns, long shared, int maxVectorBitWidth)
            where T : unmanaged, INumber<T>
        {
            var vectors = FortranKernelVectors.ChooseKind<T>(maxVectorBitWidth);

            // A column by a row sums nothing, and has a routine of its
            // own from the rows a vector of 256 bits holds; with fewer it
            // goes as the smallest products do.
            if (shared == 1 && rows >= ColumnByRowRows)
            {
                return new(MatrixProductRoutine.ColumnByRow, default, vectors, 0);
            }

            // One element at a time for the smallest, and for one element
            // of any length: its sum is from end to end, and waits on
            // itself whatever works it out.
            if (rows * columns * shared <= TinyVolume || (rows == 1 && columns == 1))
            {
                return new(MatrixProductRoutine.Tiny, default, vectors, 0);
            }

            if (shared == 1)
            {
                return new(MatrixProductRoutine.ColumnByRow, default, vectors, 0);
            }

            if (rows == 1 && shared > 1)
            {
                return new(MatrixProductRoutine.RowInOrder, default, vectors, 0);
            }

            var lanes = MicroKernelShape.GetLaneCount<T>(vectors);

            // The tiles take two vectors of rows at a time and want as
            // many; with fewer, and few products in all, plain loops are
            // the faster, which take the rows that fill no vector under a
            // mask and set nothing up.
            if (rows <= 2 * lanes && rows * columns * shared <= SmallVolume)
            {
                return new(MatrixProductRoutine.Small, default, vectors, GetOnLinesWorkspaceBytes<T>(rows, columns, shared, FewestColumnsForACopy, vectors));
            }

            // With registers for eight sums and their rows the plain loops
            // keep eight under way, and are the faster of the two as far
            // as they were measured; but for the products of more rows
            // and fewer products than the first test takes, which stay
            // the tiles': 17 by 5 by 9 took a sixth longer by the loops.
            if (FortranKernelVectors.HasThirtyTwoRegisters && rows * columns * shared is > SmallVolume and <= WideVolume)
            {
                return new(MatrixProductRoutine.Small, default, vectors, GetOnLinesWorkspaceBytes<T>(rows, columns, shared, FewestColumnsForACopy, vectors));
            }

            var tile = GetTile(vectors);
            var volume = vectors == MicroKernelShape.VectorKind.Bits512 ? PackingVolumeWide : PackingVolumeNarrower;
            return rows >= tile.Rows * lanes && columns >= tile.Columns && rows * columns * shared >= volume
                ? new(MatrixProductRoutine.Packed, default, vectors, GetPackedWorkspaceBytes<T>(rows, columns, shared))
                : new(MatrixProductRoutine.Tiled, default, vectors, GetOnLinesWorkspaceBytes<T>(rows, columns, shared, FewestColumnsForACopy, vectors));
        }

        /// <summary>Gives how many bytes of workspace <see cref="MultiplyPacked{T, TArithmetic}"/> wants for a product of these sizes: a block of each matrix, packed.</summary>
        /// <typeparam name="T">The type of an element.</typeparam>
        /// <param name="rows">How many rows the first matrix and the product have.</param>
        /// <param name="columns">How many columns the second matrix and the product have.</param>
        /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
        /// <returns>The bytes, a whole number of lines of the cache.</returns>
        internal static long GetPackedWorkspaceBytes<T>(long rows, long columns, long shared)
            where T : unmanaged =>
            shared <= 0 ? 0 : Align(Math.Min(BlockHeight, rows) * Math.Min(BlockDepth, shared) * sizeof(T)) + Align(Math.Min(BlockWidth, columns) * Math.Min(BlockDepth, shared) * sizeof(T));

        /// <summary>Gives the product of two matrices with blocks of each packed into panels, and micro-kernels over them.</summary>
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
        /// <param name="vectors">The vectors the micro-kernels work in; the tests take either, whatever the platform has.</param>
        /// <param name="workspace">Memory of <see cref="GetPackedWorkspaceBytes{T}"/> bytes, on a line of the cache: the caller's, so that whoever calls says where memory comes from, and may keep it from one call to the next.</param>
        internal static void MultiplyPacked<T, TArithmetic>(T* left, long leftRowStride, long leftColumnStride, T* right, long rightRowStride, long rightColumnStride, T* product, long rows, long columns, long shared, MicroKernelShape.VectorKind vectors, byte* workspace)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
        {
            if (rows <= 0 || columns <= 0)
            {
                return;
            }

            NativeMemory.Clear(product, (nuint)(rows * columns * sizeof(T)));
            if (shared <= 0)
            {
                return;
            }

            var tile = GetTile(vectors);
            var lanes = MicroKernelShape.GetLaneCount<T>(vectors);
            var tall = tile.Rows * lanes;
            var wide = tile.Columns;

            var packedLeft = (T*)workspace;
            var packedRight = (T*)(workspace + Align(Math.Min(BlockHeight, rows) * Math.Min(BlockDepth, shared) * sizeof(T)));

            // Each element of the product has the products along the
            // shared dimension added in order, block after block, as the
            // tiled routine adds them: packing moves values, and the
            // blocks divide the product by its elements.
            for (long across = 0; across < columns; across += BlockWidth)
            {
                var width = Math.Min(BlockWidth, columns - across);
                var whole = width / wide * wide;
                for (long first = 0; first < shared; first += BlockDepth)
                {
                    var depth = (int)Math.Min(BlockDepth, shared - first);
                    for (long group = 0; group < whole; group += wide)
                    {
                        PackRight(right + (first * rightRowStride) + ((across + group) * rightColumnStride), rightRowStride, rightColumnStride, packedRight + (group * depth), wide, depth);
                    }

                    // A column the tiles leave is read as a panel one
                    // column wide, which one whose rows lie apart is
                    // packed into.
                    if (rightRowStride != 1)
                    {
                        for (var column = whole; column < width; column++)
                        {
                            PackRight(right + (first * rightRowStride) + ((across + column) * rightColumnStride), rightRowStride, rightColumnStride, packedRight + (column * depth), 1, depth);
                        }
                    }

                    for (long top = 0; top < rows; top += BlockHeight)
                    {
                        var height = (int)Math.Min(BlockHeight, rows - top);
                        var tiled = height / tall * tall;
                        var vectored = height / lanes * lanes;
                        var block = left + (top * leftRowStride) + (first * leftColumnStride);
                        PackLeft(block, leftRowStride, leftColumnStride, packedLeft, tiled, tall, depth, vectors);
                        PackLeft(block + (tiled * leftRowStride), leftRowStride, leftColumnStride, packedLeft + ((long)tiled * depth), vectored - tiled, lanes, depth, vectors);
                        for (long group = 0; group < whole; group += wide)
                        {
                            var at = product + top + ((across + group) * rows);
                            AddTile<T, TArithmetic>(vectors, packedLeft, packedRight + (group * depth), at, rows, tiled, depth);
                            AddLeftoverRows<T, TArithmetic>(vectors, packedLeft + ((long)tiled * depth), packedRight + (group * depth), at + tiled, rows, vectored - tiled, depth);
                        }

                        // A column of the second matrix lies as a panel
                        // one column wide is packed.
                        for (var column = across + whole; column < across + width; column++)
                        {
                            var one = rightRowStride == 1 ? right + first + (column * rightColumnStride) : packedRight + ((column - across) * depth);
                            var at = product + top + (column * rows);
                            AddLeftoverColumns<T, TArithmetic>(vectors, packedLeft, one, at, rows, tiled, depth);
                            AddLeftoverCorner<T, TArithmetic>(vectors, packedLeft + ((long)tiled * depth), one, at + tiled, rows, vectored - tiled, depth);
                        }

                        // The rows that fill no vector, under a mask where
                        // the platform has one and they lie together: one
                        // element at a time they took longer than all the
                        // rest of a product of 199 rows.
                        if (vectored < height && leftRowStride == 1 && TryAddRowsUnderMask<T, TArithmetic>(vectors, block + vectored, leftColumnStride, right + (first * rightRowStride) + (across * rightColumnStride), rightRowStride, rightColumnStride, product + top + vectored + (across * rows), rows, height - vectored, width, depth))
                        {
                            continue;
                        }

                        for (var row = vectored; row < height; row++)
                        {
                            for (var column = across; column < across + width; column++)
                            {
                                AddOneElementApart<T, TArithmetic>(block + (row * leftRowStride), leftColumnStride, right + (first * rightRowStride) + (column * rightColumnStride), rightRowStride, product + top + row + (column * rows), depth);
                            }
                        }
                    }
                }
            }
        }

        /// <summary>Gives the product of two matrices with the tiles reading the matrices where they lie.</summary>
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
        /// <param name="vectors">The widest vectors the plan takes: where they are of 512 bits the rows are taken in those first; the tests take either, whatever the platform has.</param>
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        internal static void MultiplyTiled<T, TArithmetic>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long rows, long columns, long shared, MicroKernelShape.VectorKind vectors)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
        {
            if (rows <= 0 || columns <= 0)
            {
                return;
            }

            NativeMemory.Clear(product, (nuint)(rows * columns * sizeof(T)));
            var isWide = vectors == MicroKernelShape.VectorKind.Bits512;

            // The rows the last whole vector leaves are taken under a
            // mask, every column of them, where the platform has one.
            var narrow = (MicroKernelShape.VectorKind)(Vector<T>.Count * sizeof(T) * 8);
            var lanes = Vector<T>.Count;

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
                    var whole = height / lanes * lanes;
                    if (whole < height && TryAddRowsUnderMask<T, TArithmetic>(narrow, block + whole, leftColumnStride, right + first, 1, rightColumnStride, product + top + whole, rows, height - whole, columns, depth))
                    {
                        height = whole;
                    }

                    long column = 0;
                    for (; column + 4 <= columns; column += 4)
                    {
                        AddFourColumns<T, TArithmetic>(block, leftColumnStride, right + first + (column * rightColumnStride), rightColumnStride, product + top + (column * rows), rows, height, depth, isWide);
                    }

                    for (; column < columns; column++)
                    {
                        AddOneColumn<T, TArithmetic>(block, leftColumnStride, right + first + (column * rightColumnStride), product + top + (column * rows), height, depth, isWide);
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
        private static void AddFourColumns<T, TArithmetic>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long productColumnStride, long height, long depth, bool isWide)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
        {
            var width = Vector<T>.Count;
            var right1 = right + rightColumnStride;
            var right2 = right1 + rightColumnStride;
            var right3 = right2 + rightColumnStride;
            var product1 = product + productColumnStride;
            var product2 = product1 + productColumnStride;
            var product3 = product2 + productColumnStride;
            var row = isWide
                ? AddFourColumnsWide<T, TArithmetic>(left, leftColumnStride, right, rightColumnStride, product, productColumnStride, height, depth)
                : 0;
            for (; row + (2 * width) <= height; row += 2 * width)
            {
                var c00 = BeginSum<T, TArithmetic>(product + row);
                var c10 = BeginSum<T, TArithmetic>(product + row + width);
                var c01 = BeginSum<T, TArithmetic>(product1 + row);
                var c11 = BeginSum<T, TArithmetic>(product1 + row + width);
                var c02 = BeginSum<T, TArithmetic>(product2 + row);
                var c12 = BeginSum<T, TArithmetic>(product2 + row + width);
                var c03 = BeginSum<T, TArithmetic>(product3 + row);
                var c13 = BeginSum<T, TArithmetic>(product3 + row + width);
                var a = left + row;
                for (long step = 0; step < depth; step++, a += leftColumnStride)
                {
                    var a0 = Vector.Load(a);
                    var a1 = Vector.Load(a + width);
                    var b0 = new Vector<T>(right[step]);
                    var b1 = new Vector<T>(right1[step]);
                    var b2 = new Vector<T>(right2[step]);
                    var b3 = new Vector<T>(right3[step]);
                    c00 = TArithmetic.MultiplyAdd(a0, b0, c00);
                    c10 = TArithmetic.MultiplyAdd(a1, b0, c10);
                    c01 = TArithmetic.MultiplyAdd(a0, b1, c01);
                    c11 = TArithmetic.MultiplyAdd(a1, b1, c11);
                    c02 = TArithmetic.MultiplyAdd(a0, b2, c02);
                    c12 = TArithmetic.MultiplyAdd(a1, b2, c12);
                    c03 = TArithmetic.MultiplyAdd(a0, b3, c03);
                    c13 = TArithmetic.MultiplyAdd(a1, b3, c13);
                }

                EndSum<T, TArithmetic>(c00, product + row);
                EndSum<T, TArithmetic>(c10, product + row + width);
                EndSum<T, TArithmetic>(c01, product1 + row);
                EndSum<T, TArithmetic>(c11, product1 + row + width);
                EndSum<T, TArithmetic>(c02, product2 + row);
                EndSum<T, TArithmetic>(c12, product2 + row + width);
                EndSum<T, TArithmetic>(c03, product3 + row);
                EndSum<T, TArithmetic>(c13, product3 + row + width);
            }

            for (; row + width <= height; row += width)
            {
                var c0 = BeginSum<T, TArithmetic>(product + row);
                var c1 = BeginSum<T, TArithmetic>(product1 + row);
                var c2 = BeginSum<T, TArithmetic>(product2 + row);
                var c3 = BeginSum<T, TArithmetic>(product3 + row);
                var a = left + row;
                for (long step = 0; step < depth; step++, a += leftColumnStride)
                {
                    var a0 = Vector.Load(a);
                    c0 = TArithmetic.MultiplyAdd(a0, new Vector<T>(right[step]), c0);
                    c1 = TArithmetic.MultiplyAdd(a0, new Vector<T>(right1[step]), c1);
                    c2 = TArithmetic.MultiplyAdd(a0, new Vector<T>(right2[step]), c2);
                    c3 = TArithmetic.MultiplyAdd(a0, new Vector<T>(right3[step]), c3);
                }

                EndSum<T, TArithmetic>(c0, product + row);
                EndSum<T, TArithmetic>(c1, product1 + row);
                EndSum<T, TArithmetic>(c2, product2 + row);
                EndSum<T, TArithmetic>(c3, product3 + row);
            }

            for (; row < height; row++)
            {
                AddOneElement<T, TArithmetic>(left + row, leftColumnStride, right, product + row, depth);
                AddOneElement<T, TArithmetic>(left + row, leftColumnStride, right1, product1 + row, depth);
                AddOneElement<T, TArithmetic>(left + row, leftColumnStride, right2, product2 + row, depth);
                AddOneElement<T, TArithmetic>(left + row, leftColumnStride, right3, product3 + row, depth);
            }
        }

        // One column of the product, the same way.
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private static void AddOneColumn<T, TArithmetic>(T* left, long leftColumnStride, T* right, T* product, long height, long depth, bool isWide)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
        {
            var width = Vector<T>.Count;
            var row = isWide
                ? AddOneColumnWide<T, TArithmetic>(left, leftColumnStride, right, product, height, depth)
                : 0;
            for (; row + (2 * width) <= height; row += 2 * width)
            {
                var c0 = BeginSum<T, TArithmetic>(product + row);
                var c1 = BeginSum<T, TArithmetic>(product + row + width);
                var a = left + row;
                for (long step = 0; step < depth; step++, a += leftColumnStride)
                {
                    var b = new Vector<T>(right[step]);
                    c0 = TArithmetic.MultiplyAdd(Vector.Load(a), b, c0);
                    c1 = TArithmetic.MultiplyAdd(Vector.Load(a + width), b, c1);
                }

                EndSum<T, TArithmetic>(c0, product + row);
                EndSum<T, TArithmetic>(c1, product + row + width);
            }

            for (; row + width <= height; row += width)
            {
                var c0 = BeginSum<T, TArithmetic>(product + row);
                var a = left + row;
                for (long step = 0; step < depth; step++, a += leftColumnStride)
                {
                    c0 = TArithmetic.MultiplyAdd(Vector.Load(a), new Vector<T>(right[step]), c0);
                }

                EndSum<T, TArithmetic>(c0, product + row);
            }

            for (; row < height; row++)
            {
                AddOneElement<T, TArithmetic>(left + row, leftColumnStride, right, product + row, depth);
            }
        }

        // The rows of four columns that vectors of 512 bits take, where the
        // processor has them and the platform uses them: two such vectors at a
        // time, then one. Gives the first row left for narrower vectors.
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private static long AddFourColumnsWide<T, TArithmetic>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long productColumnStride, long height, long depth)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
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
                var c00 = BeginWideSum<T, TArithmetic>(product + row);
                var c10 = BeginWideSum<T, TArithmetic>(product + row + width);
                var c01 = BeginWideSum<T, TArithmetic>(product1 + row);
                var c11 = BeginWideSum<T, TArithmetic>(product1 + row + width);
                var c02 = BeginWideSum<T, TArithmetic>(product2 + row);
                var c12 = BeginWideSum<T, TArithmetic>(product2 + row + width);
                var c03 = BeginWideSum<T, TArithmetic>(product3 + row);
                var c13 = BeginWideSum<T, TArithmetic>(product3 + row + width);
                var a = left + row;
                for (long step = 0; step < depth; step++, a += leftColumnStride)
                {
                    var a0 = Vector512.Load(a);
                    var a1 = Vector512.Load(a + width);
                    var b0 = Vector512.Create(right[step]);
                    var b1 = Vector512.Create(right1[step]);
                    var b2 = Vector512.Create(right2[step]);
                    var b3 = Vector512.Create(right3[step]);
                    c00 = TArithmetic.MultiplyAdd(a0, b0, c00);
                    c10 = TArithmetic.MultiplyAdd(a1, b0, c10);
                    c01 = TArithmetic.MultiplyAdd(a0, b1, c01);
                    c11 = TArithmetic.MultiplyAdd(a1, b1, c11);
                    c02 = TArithmetic.MultiplyAdd(a0, b2, c02);
                    c12 = TArithmetic.MultiplyAdd(a1, b2, c12);
                    c03 = TArithmetic.MultiplyAdd(a0, b3, c03);
                    c13 = TArithmetic.MultiplyAdd(a1, b3, c13);
                }

                EndSum<T, TArithmetic>(c00, product + row);
                EndSum<T, TArithmetic>(c10, product + row + width);
                EndSum<T, TArithmetic>(c01, product1 + row);
                EndSum<T, TArithmetic>(c11, product1 + row + width);
                EndSum<T, TArithmetic>(c02, product2 + row);
                EndSum<T, TArithmetic>(c12, product2 + row + width);
                EndSum<T, TArithmetic>(c03, product3 + row);
                EndSum<T, TArithmetic>(c13, product3 + row + width);
            }

            for (; row + width <= height; row += width)
            {
                var c0 = BeginWideSum<T, TArithmetic>(product + row);
                var c1 = BeginWideSum<T, TArithmetic>(product1 + row);
                var c2 = BeginWideSum<T, TArithmetic>(product2 + row);
                var c3 = BeginWideSum<T, TArithmetic>(product3 + row);
                var a = left + row;
                for (long step = 0; step < depth; step++, a += leftColumnStride)
                {
                    var a0 = Vector512.Load(a);
                    c0 = TArithmetic.MultiplyAdd(a0, Vector512.Create(right[step]), c0);
                    c1 = TArithmetic.MultiplyAdd(a0, Vector512.Create(right1[step]), c1);
                    c2 = TArithmetic.MultiplyAdd(a0, Vector512.Create(right2[step]), c2);
                    c3 = TArithmetic.MultiplyAdd(a0, Vector512.Create(right3[step]), c3);
                }

                EndSum<T, TArithmetic>(c0, product + row);
                EndSum<T, TArithmetic>(c1, product1 + row);
                EndSum<T, TArithmetic>(c2, product2 + row);
                EndSum<T, TArithmetic>(c3, product3 + row);
            }

            return row;
        }

        // The rows of one column that vectors of 512 bits take, the same way.
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private static long AddOneColumnWide<T, TArithmetic>(T* left, long leftColumnStride, T* right, T* product, long height, long depth)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
        {
            var width = Vector512<T>.Count;
            long row = 0;
            for (; row + (2 * width) <= height; row += 2 * width)
            {
                var c0 = BeginWideSum<T, TArithmetic>(product + row);
                var c1 = BeginWideSum<T, TArithmetic>(product + row + width);
                var a = left + row;
                for (long step = 0; step < depth; step++, a += leftColumnStride)
                {
                    var b = Vector512.Create(right[step]);
                    c0 = TArithmetic.MultiplyAdd(Vector512.Load(a), b, c0);
                    c1 = TArithmetic.MultiplyAdd(Vector512.Load(a + width), b, c1);
                }

                EndSum<T, TArithmetic>(c0, product + row);
                EndSum<T, TArithmetic>(c1, product + row + width);
            }

            for (; row + width <= height; row += width)
            {
                var c0 = BeginWideSum<T, TArithmetic>(product + row);
                var a = left + row;
                for (long step = 0; step < depth; step++, a += leftColumnStride)
                {
                    c0 = TArithmetic.MultiplyAdd(Vector512.Load(a), Vector512.Create(right[step]), c0);
                }

                EndSum<T, TArithmetic>(c0, product + row);
            }

            return row;
        }

        // The tile the micro-kernels take for the kind of vector given.
        // Fewer rows than a vector of this kind holds, every column of
        // them, with the products of one block added under a mask. Says
        // whether the platform has the mask: without it nothing is done,
        // and the rows are the caller's to take one at a time.
        private static bool TryAddRowsUnderMask<T, TArithmetic>(MicroKernelShape.VectorKind vectors, T* left, long leftColumnStride, T* right, long rightRowStride, long rightColumnStride, T* product, long productColumnStride, long count, long columns, long depth)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
        {
            if (vectors == MicroKernelShape.VectorKind.Bits512 && KernelVector512<T>.HasMasks)
            {
                AddRowsUnderMask<T, TArithmetic, Vector512<T>, KernelVector512<T>>(left, leftColumnStride, right, rightRowStride, rightColumnStride, product, productColumnStride, count, columns, depth);
                return true;
            }

            if (vectors == MicroKernelShape.VectorKind.Bits256 && KernelVector256<T>.HasMasks)
            {
                AddRowsUnderMask<T, TArithmetic, Vector256<T>, KernelVector256<T>>(left, leftColumnStride, right, rightRowStride, rightColumnStride, product, productColumnStride, count, columns, depth);
                return true;
            }

            if (vectors == MicroKernelShape.VectorKind.Bits128 && KernelVector128<T>.HasMasks)
            {
                AddRowsUnderMask<T, TArithmetic, Vector128<T>, KernelVector128<T>>(left, leftColumnStride, right, rightRowStride, rightColumnStride, product, productColumnStride, count, columns, depth);
                return true;
            }

            return false;
        }

        // The same in one width: four columns at a time, each element's
        // products added in the order a single element's are, so the mask
        // changes no bit. What the mask leaves out is neither read nor
        // written.
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private static void AddRowsUnderMask<T, TArithmetic, TVector, TWidth>(T* left, long leftColumnStride, T* right, long rightRowStride, long rightColumnStride, T* product, long productColumnStride, long count, long columns, long depth)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
            where TVector : unmanaged
            where TWidth : struct, IKernelVector<TVector, T>
        {
            var mask = TWidth.CreateMask(count);
            long column = 0;
            for (; column + 4 <= columns; column += 4)
            {
                var b0 = right + (column * rightColumnStride);
                var b1 = b0 + rightColumnStride;
                var b2 = b1 + rightColumnStride;
                var b3 = b2 + rightColumnStride;
                var at = product + (column * productColumnStride);
                var c0 = TWidth.LoadFirst(at, mask);
                var c1 = TWidth.LoadFirst(at + productColumnStride, mask);
                var c2 = TWidth.LoadFirst(at + (2 * productColumnStride), mask);
                var c3 = TWidth.LoadFirst(at + (3 * productColumnStride), mask);
                var a = left;
                for (long step = 0; step < depth; step++, a += leftColumnStride)
                {
                    var rowsOfLeft = TWidth.LoadFirst(a, mask);
                    var from = step * rightRowStride;
                    c0 = TWidth.MultiplyAdd<TArithmetic>(rowsOfLeft, TWidth.Create(b0[from]), c0);
                    c1 = TWidth.MultiplyAdd<TArithmetic>(rowsOfLeft, TWidth.Create(b1[from]), c1);
                    c2 = TWidth.MultiplyAdd<TArithmetic>(rowsOfLeft, TWidth.Create(b2[from]), c2);
                    c3 = TWidth.MultiplyAdd<TArithmetic>(rowsOfLeft, TWidth.Create(b3[from]), c3);
                }

                TWidth.StoreFirst(c0, at, mask);
                TWidth.StoreFirst(c1, at + productColumnStride, mask);
                TWidth.StoreFirst(c2, at + (2 * productColumnStride), mask);
                TWidth.StoreFirst(c3, at + (3 * productColumnStride), mask);
            }

            for (; column < columns; column++)
            {
                var b = right + (column * rightColumnStride);
                var at = product + (column * productColumnStride);
                var c = TWidth.LoadFirst(at, mask);
                var a = left;
                for (long step = 0; step < depth; step++, a += leftColumnStride)
                {
                    c = TWidth.MultiplyAdd<TArithmetic>(TWidth.LoadFirst(a, mask), TWidth.Create(b[step * rightRowStride]), c);
                }

                TWidth.StoreFirst(c, at, mask);
            }
        }

        private static MicroKernelShape GetTile(MicroKernelShape.VectorKind vectors)
        {
            foreach (var tile in MicroKernelShape.Tiles)
            {
                if (tile.Vectors == vectors)
                {
                    return tile;
                }
            }

            throw new ArgumentOutOfRangeException(nameof(vectors));
        }

        // A block of the first matrix, so many rows of it, copied into
        // panels as tall as a micro-kernel's tile: within a panel, a step of
        // the shared dimension after another, each step the panel's rows one
        // after another, as the micro-kernel reads them.
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private static void PackLeft<T>(T* block, long rowStride, long columnStride, T* packed, int height, int tall, int depth, MicroKernelShape.VectorKind vectors)
            where T : unmanaged
        {
            if (rowStride != 1)
            {
                PackLeftApart(block, rowStride, columnStride, packed, height, tall, depth, vectors);
                return;
            }

            for (var panel = 0; panel < height; panel += tall)
            {
                var into = packed + ((long)panel * depth);
                for (var step = 0; step < depth; step++)
                {
                    new ReadOnlySpan<T>(block + panel + (step * columnStride), tall).CopyTo(new Span<T>(into + ((long)step * tall), tall));
                }
            }
        }

        // The same of rows that lie apart, which packing brings together:
        // an element at a time, where rows that lie together are copied a
        // panel's worth at once.
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private static void PackLeftApart<T>(T* block, long rowStride, long columnStride, T* packed, int height, int tall, int depth, MicroKernelShape.VectorKind vectors)
            where T : unmanaged
        {
            // A panel is laid out as a block brought together is: its rows
            // one after another, a step of the shared dimension as far
            // from the next as the panel is tall.
            for (var panel = 0; panel < height; panel += tall)
            {
                Gather(block + (panel * rowStride), rowStride, columnStride, packed + ((long)panel * depth), tall, depth, vectors);
            }
        }

        // So many columns of a block of the second matrix copied into one
        // panel: a step of the shared dimension after another, each step the
        // columns' values one after another, as the micro-kernel reads them.
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private static void PackRight<T>(T* block, long rowStride, long columnStride, T* packed, long wide, int depth)
            where T : unmanaged
        {
            for (var step = 0; step < depth; step++)
            {
                for (long column = 0; column < wide; column++)
                {
                    packed[(step * wide) + column] = block[(step * rowStride) + (column * columnStride)];
                }
            }
        }

        // One element of the product, with the products of one block added.
        private static void AddOneElement<T, TArithmetic>(T* left, long leftColumnStride, T* right, T* product, long depth)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
        {
            var sum = *product;
            for (long step = 0; step < depth; step++)
            {
                sum = TArithmetic.MultiplyAdd(left[step * leftColumnStride], right[step], sum);
            }

            *product = sum;
        }

        // The same, of a second matrix whose rows lie apart.
        private static void AddOneElementApart<T, TArithmetic>(T* left, long leftColumnStride, T* right, long rightRowStride, T* product, long depth)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
        {
            var sum = *product;
            for (long step = 0; step < depth; step++)
            {
                sum = TArithmetic.MultiplyAdd(left[step * leftColumnStride], right[step * rightRowStride], sum);
            }

            *product = sum;
        }

        // The sums a tile starts a block with: the product's so far, which
        // the block's products are added on to.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static Vector<T> BeginSum<T, TArithmetic>(T* product)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T> =>
            Vector.Load(product);

        // The same, of vectors of 512 bits.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static Vector512<T> BeginWideSum<T, TArithmetic>(T* product)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T> =>
            Vector512.Load(product);

        // Puts a tile's sums for a block into the product.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void EndSum<T, TArithmetic>(Vector<T> sum, T* product)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T> =>
            sum.Store(product);

        // The same, of vectors of 512 bits.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void EndSum<T, TArithmetic>(Vector512<T> sum, T* product)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T> =>
            sum.Store(product);
    }

    /// <content>
    /// <c>MATMUL</c> one element at a time.
    /// </content>
    internal static partial class Scalar
    {
        /// <summary>Gives the product of two matrices one element at a time, each the sum of the products along the shared dimension, from nothing, in order.</summary>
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
        public static void MultiplyMatrices<T, TArithmetic>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long rows, long columns, long shared)
            where T : unmanaged, INumber<T>
            where TArithmetic : struct, IFortranArithmetic<T>
        {
            for (long column = 0; column < columns; column++)
            {
                for (long row = 0; row < rows; row++)
                {
                    var sum = T.Zero;
                    for (long step = 0; step < shared; step++)
                    {
                        sum = TArithmetic.MultiplyAdd(left[row + (step * leftColumnStride)], right[step + (column * rightColumnStride)], sum);
                    }

                    product[row + (column * rows)] = sum;
                }
            }
        }
    }
}
