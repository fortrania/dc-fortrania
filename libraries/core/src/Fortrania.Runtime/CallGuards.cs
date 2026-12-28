// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;

namespace Fortrania.Runtime;

/// <summary>
/// What a translated procedure needs put up around a call that comes from
/// outside translated code, and taken down however that call ends. A
/// procedure says which it needs, the context puts up those that are not
/// up, and gives back which it put up so that the same are taken down.
/// </summary>
/// <remarks>
/// A guard is for what is set right once for a call from outside. What a
/// procedure gives back at every call of its own, an allocatable array,
/// is the procedure's, and is no guard.
/// </remarks>
[Flags]
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
enum CallGuards
{
    /// <summary>Nothing.</summary>
    None = 0,

    /// <summary>
    /// A copy of the arena of local buffers, for a procedure whose buffers
    /// have a place in it: <see cref="StaticLayoutArena.Push"/> and
    /// <see cref="StaticLayoutArena.Pop"/>.
    /// </summary>
    Arena = 1,

    /// <summary>
    /// A statement scope, for a procedure that holds a <c>READ</c> or a
    /// <c>WRITE</c> on a unit: <see cref="FortranIOContext.BeginStatementScope"/>
    /// and <see cref="FortranIOContext.EndStatementScope"/>.
    /// </summary>
    StatementScope = 2,
}
