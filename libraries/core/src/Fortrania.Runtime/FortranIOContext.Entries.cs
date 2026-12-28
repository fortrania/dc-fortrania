// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;

namespace Fortrania.Runtime;

/// <content>
/// The entries into translated code that are open, and the note a unit
/// keeps of the statement that has it. A statement on a unit that has one
/// not ended is refused, as the language forbids it; and a note must not
/// outlive its statement, which an exception may end without its
/// <c>End</c>. Translated code catches nothing, so an exception that ends
/// a statement ends the entry the statement began under too: a note says
/// which entry that was, and one of an entry that is open no longer is no
/// note. Nothing has to be set right when a statement is left unfinished.
/// </content>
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

    // The entries that are open, each by a number no other has had, at
    // its depth; nothing is at depth nothing.
    private long[] _openEntries = new long[4];
    private int _entryDepth;
    private long _entryCount;

    /// <summary>
    /// Gets a value indicating whether an entry into translated code is
    /// open: whether <see cref="BeginEntry"/> was called and its
    /// <see cref="EndEntry"/> not yet.
    /// </summary>
    public bool IsInEntry => _entryDepth != 0;

    /// <summary>
    /// Opens an entry into translated code, for a routine that holds a
    /// <c>READ</c> or a <c>WRITE</c> and is called while none is open.
    /// </summary>
    /// <remarks>
    /// Whoever calls it calls <see cref="EndEntry"/> however the routine
    /// ends, in a <c>finally</c>: an exception that passes through is what
    /// tells that the statements begun under the entry are over.
    /// </remarks>
    public void BeginEntry()
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        if (++_entryDepth == _openEntries.Length)
        {
            Array.Resize(ref _openEntries, _entryDepth * 2);
        }

        _openEntries[_entryDepth] = ++_entryCount;
    }

    /// <summary>Closes the entry <see cref="BeginEntry"/> opened last.</summary>
    /// <exception cref="InvalidOperationException">No entry is open.</exception>
    public void EndEntry()
    {
        if (_entryDepth == 0)
        {
            throw new InvalidOperationException("No entry into translated code is open to close.");
        }

        _entryDepth--;
    }

    // Gives a unit to a statement that begins, or says that another has
    // it. A statement begun while no entry is open is not noted: nothing
    // would tell when it was left unfinished, so such a unit refuses none.
    private bool TryHoldUnit(Unit unit)
    {
        if (unit.HolderEntry != 0 && unit.HolderDepth <= _entryDepth && _openEntries[unit.HolderDepth] == unit.HolderEntry)
        {
            return false;
        }

        unit.HolderDepth = _entryDepth;
        unit.HolderEntry = _entryDepth == 0 ? 0 : _openEntries[_entryDepth];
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
            unit.HolderEntry = 0;
        }
    }
}
