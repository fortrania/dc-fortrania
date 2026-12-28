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
    /// <summary>Says whether a procedure that has no buffers in the arena is called with a guard it needs not up.</summary>
    /// <param name="needed">The guards the procedure needs; <see cref="CallGuards.Arena"/> is not asked about here.</param>
    /// <returns><see langword="true"/> where the call is to go through <see cref="EnterGuards(CallGuards)"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool NeedsGuards(CallGuards needed) =>
        (needed & CallGuards.StatementScope) != 0 && !IO.IsInStatementScope;

    /// <summary>Says whether a procedure is called with a guard it needs not up.</summary>
    /// <param name="needed">The guards the procedure needs.</param>
    /// <param name="region">The region of the procedure's project, which says whether a copy of the arena is open for it.</param>
    /// <returns><see langword="true"/> where the call is to go through <see cref="EnterGuards(CallGuards, StaticLayoutRegion)"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool NeedsGuards(CallGuards needed, StaticLayoutRegion region) =>
        ((needed & CallGuards.Arena) != 0 && region.CurrentSource == BufferSource.None) || NeedsGuards(needed);

    /// <summary>Puts up the guards a procedure that has no buffers in the arena needs and that are not up.</summary>
    /// <param name="needed">The guards the procedure needs; <see cref="CallGuards.Arena"/> is not put up here.</param>
    /// <returns>The guards put up, to be given to <see cref="LeaveGuards"/> in a <c>finally</c>.</returns>
    public CallGuards EnterGuards(CallGuards needed)
    {
        if (!NeedsGuards(needed))
        {
            return CallGuards.None;
        }

        IO.BeginStatementScope();
        return CallGuards.StatementScope;
    }

    /// <summary>Puts up the guards a procedure needs and that are not up.</summary>
    /// <param name="needed">The guards the procedure needs.</param>
    /// <param name="region">The region of the procedure's project.</param>
    /// <returns>The guards put up, to be given to <see cref="LeaveGuards"/> in a <c>finally</c>.</returns>
    /// <remarks>Where one cannot be put up, none is left up: the call that asked has no <c>finally</c> yet.</remarks>
    public CallGuards EnterGuards(CallGuards needed, StaticLayoutRegion region)
    {
        var opened = CallGuards.None;
        if ((needed & CallGuards.Arena) != 0 && region.CurrentSource == BufferSource.None)
        {
            // First, since it is the one that may refuse, at the depth the
            // host allows, and it changes nothing where it does.
            StaticLayoutArena.Push();
            opened = CallGuards.Arena;
        }

        if (NeedsGuards(needed))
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
    /// <param name="opened">What <see cref="EnterGuards(CallGuards, StaticLayoutRegion)"/> gave.</param>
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
}
