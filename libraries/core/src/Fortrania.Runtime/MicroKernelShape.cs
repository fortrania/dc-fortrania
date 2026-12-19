// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System.Collections.Generic;

namespace Fortrania.Runtime;

/// <summary>
/// The shape of a micro-kernel: the tile of a product it keeps in
/// registers, so many vectors of rows by so many columns, and the vectors
/// it takes them in.
/// </summary>
/// <param name="Vectors">The vectors a micro-kernel of this shape works in.</param>
/// <param name="Rows">How many vectors of rows the tile is tall.</param>
/// <param name="Columns">How many columns the tile is wide.</param>
/// <remarks>
/// The micro-kernels themselves are written from these shapes by the
/// generator in <c>tools/microkernels</c>, which compiles this file in from
/// here, and are in <c>FortranKernel.MicroKernels.g.cs</c>. This is the one
/// list of which there are, so that the planner chooses from what exists.
/// <c>docs/design/optimization.md</c> has why these shapes.
/// </remarks>
internal readonly record struct MicroKernelShape(MicroKernelShape.VectorKind Vectors, int Rows, int Columns)
{
    /// <summary>The vectors a micro-kernel works in.</summary>
    internal enum VectorKind
    {
        /// <summary><c>Vector&lt;T&gt;</c>, of the width the platform chooses.</summary>
        Natural,

        /// <summary><c>Vector512&lt;T&gt;</c>, where the platform uses vectors of 512 bits.</summary>
        Wide,
    }

    /// <summary>
    /// Gets the shapes the product of matrices is taken in: for each kind of
    /// vector, the tile a block of the product is taken by.
    /// </summary>
    /// <remarks>
    /// Measured on a processor that has vectors of 512 bits: 4 by 6 there,
    /// 24 sums under way, came nearest its peak; 3 by 4 in vectors of 256
    /// bits was as fast as larger tiles, and its 12 sums leave room in the
    /// 16 registers of a processor that has no more.
    /// </remarks>
    internal static IReadOnlyList<MicroKernelShape> Tiles { get; } =
    [
        new(VectorKind.Wide, 4, 6),
        new(VectorKind.Natural, 3, 4),
    ];

    /// <summary>
    /// Gets the shapes a product is taken in where its sums follow a
    /// <c>SummationOrder</c>: for each kind of vector, the tile.
    /// </summary>
    /// <remarks>
    /// Measured on a processor that has vectors of 512 bits, against two
    /// libraries of linear algebra: 2 by 14, 28 sums under way, reads half
    /// as much of the first matrix for each operation as 4 by 6 and was the
    /// faster by a quarter, with blocks of 256 of the shared dimension.
    /// The narrower vectors keep the tile above until they are measured.
    /// </remarks>
    internal static IReadOnlyList<MicroKernelShape> OrderedTiles { get; } =
    [
        new(VectorKind.Wide, 2, 14),
        new(VectorKind.Natural, 3, 4),
    ];

    /// <summary>
    /// Gets the shapes a small product is taken in where its sums follow a
    /// <c>SummationOrder</c>, both matrices read where they lie: for each
    /// kind of vector, the tile, which leaves rows and columns to the
    /// three shapes below.
    /// </summary>
    /// <remarks>
    /// Four columns, since each is read by an address of its own and a
    /// routine has few registers for addresses; two vectors of rows, eight
    /// sums under way, as the tiles that take a small product in strict
    /// arithmetic.
    /// </remarks>
    internal static IReadOnlyList<MicroKernelShape> OrderedInPlaceTiles { get; } =
    [
        new(VectorKind.Wide, 2, 4),
        new(VectorKind.Natural, 2, 4),
    ];

    /// <summary>Gets the shape that takes the rows a tile of this shape leaves: one vector tall, as wide.</summary>
    internal MicroKernelShape LeftoverRows => this with { Rows = 1 };

    /// <summary>Gets the shape that takes the columns a tile of this shape leaves: as tall, one column wide.</summary>
    internal MicroKernelShape LeftoverColumns => this with { Columns = 1 };

    /// <summary>Gets the shape that takes what both leave: one vector by one column.</summary>
    internal MicroKernelShape LeftoverCorner => this with { Rows = 1, Columns = 1 };

    /// <summary>Gets the name of the micro-kernel of this shape, as the generated file has it.</summary>
    internal string Name => $"{Vectors}{Rows}By{Columns}";
}
