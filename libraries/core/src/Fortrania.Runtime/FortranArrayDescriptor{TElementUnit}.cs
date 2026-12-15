// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Fortrania.Runtime;

/// <summary>
/// What an array that brings its description with it is reached by: where
/// its elements lie and what they are, with one
/// <see cref="FortranArrayDimension"/> for each of its dimensions directly
/// after it in memory. The elements are not in it. An array of
/// FORTRAN 77 is an address and nothing more, and has none of this; an
/// allocatable array has one.
/// </summary>
/// <remarks>
/// <para>
/// It is laid out as the descriptor that Fortran 2018 gives a C program
/// is, <c>CFI_cdesc_t</c>: the address, the size of an element and a
/// version first, then the rank, the attribute, here the category, and the type, then the
/// dimensions.
/// </para>
/// <para>
/// It is always reached by its address and does not move. A
/// <see cref="FortranArray1D{TElementUnit}"/> and the types after it are one of these
/// with room for its dimensions, which a routine declares; whatever takes
/// an array of any rank takes the address of this.
/// </para>
/// </remarks>
/// <typeparam name="TElementUnit">
/// What the address points at, an element unit: a number for an array of
/// numbers, whose element is one; <see cref="byte"/> for text, whose
/// element is as many as its length. <see cref="ElementSize"/> is the
/// bytes of the whole element.
/// </typeparam>
[StructLayout(LayoutKind.Sequential)]
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
unsafe struct FortranArrayDescriptor<TElementUnit>
    where TElementUnit : unmanaged
{
    /// <summary>Gets or sets where the first element lies, as the first of its element units, or nothing for an allocatable array that is not allocated.</summary>
    public TElementUnit* Address { get; set; }

    /// <summary>Gets or sets how many bytes one element takes: its element units, times the size of one.</summary>
    public nint ElementSize { get; set; }

    /// <summary>Gets or sets the version of this layout, <see cref="FortranArrayDescriptor.Version"/>.</summary>
    public int Version { get; set; }

    /// <summary>Gets or sets how many dimensions the array has, and so how many <see cref="FortranArrayDimension"/> follow.</summary>
    public byte Rank { get; set; }

    /// <summary>Gets or sets what kind of array it is.</summary>
    public FortranArrayCategory Category { get; set; }

    /// <summary>Gets or sets a number for the type of an element, which nothing reads yet and is zero.</summary>
    public short ElementTypeCode { get; set; }

    /// <summary>Gets how many bytes one element unit takes.</summary>
    public readonly int ElementUnitSize => sizeof(TElementUnit);

    /// <summary>Gets how many element units make one element: the length of text, one for a number. Not <see cref="Count"/>, the elements of the whole array.</summary>
    public readonly nint ElementUnitCount => ElementSize / sizeof(TElementUnit);

    /// <summary>Gets a value indicating whether there is memory behind the array.</summary>
    public readonly bool IsAllocated => Address != null;

    /// <summary>Gets how many elements the array has: the product of what lies along each dimension. Not <see cref="ElementUnitCount"/>, the units of one element.</summary>
    public long Count
    {
        get
        {
            long count = 1;
            for (var index = 0; index < Rank; index++)
            {
                count *= GetDimension(index)->Extent;
            }

            return count;
        }
    }

    /// <summary>Gives one dimension of the array.</summary>
    /// <param name="index">Which, counted from zero.</param>
    /// <returns>The dimension, where it lies after this.</returns>
    public FortranArrayDimension* GetDimension(int index) =>
        (FortranArrayDimension*)((byte*)Unsafe.AsPointer(ref this) + sizeof(FortranArrayDescriptor<TElementUnit>)) + index;

    /// <summary>Gives the least subscript of a dimension, as <c>LBOUND</c> does.</summary>
    /// <param name="dimension">Which, counted from one as the language counts.</param>
    /// <returns>The subscript.</returns>
    public int GetLowerBound(int dimension) => (int)GetDimension(dimension - 1)->LowerBound;

    /// <summary>Gives the greatest subscript of a dimension, as <c>UBOUND</c> does.</summary>
    /// <param name="dimension">Which, counted from one as the language counts.</param>
    /// <returns>The subscript.</returns>
    public int GetUpperBound(int dimension) => (int)GetDimension(dimension - 1)->UpperBound;
}
