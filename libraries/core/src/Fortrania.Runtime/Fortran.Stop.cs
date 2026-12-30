// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.ComponentModel;

namespace Fortrania.Runtime;

/// <content>
/// <c>STOP</c> and <c>CALL EXIT</c>: the exception a translation throws to
/// end its program, made once the program's files have what it wrote.
/// </content>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
static unsafe partial class Fortran
{
    /// <summary>
    /// Gives the exception <c>STOP</c> ends the program by, for the
    /// statement to throw, with what the context's units hold of their
    /// files written first: a program that ends itself leaves its files
    /// as it wrote them.
    /// </summary>
    /// <param name="context">The context of the program that stops.</param>
    /// <param name="library">The library the program unit is of.</param>
    /// <param name="programUnit">The program unit the statement is in.</param>
    /// <param name="exitCode">The number the program ends with.</param>
    /// <returns>The exception to throw.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static FortranStopException Stop(FortranContext context, FortranLibrary library, FortranProgramUnit programUnit, int exitCode)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.WriteFilesBeforeStopping();
        return new FortranStopException(library, programUnit, exitCode);
    }

    /// <summary>
    /// Gives the exception a <c>STOP</c> with characters after it ends the
    /// program by, for the statement to throw, with what the context's
    /// units hold of their files written first.
    /// </summary>
    /// <param name="context">The context of the program that stops.</param>
    /// <param name="library">The library the program unit is of.</param>
    /// <param name="programUnit">The program unit the statement is in.</param>
    /// <param name="exitCode">The number the program ends with.</param>
    /// <param name="text">The characters the statement has after the word.</param>
    /// <returns>The exception to throw.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static FortranStopException Stop(FortranContext context, FortranLibrary library, FortranProgramUnit programUnit, int exitCode, ReadOnlySpan<byte> text)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.WriteFilesBeforeStopping();
        return new FortranStopException(library, programUnit, exitCode, text);
    }

    /// <summary>
    /// Gives the exception <c>CALL EXIT</c> with no status ends the program
    /// by, for the statement to throw, with what the context's units hold
    /// of their files written first.
    /// </summary>
    /// <param name="context">The context of the program that ends.</param>
    /// <param name="library">The library the program unit is of.</param>
    /// <param name="programUnit">The program unit the call is in.</param>
    /// <returns>The exception to throw.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static FortranStopException Exit(FortranContext context, FortranLibrary library, FortranProgramUnit programUnit)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.WriteFilesBeforeStopping();
        return new FortranStopException(library, programUnit, 0) { Reason = FortranStopReason.Exit };
    }

    /// <summary>
    /// Gives the exception <c>CALL EXIT ( STATUS )</c> ends the program by,
    /// for the statement to throw, with what the context's units hold of
    /// their files written first.
    /// </summary>
    /// <param name="context">The context of the program that ends.</param>
    /// <param name="library">The library the program unit is of.</param>
    /// <param name="programUnit">The program unit the call is in.</param>
    /// <param name="status">The status the program ends with.</param>
    /// <returns>The exception to throw.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static FortranStopException Exit(FortranContext context, FortranLibrary library, FortranProgramUnit programUnit, int* status)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.WriteFilesBeforeStopping();
        return new FortranStopException(library, programUnit, *status) { Reason = FortranStopReason.Exit };
    }
}
