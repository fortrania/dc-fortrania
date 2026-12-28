// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;

namespace Fortrania.Runtime;

/// <content>
/// The data transfer a unit has in progress, its active transfer: the
/// note a unit keeps of the <c>READ</c> or <c>WRITE</c> that is running
/// on it, and the call scopes the context is told of so that a note is
/// over with the call its statement began in.
/// </content>
/// <remarks>
/// A statement on a unit that has one not ended is refused, as the
/// language forbids it; and a note must not outlive its statement, which
/// an exception may end without its <c>End</c>. Translated code catches
/// nothing, so an exception that ends a statement ends the call scope the
/// statement began in too. A note says which call scope that was, and one
/// of a scope that is entered no longer is no note: nothing has to be set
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
    private const int UnitHasActiveTransfer = 5021;

    // The call scopes this context was told of and that are not left,
    // each by a number no other has had, at its depth; nothing is at
    // depth nothing.
    private long[] _callScopes = new long[4];
    private int _callScopeDepth;
    private long _callScopeCount;

    // Whether the context was told of a call scope that is not left yet.
    // It is told only of one that follows data transfer, so this says
    // nothing of a call scope that has a copy of the arena alone.
    internal bool IsInCallScope => _callScopeDepth != 0;

    // Tells the context of a call scope that is entered, for a procedure
    // that holds a READ or a WRITE on a unit. Whoever calls it calls
    // LeaveCallScope however the procedure ends, in a finally: an
    // exception that passes through is what tells that the statements
    // begun in the scope are over. FortranContext.EnterCallScope is the
    // one caller.
    internal void EnterCallScope()
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        if (++_callScopeDepth == _callScopes.Length)
        {
            Array.Resize(ref _callScopes, _callScopeDepth * 2);
        }

        _callScopes[_callScopeDepth] = ++_callScopeCount;
    }

    // Tells the context that the call scope entered last is left.
    internal void LeaveCallScope()
    {
        if (_callScopeDepth == 0)
        {
            throw new InvalidOperationException("No call scope is entered to leave.");
        }

        _callScopeDepth--;
    }

    // Notes on a unit that a data transfer begins on it, or says that one
    // is in progress there. A statement begun in no call scope is not
    // noted: nothing would tell when it was left unfinished, so such a
    // unit refuses none.
    private bool TryStartTransfer(Unit unit)
    {
        if (unit.ActiveTransferScope != 0 && unit.ActiveTransferDepth <= _callScopeDepth && _callScopes[unit.ActiveTransferDepth] == unit.ActiveTransferScope)
        {
            return false;
        }

        unit.ActiveTransferDepth = _callScopeDepth;
        unit.ActiveTransferScope = _callScopeDepth == 0 ? 0 : _callScopes[_callScopeDepth];
        return true;
    }

    // Begins a data transfer on a unit, where a statement that begins has
    // come as far as one, and makes its failure of a unit that has one in
    // progress.
    private Unit? StartTransfer(Unit? unit, int number, ref int status)
    {
        if (unit is null || status != 0 || TryStartTransfer(unit))
        {
            return unit;
        }

        status = Fail(UnitHasActiveTransfer, $"Unit {number} has a statement that is not ended, and cannot be given another.");
        return null;
    }

    // Ends the transfer of a statement that began one and then could not
    // go on: the end of the file, a format that cannot be followed. Such
    // a statement keeps no unit to end it on as it ends.
    private static void FinishTransferWhereFailed(Unit? unit, int status)
    {
        if (status != 0)
        {
            FinishTransfer(unit);
        }
    }

    // Ends the data transfer a unit has in progress, as its statement ends.
    private static void FinishTransfer(Unit? unit)
    {
        if (unit is not null)
        {
            unit.ActiveTransferScope = 0;
        }
    }
}
