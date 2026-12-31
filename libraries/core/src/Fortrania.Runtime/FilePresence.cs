// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

namespace Fortrania.Runtime;

/// <summary>
/// Whether a file is there, as the operating system said when it was asked
/// which file a name is: an answer that comes with the other, and saves
/// asking for it by a call of its own.
/// </summary>
internal enum FilePresence : byte
{
    /// <summary>The system did not say: whoever needs to know asks the provider. What a value never given is.</summary>
    Unknown,

    /// <summary>The system found the name, a file's or a folder's, whether or not it is relied on to say which file it is.</summary>
    Present,

    /// <summary>The system said that nothing has the name.</summary>
    Absent,
}
