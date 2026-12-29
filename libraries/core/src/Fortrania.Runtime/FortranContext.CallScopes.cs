// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Fortrania.Runtime;

/// <content>
/// The call scope: what a call that comes into translated code from
/// outside it runs in. One way to ask whether a procedure needs one of
/// its own, to enter it and to leave it, so that what is written for a
/// procedure is one shape whichever features it needs.
/// </content>
/// <remarks>
/// <para>
/// Nothing is kept here of which feature is open. A copy of the arena is
/// open for a procedure where its project's region says so, and data
/// transfer is followed where the input and output's context says so:
/// each feature's own keeper is asked, and the two cannot disagree with
/// what is said here.
/// </para>
/// <para>
/// What is kept is whether the call scope is suspended: whether control
/// has left translated code since it was entered and has not come back.
/// A procedure reached from outside while a call runs, through a host's
/// method that was passed as a procedure, finds a copy of the arena open
/// and data transfer followed that are another call's: its buffers may
/// have the place of buffers in use, which no layout of a project can
/// foresee, and a statement it leaves unfinished would keep its unit for
/// as long as the other call runs. So a call through a procedure argument
/// suspends the call scope and resumes it, and a procedure entered while
/// it is suspended is given a call scope of its own.
/// </para>
/// <para>
/// Every public member here is written into translated code by the
/// translator, in pairs it keeps balanced, and is public for that alone:
/// none is meant to be called from a host's code.
/// </para>
/// </remarks>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
sealed unsafe partial class FortranContext
{
    // How often the call scope now entered is suspended: the calls
    // through a procedure argument that left under it and have not come
    // back. Only whether it is nought is read where a procedure is
    // entered: one number, so that a call by name in its call scope reads
    // one thing more than the region.
    private int _suspensions;

    /// <summary>
    /// Suspends the call scope, as control leaves translated code through
    /// a procedure that was passed as an argument: what is called may be
    /// a host's method, and may call back into a library.
    /// </summary>
    /// <param name="target">What the procedure belongs to, which is passed with it.</param>
    /// <returns><paramref name="target"/>, so that the scope is suspended as the call's first argument is given.</returns>
    /// <remarks>
    /// <see cref="ResumeCallScope()"/> follows where the call returns.
    /// Where it ends by a throw nothing follows, and the call scope the
    /// throw passes sets the count back as it is left.
    /// </remarks>
    [EditorBrowsable(EditorBrowsableState.Never)]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public object SuspendCallScope(object target)
    {
        _suspensions++;
        return target;
    }

    // Suspends the call scope, as the runtime itself calls what may be
    // a host's and may call back into a library: a file, a provider of
    // files, whoever listens to an event. ResumeCallScope follows, in a
    // finally where the runtime may catch what was thrown and go on.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void SuspendCallScope() => _suspensions++;

    /// <summary>Resumes the call scope, as a call that suspended it returns.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void ResumeCallScope() => _suspensions--;

    /// <summary>Resumes the call scope, as a function called while it was suspended returns.</summary>
    /// <typeparam name="T">The type of the function's value.</typeparam>
    /// <param name="result">The function's value.</param>
    /// <returns><paramref name="result"/>.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public T ResumeCallScope<T>(T result)
        where T : unmanaged
    {
        _suspensions--;
        return result;
    }

    /// <summary>Resumes the call scope, as a character function called while it was suspended returns.</summary>
    /// <param name="result">The address of the function's value.</param>
    /// <returns><paramref name="result"/>.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public byte* ResumeCallScope(byte* result)
    {
        _suspensions--;
        return result;
    }

    /// <summary>Says whether a procedure is called with a feature it needs not open, and so needs a call scope of its own.</summary>
    /// <param name="needed">The features the procedure needs.</param>
    /// <param name="region">The region of the procedure's project, which says whether a copy of the arena is open for it.</param>
    /// <returns><see langword="true"/> where the call is to go through <see cref="EnterCallScope"/>.</returns>
    /// <remarks>
    /// Every project has a region, one whose procedures have no buffers
    /// too, so there is one way to ask and the arena is never left out
    /// of it unsaid: a procedure that has no buffers there does not ask
    /// for <see cref="CallScopeFeatures.Arena"/>.
    /// </remarks>
    [EditorBrowsable(EditorBrowsableState.Never)]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool NeedsCallScope(CallScopeFeatures needed, StaticLayoutRegion region) =>
        NeedsArena(needed, region) || NeedsDataTransfer(needed);

    /// <summary>Enters a call scope for a procedure: opens the features it needs that are not open.</summary>
    /// <param name="needed">The features the procedure needs.</param>
    /// <param name="region">The region of the procedure's project.</param>
    /// <returns>The call scope, to be given to <see cref="LeaveCallScope"/> in a <c>finally</c>.</returns>
    /// <remarks>Where a feature cannot be opened, none is left open: the call that asked has no <c>finally</c> yet.</remarks>
    [EditorBrowsable(EditorBrowsableState.Never)]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CallScope EnterCallScope(CallScopeFeatures needed, StaticLayoutRegion region)
    {
        // What a procedure needs is a constant where it asks, so only one
        // of the two ways is compiled into it. The one with no data
        // transfer has nothing that can fail after the copy is opened,
        // and is small enough to be written where it is called.
        if ((needed & CallScopeFeatures.UnitDataTransfer) != 0)
        {
            return EnterCallScopeWithDataTransfer(needed, region);
        }

        var opened = CallScopeFeatures.None;
        var suspensions = _suspensions;
        if (NeedsArena(needed, region))
        {
            StaticLayoutArena.Push();
            opened = CallScopeFeatures.Arena;
        }

        _suspensions = 0;
        return new CallScope(opened, suspensions);
    }

    /// <summary>Leaves a call scope: closes the features opened for it, the last opened first.</summary>
    /// <param name="scope">What <see cref="EnterCallScope"/> gave.</param>
    [EditorBrowsable(EditorBrowsableState.Never)]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void LeaveCallScope(CallScope scope)
    {
        if ((scope.Features & CallScopeFeatures.UnitDataTransfer) == 0)
        {
            // Nothing here can fail before the copy is closed, so there
            // is nothing to protect it from.
            CloseArenaAndRestore(scope);
            return;
        }

        LeaveCallScopeWithDataTransfer(scope);
    }

    private CallScope EnterCallScopeWithDataTransfer(CallScopeFeatures needed, StaticLayoutRegion region)
    {
        var opened = CallScopeFeatures.None;
        var suspensions = _suspensions;
        if (NeedsArena(needed, region))
        {
            // First, since it is the one that may fail, for want of memory,
            // and it changes nothing where it does.
            StaticLayoutArena.Push();
            opened = CallScopeFeatures.Arena;
        }

        if (NeedsDataTransfer(needed))
        {
            try
            {
                IO.EnterCallScope();
            }
            catch
            {
                LeaveCallScope(new CallScope(opened, suspensions));
                throw;
            }

            opened |= CallScopeFeatures.UnitDataTransfer;
        }

        // The call scope is this one now, and not suspended, for whatever
        // the procedure calls by its name until control leaves again.
        _suspensions = 0;
        return new CallScope(opened, suspensions);
    }

    private void LeaveCallScopeWithDataTransfer(CallScope scope)
    {
        try
        {
            IO.LeaveCallScope();
        }
        finally
        {
            CloseArenaAndRestore(scope);
        }
    }

    // A call that suspended this scope and ended by a throw never came
    // back to resume it: the count is what it was as this scope was
    // entered, of the scope further out, which is the one entered again.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void CloseArenaAndRestore(CallScope scope)
    {
        if ((scope.Features & CallScopeFeatures.Arena) != 0)
        {
            StaticLayoutArena.Pop();
        }

        _suspensions = scope.Suspensions;
    }

    // A copy of the arena is open for a procedure where its project's
    // region says so, which a region that keeps the stack always does.
    // The copy open is another call's where the call scope is suspended,
    // and a region that takes anything from a copy then needs one of its
    // own.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool NeedsArena(CallScopeFeatures needed, StaticLayoutRegion region) =>
        (needed & CallScopeFeatures.Arena) != 0 && (region.CurrentSource == BufferSource.None || (_suspensions != 0 && region.IsInArena));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool NeedsDataTransfer(CallScopeFeatures needed) =>
        (needed & CallScopeFeatures.UnitDataTransfer) != 0 && (!IO.IsInCallScope || _suspensions != 0);
}
