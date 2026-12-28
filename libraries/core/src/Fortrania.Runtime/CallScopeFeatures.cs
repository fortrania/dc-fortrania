// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;

namespace Fortrania.Runtime;

/// <summary>
/// The features of a call scope a translated procedure needs: what is set
/// up once for a call that comes from outside translated code, and let go
/// of however that call ends. A procedure says which it needs,
/// <see cref="FortranContext.EnterCallScope"/> opens those not open, and
/// the <see cref="CallScope"/> it gives back says which it opened.
/// </summary>
/// <remarks>
/// A feature is for what is set up once for a call from outside. What a
/// procedure gives back at every call of its own, an allocatable array,
/// is the procedure's, and is no feature of a call scope.
/// </remarks>
[Flags]
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
enum CallScopeFeatures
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
    /// Data transfer on a unit, for a procedure that holds a <c>READ</c>
    /// or a <c>WRITE</c> on one: the input and output's context is told of
    /// the call scope, so that a unit's note of the statement running on
    /// it is over with the call the statement began in, ended or not.
    /// </summary>
    UnitDataTransfer = 2,
}
