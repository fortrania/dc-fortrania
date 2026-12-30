// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Fortrania.Runtime;

/// <content>
/// The format a formatted statement of a translation gives: read from its
/// text the first time the statement is reached, and kept in a field of
/// the translation's from then on.
/// </content>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
static unsafe partial class Fortran
{
    /// <summary>Gives the specification of a format written in the source, reading it where the field kept for it holds none yet.</summary>
    /// <param name="format">The format as it is written, parentheses included: the same text at every call that names the field.</param>
    /// <param name="kept">The field of the translation that keeps the format read, which is filled where it holds nothing.</param>
    /// <returns>The specification the field holds.</returns>
    /// <remarks>
    /// It takes no lock. Two threads that find the field empty at the same
    /// moment each read the format and each store what they read: the two
    /// are alike, one stays, and each goes on with its own.
    /// </remarks>
    [EditorBrowsable(EditorBrowsableState.Never)]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static FortranFormatSpecification SpecOf(ReadOnlySpan<byte> format, ref FortranFormatSpecification? kept) =>
        kept ?? ParseAndKeep(format, ref kept);

    // Apart and never inlined, so that what every statement carries is
    // the test of the field and a call it seldom makes.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static FortranFormatSpecification ParseAndKeep(ReadOnlySpan<byte> format, ref FortranFormatSpecification? kept)
    {
        var parsed = FortranFormatSpecification.Parse(format);
        kept = parsed;
        return parsed;
    }
}
