// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

namespace Fortrania.Runtime;

/// <summary>
/// A call scope that <see cref="FortranContext.EnterCallScope"/> entered,
/// which <see cref="FortranContext.LeaveCallScope"/> leaves: the features
/// opened for it, and what the context goes back to.
/// </summary>
/// <remarks>
/// It is given to <see cref="FortranContext.LeaveCallScope"/> once. It is
/// a value and no <see cref="System.IDisposable"/>, since a copy of it
/// left twice would close what is another call's.
/// </remarks>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
readonly struct CallScope
{
    internal CallScope(CallScopeFeatures features, int suspensions)
    {
        Features = features;
        Suspensions = suspensions;
    }

    /// <summary>Gets the features that were opened for the call: those it needs and found not open.</summary>
    public CallScopeFeatures Features { get; }

    // How often the call scope further out was suspended, and not
    // resumed, as this one was entered: what the context counts again
    // once this one is left.
    internal int Suspensions { get; }
}
