// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System.Runtime.InteropServices;

namespace Dracocephalum.Fortrania.Runtime;

/// <summary>
/// One dimension of an array that brings its description with it: where
/// its subscripts begin, how many elements lie along it, and how far in
/// memory one of them is from the next. The three are what a dimension
/// has in the descriptor that Fortran 2018 gives a C program, in its
/// order.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
struct FortranArrayDimension
{
    /// <summary>Gets or sets the least subscript of the dimension.</summary>
    public nint LowerBound { get; set; }

    /// <summary>Gets or sets how many elements lie along the dimension; none where it is zero.</summary>
    public nint Extent { get; set; }

    /// <summary>Gets or sets how many bytes lie from one element along the dimension to the next.</summary>
    public nint Stride { get; set; }

    /// <summary>Gets the greatest subscript of the dimension, which is one below the least where it has no elements.</summary>
    public readonly nint UpperBound => LowerBound + Extent - 1;
}
