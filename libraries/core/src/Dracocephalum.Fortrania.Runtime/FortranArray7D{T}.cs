// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System.Runtime.InteropServices;

namespace Dracocephalum.Fortrania.Runtime;

/// <summary>
/// An array of 7 dimensions that brings its description with it: a
/// <see cref="FortranArrayDescriptor{T}"/> and the room for its
/// dimensions, in one piece. A routine declares one for an allocatable
/// array of that rank. The elements are not in it.
/// </summary>
/// <typeparam name="T">The type of an element.</typeparam>
[StructLayout(LayoutKind.Sequential)]
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
struct FortranArray7D<T>
    where T : unmanaged
{
    /// <summary>Gets or sets where the elements lie and what they are.</summary>
    public FortranArrayDescriptor<T> Descriptor { get; set; }

    /// <summary>Gets or sets the first dimension.</summary>
    public FortranArrayDimension Dimension1 { get; set; }

    /// <summary>Gets or sets the second dimension.</summary>
    public FortranArrayDimension Dimension2 { get; set; }

    /// <summary>Gets or sets the third dimension.</summary>
    public FortranArrayDimension Dimension3 { get; set; }

    /// <summary>Gets or sets the fourth dimension.</summary>
    public FortranArrayDimension Dimension4 { get; set; }

    /// <summary>Gets or sets the fifth dimension.</summary>
    public FortranArrayDimension Dimension5 { get; set; }

    /// <summary>Gets or sets the sixth dimension.</summary>
    public FortranArrayDimension Dimension6 { get; set; }

    /// <summary>Gets or sets the seventh dimension.</summary>
    public FortranArrayDimension Dimension7 { get; set; }
}
