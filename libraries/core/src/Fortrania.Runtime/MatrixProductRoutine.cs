// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

namespace Fortrania.Runtime;

/// <summary>
/// The routines of the kernel that take a product of matrices, of which a
/// <see cref="MatrixProductPlan"/> names one.
/// </summary>
internal enum MatrixProductRoutine
{
    /// <summary>One element at a time, in the textbook's order: where the platform has no vectors.</summary>
    Scalar,

    /// <summary>Plain loops over a very small product, in the textbook's order.</summary>
    Small,

    /// <summary>Tiles over the matrices where they lie, in the textbook's order.</summary>
    Tiled,

    /// <summary>Micro-kernels over packed panels, in the textbook's order.</summary>
    Packed,

    /// <summary>One element at a time, each sum in an order: where the platform has no vectors.</summary>
    OrderedScalar,

    /// <summary>Plain loops over a very small product, whose sums are short enough that their order is their parts added one after another.</summary>
    OrderedSmall,

    /// <summary>Small tiles over the matrices where they lie, each sum in an order.</summary>
    OrderedInPlace,

    /// <summary>Plain loops, each sum in eight lanes along it, the vectors along the rows.</summary>
    OrderedStriped,

    /// <summary>Micro-kernels over packed panels, each sum in an order.</summary>
    OrderedPacked,

    /// <summary>A block at a time by one of the three above, the blocks added with their rounding errors kept.</summary>
    OrderedCompensated,

    /// <summary>Every product's and every addition's rounding error kept and added at the end: Ogita, Rump and Oishi's Dot2.</summary>
    Dot2,
}
