// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

namespace Fortrania.Runtime;

/// <summary>
/// What <see cref="FortranContext.EnterGuards"/> did for a call, which
/// <see cref="FortranContext.LeaveGuards"/> undoes: the guards it put up,
/// and where the context stood among its calls out of translated code.
/// </summary>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
readonly struct OpenedGuards
{
    internal OpenedGuards(CallGuards opened, int callsOut)
    {
        Opened = opened;
        CallsOut = callsOut;
    }

    /// <summary>Gets the guards that were put up for the call.</summary>
    public CallGuards Opened { get; }

    // How many calls out of translated code had left under the guards
    // further out and not come back, as these were put up: what the
    // context counts again once these are down.
    internal int CallsOut { get; }
}
