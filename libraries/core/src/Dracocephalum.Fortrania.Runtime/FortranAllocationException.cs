// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;

namespace Dracocephalum.Fortrania.Runtime;

/// <summary>
/// An <c>ALLOCATE</c> or a <c>DEALLOCATE</c> that failed and had no
/// <c>STAT=</c> to say so to the program, which ends with it.
/// </summary>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
sealed class FortranAllocationException : FortranRuntimeException
{
    /// <summary>The status of an <c>ALLOCATE</c> of an array that is allocated already.</summary>
    public const int AlreadyAllocated = 5014;

    /// <summary>The status of an <c>ALLOCATE</c> that could not have the memory.</summary>
    public const int NoMemory = 5020;

    /// <summary>The status of a <c>DEALLOCATE</c> of an array that is not allocated.</summary>
    public const int NotAllocated = 1;

    /// <summary>Initializes a new instance of the <see cref="FortranAllocationException"/> class.</summary>
    public FortranAllocationException()
        : this(0, "An ALLOCATE or a DEALLOCATE statement failed.")
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FortranAllocationException"/> class.</summary>
    /// <param name="message">The message.</param>
    public FortranAllocationException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FortranAllocationException"/> class.</summary>
    /// <param name="message">The message.</param>
    /// <param name="innerException">The exception that led to this one.</param>
    public FortranAllocationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FortranAllocationException"/> class.</summary>
    /// <param name="status">The value <c>STAT=</c> would have been given.</param>
    /// <param name="message">The message.</param>
    public FortranAllocationException(int status, string message)
        : base(message) => Status = status;

    /// <summary>Gets the value <c>STAT=</c> would have been given.</summary>
    public int Status { get; }
}
