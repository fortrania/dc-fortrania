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
/// Nothing is kept here of which guard is up. A copy of the arena is open
/// for a procedure where its project's region says so, and a statement
/// scope where the input and output's context says so: each guard's own
/// keeper is asked, and the two cannot disagree with what is said here.
/// </remarks>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
sealed unsafe partial class FortranContext
{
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
    /// <returns>The guards put up, to be given to <see cref="LeaveGuards"/> in a <c>finally</c>.</returns>
    /// <remarks>Where one cannot be put up, none is left up: the call that asked has no <c>finally</c> yet.</remarks>
    public CallGuards EnterGuards(CallGuards needed, StaticLayoutRegion region)
    {
        var opened = CallGuards.None;
        if (NeedsArena(needed, region))
        {
            // First, since it is the one that may refuse, at the depth the
            // host allows, and it changes nothing where it does.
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
                LeaveGuards(opened);
                throw;
            }

            opened |= CallGuards.StatementScope;
        }

        return opened;
    }

    /// <summary>Takes down the guards a call put up, the last put up first.</summary>
    /// <param name="opened">What <see cref="EnterGuards"/> gave.</param>
    public void LeaveGuards(CallGuards opened)
    {
        try
        {
            if ((opened & CallGuards.StatementScope) != 0)
            {
                IO.EndStatementScope();
            }
        }
        finally
        {
            if ((opened & CallGuards.Arena) != 0)
            {
                StaticLayoutArena.Pop();
            }
        }
    }

    // A copy of the arena is open for a procedure where its project's
    // region says so, which a region that keeps the stack always does.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool NeedsArena(CallGuards needed, StaticLayoutRegion region) =>
        (needed & CallGuards.Arena) != 0 && region.CurrentSource == BufferSource.None;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool NeedsStatementScope(CallGuards needed) =>
        (needed & CallGuards.StatementScope) != 0 && !IO.IsInStatementScope;
}
