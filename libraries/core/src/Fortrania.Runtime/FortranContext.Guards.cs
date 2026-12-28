// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System.Runtime.CompilerServices;

namespace Fortrania.Runtime;

/// <content>
/// The guards of a call from outside translated code: one way to ask
/// whether a procedure's are up, to put up those that are not, and to
/// take them down, so that what is written for a procedure is one shape
/// whichever it needs.
/// </content>
/// <remarks>
/// <para>
/// Nothing is kept here of which guard is up. A copy of the arena is open
/// for a procedure where its project's region says so, and a statement
/// scope where the input and output's context says so: each guard's own
/// keeper is asked, and the two cannot disagree with what is said here.
/// </para>
/// <para>
/// What is kept is whether control has left translated code since the
/// guards now up were put up. A procedure reached again from outside
/// while a call runs, through a host's method that was passed as a
/// procedure, finds a copy open and a scope open that are another
/// call's: its buffers may have the place of buffers in use, which no
/// layout of a project can foresee, and a statement it leaves unfinished
/// would hold its unit for as long as the other call runs. So a call
/// through a procedure argument is counted on its way out and on its way
/// back, and a procedure entered while the count is not what it was as
/// the guards went up is given guards of its own.
/// </para>
/// </remarks>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
sealed unsafe partial class FortranContext
{
    // The calls through a procedure argument that have left since the
    // guards now up were put up and have not come back. Only whether it
    // is nought is read where a procedure is entered: one number, so that
    // a call by name with its guards up reads one thing more than the
    // region.
    private int _callsOut;

    /// <summary>
    /// Notes that control leaves translated code, through a procedure
    /// that was passed as an argument: what is called may be a host's
    /// method, and may call back into a library.
    /// </summary>
    /// <param name="target">What the procedure belongs to, which is passed with it.</param>
    /// <returns><paramref name="target"/>, so that the note is taken as the call's first argument is given.</returns>
    /// <remarks>
    /// <see cref="EndCallOut()"/> follows where the call returns. Where
    /// it ends by a throw nothing follows, and the guards the throw
    /// passes set the count back as they are taken down.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public object BeginCallOut(object target)
    {
        _callsOut++;
        return target;
    }

    /// <summary>Notes that a call <see cref="BeginCallOut"/> noted has returned.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void EndCallOut() => _callsOut--;

    /// <summary>Notes that a call <see cref="BeginCallOut"/> noted has returned, a function's.</summary>
    /// <typeparam name="T">The type of the function's value.</typeparam>
    /// <param name="result">The function's value.</param>
    /// <returns><paramref name="result"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public T EndCallOut<T>(T result)
        where T : unmanaged
    {
        _callsOut--;
        return result;
    }

    /// <summary>Notes that a call <see cref="BeginCallOut"/> noted has returned, a character function's.</summary>
    /// <param name="result">The address of the function's value.</param>
    /// <returns><paramref name="result"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public byte* EndCallOut(byte* result)
    {
        _callsOut--;
        return result;
    }

    /// <summary>Says whether a procedure is called with a guard it needs not up.</summary>
    /// <param name="needed">The guards the procedure needs.</param>
    /// <param name="region">The region of the procedure's project, which says whether a copy of the arena is open for it.</param>
    /// <returns><see langword="true"/> where the call is to go through <see cref="EnterGuards"/>.</returns>
    /// <remarks>
    /// Every project has a region, one whose procedures have no buffers
    /// too, so there is one way to ask and the arena is never left out
    /// of it unsaid: a procedure that has no buffers there does not ask
    /// for <see cref="CallGuards.Arena"/>.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool NeedsGuards(CallGuards needed, StaticLayoutRegion region) =>
        NeedsArena(needed, region) || NeedsStatementScope(needed);

    /// <summary>Puts up the guards a procedure needs and that are not up.</summary>
    /// <param name="needed">The guards the procedure needs.</param>
    /// <param name="region">The region of the procedure's project.</param>
    /// <returns>What was done, to be given to <see cref="LeaveGuards"/> in a <c>finally</c>.</returns>
    /// <remarks>Where one cannot be put up, none is left up: the call that asked has no <c>finally</c> yet.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public OpenedGuards EnterGuards(CallGuards needed, StaticLayoutRegion region)
    {
        // What a procedure needs is a constant where it asks, so only one
        // of the two ways is compiled into it. The one with no statement
        // scope has nothing that can fail after the copy is opened, and is
        // small enough to be written where it is called.
        if ((needed & CallGuards.StatementScope) != 0)
        {
            return EnterGuardsWithStatementScope(needed, region);
        }

        var opened = CallGuards.None;
        var callsOut = _callsOut;
        if (NeedsArena(needed, region))
        {
            StaticLayoutArena.Push();
            opened = CallGuards.Arena;
        }

        _callsOut = 0;
        return new OpenedGuards(opened, callsOut);
    }

    /// <summary>Takes down the guards a call put up, the last put up first.</summary>
    /// <param name="opened">What <see cref="EnterGuards"/> gave.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void LeaveGuards(OpenedGuards opened)
    {
        if ((opened.Opened & CallGuards.StatementScope) == 0)
        {
            // Nothing here can fail before the copy is closed, so there
            // is nothing to protect it from.
            CloseArenaAndCount(opened);
            return;
        }

        LeaveGuardsWithStatementScope(opened);
    }

    private OpenedGuards EnterGuardsWithStatementScope(CallGuards needed, StaticLayoutRegion region)
    {
        var opened = CallGuards.None;
        var callsOut = _callsOut;
        if (NeedsArena(needed, region))
        {
            // First, since it is the one that may fail, for want of memory,
            // and it changes nothing where it does.
            StaticLayoutArena.Push();
            opened = CallGuards.Arena;
        }

        if (NeedsStatementScope(needed))
        {
            try
            {
                IO.BeginStatementScope();
            }
            catch
            {
                LeaveGuards(new OpenedGuards(opened, callsOut));
                throw;
            }

            opened |= CallGuards.StatementScope;
        }

        // The guards up are these now, for whatever the procedure calls
        // by its name until control leaves again.
        _callsOut = 0;
        return new OpenedGuards(opened, callsOut);
    }

    private void LeaveGuardsWithStatementScope(OpenedGuards opened)
    {
        try
        {
            IO.EndStatementScope();
        }
        finally
        {
            CloseArenaAndCount(opened);
        }
    }

    // Calls out that a throw ended never came back to be counted off: the
    // count is what it was as these guards went up, of the guards further
    // out, which are the guards up again.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void CloseArenaAndCount(OpenedGuards opened)
    {
        if ((opened.Opened & CallGuards.Arena) != 0)
        {
            StaticLayoutArena.Pop();
        }

        _callsOut = opened.CallsOut;
    }

    // A copy of the arena is open for a procedure where its project's
    // region says so, which a region that keeps the stack always does.
    // The copy open is another call's where control has left since the
    // guards went up, and a region that takes anything from a copy then
    // needs one of its own.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool NeedsArena(CallGuards needed, StaticLayoutRegion region) =>
        (needed & CallGuards.Arena) != 0 && (region.CurrentSource == BufferSource.None || (_callsOut != 0 && region.IsInArena));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool NeedsStatementScope(CallGuards needed) =>
        (needed & CallGuards.StatementScope) != 0 && (!IO.IsInStatementScope || _callsOut != 0);
}
