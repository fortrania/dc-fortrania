// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;

namespace Fortrania.Runtime;

/// <content>
/// The statement scopes that are open, and the note a unit keeps of the
/// statement that has it. A statement scope is the run of translated code
/// from where a routine that holds a <c>READ</c> or a <c>WRITE</c> is
/// called, with none open, to where that call ends: every statement
/// begun in between is begun under it.
/// </content>
/// <remarks>
/// A statement on a unit that has one not ended is refused, as the
/// language forbids it; and a note must not outlive its statement, which
/// an exception may end without its <c>End</c>. Translated code catches
/// nothing, so an exception that ends a statement ends the scope the
/// statement began under too. A note says which scope that was, and one
/// of a scope that is open no longer is no note: nothing has to be set
/// right when a statement is left unfinished.
/// </remarks>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
sealed unsafe partial class FortranIOContext
{
    // The reference compiler library's number for a statement on a unit
    // that has one.
    private const int UnitHasStatement = 5021;

    // The statement scopes that are open, each by a number no other has
    // had, at its depth; nothing is at depth nothing.
    private long[] _openScopes = new long[4];
    private int _scopeDepth;
    private long _scopeCount;

    /// <summary>
    /// Gets a value indicating whether a statement scope is open:
    /// whether <see cref="BeginStatementScope"/> was called and its
    /// <see cref="EndStatementScope"/> not yet.
    /// </summary>
    public bool IsInStatementScope => _scopeDepth != 0;

    /// <summary>
    /// Opens a statement scope, for a routine that holds a <c>READ</c>
    /// or a <c>WRITE</c> and is called while none is open.
    /// </summary>
    /// <remarks>
    /// Whoever calls it calls <see cref="EndStatementScope"/> however
    /// the routine ends, in a <c>finally</c>: an exception that passes
    /// through is what tells that the statements begun under the scope
    /// are over.
    /// </remarks>
    public void BeginStatementScope()
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        if (++_scopeDepth == _openScopes.Length)
        {
            Array.Resize(ref _openScopes, _scopeDepth * 2);
        }

        _openScopes[_scopeDepth] = ++_scopeCount;
    }

    /// <summary>Closes the statement scope <see cref="BeginStatementScope"/> opened last.</summary>
    /// <exception cref="InvalidOperationException">No statement scope is open.</exception>
    public void EndStatementScope()
    {
        if (_scopeDepth == 0)
        {
            throw new InvalidOperationException("No statement scope is open to close.");
        }

        _scopeDepth--;
    }

    // Gives a unit to a statement that begins, or says that another has
    // it. A statement begun while no scope is open is not noted: nothing
    // would tell when it was left unfinished, so such a unit refuses none.
    private bool TryHoldUnit(Unit unit)
    {
        if (unit.HolderScope != 0 && unit.HolderDepth <= _scopeDepth && _openScopes[unit.HolderDepth] == unit.HolderScope)
        {
            return false;
        }

        unit.HolderDepth = _scopeDepth;
        unit.HolderScope = _scopeDepth == 0 ? 0 : _openScopes[_scopeDepth];
        return true;
    }

    // Takes a unit, where a statement that begins has come as far as one,
    // and makes its failure of a unit another statement has.
    private Unit? HoldUnit(Unit? unit, int number, ref int status)
    {
        if (unit is null || status != 0 || TryHoldUnit(unit))
        {
            return unit;
        }

        status = Fail(UnitHasStatement, $"Unit {number} has a statement that is not ended, and cannot be given another.");
        return null;
    }

    // Lets go of a unit that a statement took as it began and then could
    // not go on with: the end of the file, a format that cannot be
    // followed. Such a statement keeps no unit to let go of as it ends.
    private static void ReleaseUnitWhereFailed(Unit? unit, int status)
    {
        if (status != 0)
        {
            ReleaseUnit(unit);
        }
    }

    // Lets go of the unit a statement had, as the statement ends.
    private static void ReleaseUnit(Unit? unit)
    {
        if (unit is not null)
        {
            unit.HolderScope = 0;
        }
    }
}
