// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

namespace Fortrania.Runtime;

/// <summary>What is the same for a <see cref="FortranArrayDescriptor{TElementUnit}"/> of every type of element.</summary>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
static unsafe class FortranArrayDescriptor
{
    /// <summary>The version of the layout, which a descriptor carries.</summary>
    public const int Version = 1;

    /// <summary>The most dimensions an array has in Fortran 90, and the most there is a type with room for.</summary>
    public const int MaximumRank = 7;

    /// <summary>
    /// Makes the memory a routine declared for an allocatable array into
    /// the descriptor of one that is not allocated, whose element is one
    /// element unit: a number.
    /// </summary>
    /// <typeparam name="TElementUnit">What the array's address points at, which is here the whole of an element.</typeparam>
    /// <param name="storage">The memory: a <see cref="FortranArray1D{TElementUnit}"/> or one of the types after it, of the rank given.</param>
    /// <param name="rank">How many dimensions the array has.</param>
    /// <returns>The descriptor, which is where the memory is.</returns>
    public static FortranArrayDescriptor<TElementUnit>* InitializeAllocatable<TElementUnit>(void* storage, int rank)
        where TElementUnit : unmanaged =>
        InitializeAllocatable<TElementUnit>(storage, rank, 1);

    /// <summary>
    /// Makes the memory a routine declared for an allocatable array into
    /// the descriptor of one that is not allocated, whose element is so
    /// many element units: text, of as many bytes as its length.
    /// </summary>
    /// <typeparam name="TElementUnit">What the array's address points at, <see cref="byte"/> for text.</typeparam>
    /// <param name="storage">The memory: a <see cref="FortranArray1D{TElementUnit}"/> or one of the types after it, of the rank given.</param>
    /// <param name="rank">How many dimensions the array has.</param>
    /// <param name="elementUnitCount">How many element units make one element: the length of text, one for a number.</param>
    /// <returns>The descriptor, which is where the memory is.</returns>
    public static FortranArrayDescriptor<TElementUnit>* InitializeAllocatable<TElementUnit>(void* storage, int rank, int elementUnitCount)
        where TElementUnit : unmanaged
    {
        var array = (FortranArrayDescriptor<TElementUnit>*)storage;
        *array = new FortranArrayDescriptor<TElementUnit>
        {
            ElementSize = (nint)elementUnitCount * sizeof(TElementUnit),
            Version = Version,
            Rank = (byte)rank,
            Category = FortranArrayCategory.Allocatable,
        };
        for (var index = 0; index < rank; index++)
        {
            *array->GetDimension(index) = default;
        }

        return array;
    }

    /// <summary>
    /// Gives the descriptor of an allocatable array that is kept between
    /// calls, in memory that is nothing but zeros until the first: made
    /// then into that of one that is not allocated, and left as it is,
    /// allocated or not, at every call after.
    /// </summary>
    /// <typeparam name="TElementUnit">What the array's address points at, which is here the whole of an element.</typeparam>
    /// <param name="storage">The memory, among what the routine keeps, as large as a <see cref="FortranArray1D{TElementUnit}"/> or one of the types after it, of the rank given.</param>
    /// <param name="rank">How many dimensions the array has.</param>
    /// <returns>The descriptor, which is where the memory is.</returns>
    public static FortranArrayDescriptor<TElementUnit>* GetKeptAllocatable<TElementUnit>(void* storage, int rank)
        where TElementUnit : unmanaged =>
        GetKeptAllocatable<TElementUnit>(storage, rank, 1);

    /// <summary>
    /// The same for an array whose element is so many element units:
    /// text, of as many bytes as its length.
    /// </summary>
    /// <typeparam name="TElementUnit">What the array's address points at, <see cref="byte"/> for text.</typeparam>
    /// <param name="storage">The memory, among what the routine keeps, as large as a <see cref="FortranArray1D{TElementUnit}"/> or one of the types after it, of the rank given.</param>
    /// <param name="rank">How many dimensions the array has.</param>
    /// <param name="elementUnitCount">How many element units make one element: the length of text, one for a number.</param>
    /// <returns>The descriptor, which is where the memory is.</returns>
    public static FortranArrayDescriptor<TElementUnit>* GetKeptAllocatable<TElementUnit>(void* storage, int rank, int elementUnitCount)
        where TElementUnit : unmanaged
    {
        var array = (FortranArrayDescriptor<TElementUnit>*)storage;
        return array->Version == 0 ? InitializeAllocatable<TElementUnit>(storage, rank, elementUnitCount) : array;
    }
}
