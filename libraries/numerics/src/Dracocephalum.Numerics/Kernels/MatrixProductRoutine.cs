// SPDX-License-Identifier: Apache-2.0
// Part of Dracocephalum.Numerics: kernels of numerical work over many elements at once.

#nullable enable

namespace Dracocephalum.Numerics.Kernels;

/// <summary>
/// The routines of the kernel that take a product of matrices, of which a
/// <see cref="MatrixProductPlan"/> names one.
/// </summary>
internal enum MatrixProductRoutine
{
    /// <summary>One element at a time, in the textbook's order: where the platform has no vectors.</summary>
    Scalar,

    /// <summary>One element at a time, in the textbook's order: a product of so few products that vectors would cost more to set up than they save, and one of a single element, whose sum from end to end waits on itself whatever works it out.</summary>
    Tiny,

    /// <summary>Plain loops over a very small product, in the textbook's order.</summary>
    Small,

    /// <summary>Tiles over the matrices where they lie, in the textbook's order.</summary>
    Tiled,

    /// <summary>Micro-kernels over packed panels, in the textbook's order.</summary>
    Packed,

    /// <summary>A column by a row, where each element is one product: a vector of the column by each value of the row, in strict arithmetic.</summary>
    ColumnByRow,

    /// <summary>A matrix of one row by a matrix, in the textbook's order: plain loops, the sums of eight columns under way.</summary>
    RowInOrder,

    /// <summary>One element at a time, each sum in an order: where the platform has no vectors.</summary>
    OrderedScalar,

    /// <summary>One element at a time in fused arithmetic, each sum from end to end: a product of few products whose sums are one part of their order.</summary>
    OrderedTiny,

    /// <summary>One element at a time in fused arithmetic, each sum its order's parts added one after another: a product of few products whose sums are several parts.</summary>
    OrderedTinyInParts,

    /// <summary>A matrix of one row by a matrix in fused arithmetic, each sum its order's parts added one after another: plain loops, the sums of eight columns under way.</summary>
    OrderedRowInOrder,

    /// <summary>Plain loops over a very small product, whose sums are short enough that their order is their parts added one after another.</summary>
    OrderedSmall,

    /// <summary>Small tiles over the matrices where they lie, each sum in an order.</summary>
    OrderedInPlace,

    /// <summary>Plain loops, each sum in eight lanes along it, the vectors along the rows.</summary>
    OrderedStriped,

    /// <summary>Micro-kernels over packed panels, each sum in an order.</summary>
    OrderedPacked,

    /// <summary>A column by a row, where each element is one product, in fused arithmetic: what every order of one block gives of such a sum.</summary>
    OrderedColumnByRow,

    /// <summary>A block at a time by one of the three above, the blocks added with their rounding errors kept.</summary>
    OrderedCompensated,

    /// <summary>Every product's and every addition's rounding error kept and added at the end: Ogita, Rump and Oishi's Dot2.</summary>
    Dot2,

    /// <summary>Singles with each sum taken in doubles, by whichever of the routines above takes the doubles' product, and rounded to a single once.</summary>
    Widened,
}
