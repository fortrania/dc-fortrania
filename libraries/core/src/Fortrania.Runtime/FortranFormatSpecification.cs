// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.Collections.Generic;

namespace Fortrania.Runtime;

/// <summary>
/// A format specification read once: the character value that says how a
/// list of items is laid out in records, taken apart into its items. A
/// formatted statement is given one in place of the text, and then has
/// nothing to read and nothing to look for.
/// </summary>
/// <remarks>
/// Nothing changes one once it is made, and it holds nothing of a
/// statement, a unit or a context: it depends on its text alone. Any
/// number of statements, contexts and threads may use the same one at
/// the same time. Translated code keeps one for each format written in
/// its source.
/// </remarks>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
sealed class FortranFormatSpecification
{
    private FortranFormatSpecification(byte[] text, List<FormatItem>? items)
    {
        Text = text;
        Items = items;
        Reversion = items is null ? 0 : Math.Max(items.FindLastIndex(item => item.Kind == FormatKind.Group), 0);
    }

    // The format as it was written, which a context finds one it keeps by
    // and a message says.
    internal byte[] Text { get; }

    // Its parts, or nothing where it is not a format this runtime follows.
    internal List<FormatItem>? Items { get; }

    // The part it starts again at when it is used up with items left.
    internal int Reversion { get; }

    /// <summary>Reads a format specification.</summary>
    /// <param name="format">The format, parentheses included. What follows the closing one is not looked at.</param>
    /// <returns>
    /// The specification. One that is not a format this runtime can
    /// follow is given too, and fails the statement that uses it as its
    /// text would have: by the statement's status, or by a throw where it
    /// asks for none.
    /// </returns>
    public static FortranFormatSpecification Parse(ReadOnlySpan<byte> format) => new(format.ToArray(), FormatParser.Parse(format));
}
