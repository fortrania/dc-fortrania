// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;

namespace Dracocephalum.Fortrania.Runtime;

/// <content>
/// The memory of allocatable arrays: what <c>ALLOCATE</c> takes of the
/// context's heap and <c>DEALLOCATE</c> gives back. A failure is a status
/// for the program where the statement has <c>STAT=</c>, with the numbers
/// the reference compiler gives, and otherwise ends it.
/// </content>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
sealed unsafe partial class FortranContext
{
    // From this size on a block is laid at the alignment the widest
    // registers want; a smaller one at that of any number.
    private const int LargeArrayBytes = 4096;

    /// <summary><c>ALLOCATE ( A ( ... ), STAT = status )</c>: takes memory for an array, of which nothing is said of what it holds.</summary>
    /// <typeparam name="T">The type of an element.</typeparam>
    /// <param name="array">The array, which is not allocated.</param>
    /// <param name="bounds">The least and the greatest subscript of each dimension, in order; a dimension whose greatest is below its least has no elements.</param>
    /// <returns>Zero, or the status: the array is allocated already, or the memory is not to be had.</returns>
    public int TryAllocateArray<T>(FortranArrayDescriptor<T>* array, params ReadOnlySpan<int> bounds)
        where T : unmanaged
    {
        if (bounds.Length != 2 * array->Rank)
        {
            throw new ArgumentException("Two bounds are given for each dimension of the array.", nameof(bounds));
        }

        if (array->IsAllocated)
        {
            return FortranAllocationException.AlreadyAllocated;
        }

        try
        {
            long count = 1;
            for (var index = 0; index < array->Rank; index++)
            {
                count = checked(count * Math.Max(0L, (long)bounds[(2 * index) + 1] - bounds[2 * index] + 1));
            }

            var bytes = checked(count * sizeof(T));
            array->Address = (T*)Heap.AllocateBlock(FortranHeapUsage.Allocated, bytes, bytes >= LargeArrayBytes ? 64 : 16, zeroed: false);
        }
        catch (Exception exception) when (exception is OutOfMemoryException or OverflowException)
        {
            return FortranAllocationException.NoMemory;
        }

        // A dimension of no elements begins at one whatever was written,
        // as the language has it.
        nint stride = sizeof(T);
        for (var index = 0; index < array->Rank; index++)
        {
            var extent = Math.Max(0, (nint)bounds[(2 * index) + 1] - bounds[2 * index] + 1);
            *array->GetDimension(index) = new FortranArrayDimension { LowerBound = extent == 0 ? 1 : bounds[2 * index], Extent = extent, Stride = stride };
            stride *= extent;
        }

        return 0;
    }

    /// <summary><c>ALLOCATE ( A ( ... ) )</c>: takes memory for an array, and ends the program where that fails.</summary>
    /// <typeparam name="T">The type of an element.</typeparam>
    /// <param name="array">The array, which is not allocated.</param>
    /// <param name="bounds">The least and the greatest subscript of each dimension, in order.</param>
    /// <exception cref="FortranAllocationException">The array is allocated already, or the memory is not to be had.</exception>
    public void AllocateArray<T>(FortranArrayDescriptor<T>* array, params ReadOnlySpan<int> bounds)
        where T : unmanaged
    {
        switch (TryAllocateArray(array, bounds))
        {
            case 0:
                return;
            case FortranAllocationException.AlreadyAllocated:
                throw new FortranAllocationException(FortranAllocationException.AlreadyAllocated, "An array that is allocated already was to be allocated.");
            default:
                throw new FortranAllocationException(FortranAllocationException.NoMemory, "There is no memory to be had for an array that was to be allocated.");
        }
    }

    /// <summary><c>DEALLOCATE ( A, STAT = status )</c>: gives the memory of an array back.</summary>
    /// <typeparam name="T">The type of an element.</typeparam>
    /// <param name="array">The array, which is allocated.</param>
    /// <returns>Zero, or the status where the array is not allocated.</returns>
    public int TryDeallocateArray<T>(FortranArrayDescriptor<T>* array)
        where T : unmanaged
    {
        if (!array->IsAllocated)
        {
            return FortranAllocationException.NotAllocated;
        }

        ReleaseArray(array);
        return 0;
    }

    /// <summary><c>DEALLOCATE ( A )</c>: gives the memory of an array back, and ends the program where it has none.</summary>
    /// <typeparam name="T">The type of an element.</typeparam>
    /// <param name="array">The array, which is allocated.</param>
    /// <exception cref="FortranAllocationException">The array is not allocated.</exception>
    public void DeallocateArray<T>(FortranArrayDescriptor<T>* array)
        where T : unmanaged
    {
        if (TryDeallocateArray(array) != 0)
        {
            throw new FortranAllocationException(FortranAllocationException.NotAllocated, "An array that is not allocated was to be deallocated.");
        }
    }

    /// <summary>
    /// Gives the memory of an array back where it has any, as the language
    /// does for an allocatable array of a routine that is left.
    /// </summary>
    /// <typeparam name="T">The type of an element.</typeparam>
    /// <param name="array">The array, allocated or not.</param>
    public void ReleaseArray<T>(FortranArrayDescriptor<T>* array)
        where T : unmanaged
    {
        if (!array->IsAllocated)
        {
            return;
        }

        Heap.FreeBlock((byte*)array->Address);
        array->Address = null;
        for (var index = 0; index < array->Rank; index++)
        {
            *array->GetDimension(index) = default;
        }
    }
}
