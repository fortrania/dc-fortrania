// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;

namespace Fortrania.Runtime;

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
    /// <typeparam name="TElementUnit">What the array's address points at, an element unit; the record says how many make one element.</typeparam>
    /// <param name="array">The array, which is not allocated.</param>
    /// <param name="bounds">The least and the greatest subscript of each dimension, in order; a dimension whose greatest is below its least has no elements.</param>
    /// <returns>Zero, or the status: the array is allocated already, or the memory is not to be had.</returns>
    public int TryAllocateArray<TElementUnit>(FortranArrayDescriptor<TElementUnit>* array, params ReadOnlySpan<int> bounds)
        where TElementUnit : unmanaged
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

            var bytes = checked(count * array->ElementSize);
            array->Address = (TElementUnit*)Heap.AllocateBlock(FortranHeapUsage.Allocated, bytes, bytes >= LargeArrayBytes ? 64 : 16, zeroed: false);
        }
        catch (Exception exception) when (exception is OutOfMemoryException or OverflowException)
        {
            return FortranAllocationException.NoMemory;
        }

        // A dimension of no elements begins at one whatever was written,
        // as the language has it.
        var stride = array->ElementSize;
        for (var index = 0; index < array->Rank; index++)
        {
            var extent = Math.Max(0, (nint)bounds[(2 * index) + 1] - bounds[2 * index] + 1);
            *array->GetDimension(index) = new FortranArrayDimension { LowerBound = extent == 0 ? 1 : bounds[2 * index], Extent = extent, Stride = stride };
            stride *= extent;
        }

        return 0;
    }

    /// <summary><c>ALLOCATE ( A ( ... ) )</c>: takes memory for an array, and ends the program where that fails.</summary>
    /// <typeparam name="TElementUnit">What the array's address points at, an element unit; the record says how many make one element.</typeparam>
    /// <param name="array">The array, which is not allocated.</param>
    /// <param name="bounds">The least and the greatest subscript of each dimension, in order.</param>
    /// <exception cref="FortranAllocationException">The array is allocated already, or the memory is not to be had.</exception>
    public void AllocateArray<TElementUnit>(FortranArrayDescriptor<TElementUnit>* array, params ReadOnlySpan<int> bounds)
        where TElementUnit : unmanaged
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
    /// <typeparam name="TElementUnit">What the array's address points at, an element unit; the record says how many make one element.</typeparam>
    /// <param name="array">The array, which is allocated.</param>
    /// <returns>Zero, or the status where the array is not allocated.</returns>
    public int TryDeallocateArray<TElementUnit>(FortranArrayDescriptor<TElementUnit>* array)
        where TElementUnit : unmanaged
    {
        if (!array->IsAllocated)
        {
            return FortranAllocationException.NotAllocated;
        }

        ReleaseArray(array);
        return 0;
    }

    /// <summary><c>DEALLOCATE ( A )</c>: gives the memory of an array back, and ends the program where it has none.</summary>
    /// <typeparam name="TElementUnit">What the array's address points at, an element unit; the record says how many make one element.</typeparam>
    /// <param name="array">The array, which is allocated.</param>
    /// <exception cref="FortranAllocationException">The array is not allocated.</exception>
    public void DeallocateArray<TElementUnit>(FortranArrayDescriptor<TElementUnit>* array)
        where TElementUnit : unmanaged
    {
        if (TryDeallocateArray(array) != 0)
        {
            throw new FortranAllocationException(FortranAllocationException.NotAllocated, "An array that is not allocated was to be deallocated.");
        }
    }

    /// <summary>
    /// <c>ERRMSG=</c>: writes what went wrong, as the reference compiler
    /// words it, into the text given, with blanks after it or cut short to
    /// its length. Nothing is written where the status is no failure.
    /// </summary>
    /// <param name="status">The status of the <c>ALLOCATE</c> or the <c>DEALLOCATE</c>.</param>
    /// <param name="text">The first byte of the text.</param>
    /// <param name="length">The length of the text.</param>
    public static void WriteAllocationMessage(int status, byte* text, int length)
    {
        var message = status switch
        {
            FortranAllocationException.AlreadyAllocated => "Attempt to allocate an allocated object"u8,
            FortranAllocationException.NoMemory => "Insufficient virtual memory"u8,
            FortranAllocationException.NotAllocated => "Attempt to deallocate an unallocated object"u8,
            _ => default,
        };
        if (message.IsEmpty)
        {
            return;
        }

        var target = new Span<byte>(text, length);
        var written = Math.Min(message.Length, length);
        message[..written].CopyTo(target);
        target[written..].Fill((byte)' ');
    }

    /// <summary>
    /// Gives the memory of an array back where it has any, as the language
    /// does for an allocatable array of a routine that is left.
    /// </summary>
    /// <typeparam name="TElementUnit">What the array's address points at, an element unit; the record says how many make one element.</typeparam>
    /// <param name="array">The array, allocated or not.</param>
    public void ReleaseArray<TElementUnit>(FortranArrayDescriptor<TElementUnit>* array)
        where TElementUnit : unmanaged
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
