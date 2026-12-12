// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

namespace Dracocephalum.Fortrania.Runtime;

/// <summary>What kind of array a <see cref="FortranArrayDescriptor{T}"/> describes, which says who the memory behind it belongs to.</summary>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
enum FortranArrayCategory : byte
{
    /// <summary>An array that is neither of the others: its memory is another's, and the descriptor only says where it lies.</summary>
    Other,

    /// <summary>An array declared <c>ALLOCATABLE</c>: its memory is its own from <c>ALLOCATE</c> to <c>DEALLOCATE</c>.</summary>
    Allocatable,

    /// <summary>An array declared <c>POINTER</c>.</summary>
    ByPointer,
}
