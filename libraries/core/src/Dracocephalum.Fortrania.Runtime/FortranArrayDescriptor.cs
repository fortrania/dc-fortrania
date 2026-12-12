// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

namespace Dracocephalum.Fortrania.Runtime;

/// <summary>What is the same for a <see cref="FortranArrayDescriptor{T}"/> of every type of element.</summary>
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
    /// the descriptor of one that is not allocated.
    /// </summary>
    /// <typeparam name="T">The type of an element.</typeparam>
    /// <param name="storage">The memory: a <see cref="FortranArray1D{T}"/> or one of the types after it, of the rank given.</param>
    /// <param name="rank">How many dimensions the array has.</param>
    /// <returns>The descriptor, which is where the memory is.</returns>
    public static FortranArrayDescriptor<T>* InitializeAllocatable<T>(void* storage, int rank)
        where T : unmanaged
    {
        var array = (FortranArrayDescriptor<T>*)storage;
        *array = new FortranArrayDescriptor<T>
        {
            ElementLength = sizeof(T),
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
}
