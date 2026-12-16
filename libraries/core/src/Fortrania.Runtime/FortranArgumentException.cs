// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;

namespace Fortrania.Runtime;

/// <summary>
/// A procedure of the language given, as the program ran, an argument it
/// cannot take, which the translation could not see: an array too small
/// for what is to be read from it or stored in it. The program ends with
/// it, as it ends with the reference compiler's runtime error.
/// </summary>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
sealed class FortranArgumentException : FortranRuntimeException
{
    /// <summary>Initializes a new instance of the <see cref="FortranArgumentException"/> class.</summary>
    public FortranArgumentException()
        : this("A procedure of the language was given an argument it cannot take.")
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FortranArgumentException"/> class.</summary>
    /// <param name="message">The message.</param>
    public FortranArgumentException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FortranArgumentException"/> class.</summary>
    /// <param name="message">The message.</param>
    /// <param name="innerException">The exception that led to this one.</param>
    public FortranArgumentException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
