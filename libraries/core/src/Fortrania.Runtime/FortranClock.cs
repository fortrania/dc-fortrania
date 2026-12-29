// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;

namespace Fortrania.Runtime;

/// <summary>
/// Where a program's times come from: the date and the time of day of
/// <c>DATE_AND_TIME</c> and the counts of <c>SYSTEM_CLOCK</c>, from a
/// <see cref="TimeProvider"/>, and the seconds of <c>CPU_TIME</c>, which no
/// provider has. A context is given one when it is made; a host that wants
/// other times gives one made over a provider of its own, or overrides
/// <see cref="GetCpuTime"/>.
/// </summary>
/// <remarks>
/// <para>
/// A context reads its clock from whatever thread it runs on, so a clock is
/// to be safe to read from several, as the system's own is.
/// </para>
/// <para>
/// A clock, and the provider it reads, does not call back into a library.
/// It is read in the middle of what a context is doing, with the call
/// scope of the call that is running as it stands, and what a procedure
/// reached from here would do to that call is not answered for.
/// </para>
/// </remarks>
/// <param name="timeProvider">What the date, the time of day, the zone and the counter of intervals are read from.</param>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
class FortranClock(TimeProvider timeProvider)
{
    /// <summary>Gets the clock of the system: its date, time of day, zone and counter, and the process's own processor time.</summary>
    public static FortranClock System { get; } = new(TimeProvider.System);

    /// <summary>Gets what the date, the time of day, the zone and the counter of intervals are read from.</summary>
    public TimeProvider TimeProvider { get; } = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));

    /// <summary>Gives how long the processor has worked for the process, which <c>CPU_TIME</c> gives.</summary>
    /// <returns>The time, of which only the difference between two says anything.</returns>
    public virtual TimeSpan GetCpuTime() => Environment.CpuUsage.TotalTime;
}
