// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;

namespace Fortrania.Runtime;

/// <summary>
/// Where a program's times come from: the date and the time of day of
/// <c>DATE_AND_TIME</c>, the counts of <c>SYSTEM_CLOCK</c> and the seconds of
/// <c>CPU_TIME</c>. A context is given one when it is made, and a host that
/// wants other times gives its own, or one made over a
/// <see cref="TimeProvider"/> of its own.
/// </summary>
/// <remarks>
/// <para>
/// The language says what each of these gives and not how finely, which is
/// each compiler's to choose. A count of a default integer is read from the
/// system's tick count, cheap to read and as coarse as the system's timer,
/// which is what the reference compiler does on Windows, for a program that
/// asks the clock at every line it writes to a log; a host that wants it
/// finer overrides <see cref="GetMilliseconds"/>. Over another provider than
/// the system's, every count is that provider's, so a host or a test that
/// gives one has all the times from it.
/// </para>
/// <para>
/// A context reads its clock from whatever thread it runs on, so a clock is
/// to be safe to read from several, as the system's own is.
/// </para>
/// </remarks>
/// <param name="time">What the date, the time of day and the counter of fine intervals are read from.</param>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
class FortranClock(TimeProvider time)
{
    /// <summary>Gets the clock of the system: its date, time of day and zone, its tick count and its counter.</summary>
    public static FortranClock System { get; } = new(TimeProvider.System);

    /// <summary>Gets what the date, the time of day and the zone of <c>DATE_AND_TIME</c> are read from.</summary>
    public TimeProvider Time { get; } = time ?? throw new ArgumentNullException(nameof(time));

    /// <summary>Gets how many counts of <see cref="GetTimestamp"/> make a second.</summary>
    public virtual long TimestampFrequency => Time.TimestampFrequency;

    /// <summary>Gives the count of a counter that only goes forward, as finely as the provider gives one.</summary>
    /// <returns>The count, of which only the difference between two says anything.</returns>
    public virtual long GetTimestamp() => Time.GetTimestamp();

    /// <summary>
    /// Gives the milliseconds of a clock that only goes forward, which
    /// <c>SYSTEM_CLOCK</c> of a default integer counts: the system's tick
    /// count over the system's provider, and the provider's counter over any
    /// other.
    /// </summary>
    /// <returns>The milliseconds, of which only the difference between two says anything.</returns>
    public virtual long GetMilliseconds() =>
        ReferenceEquals(Time, TimeProvider.System)
            ? Environment.TickCount64

            // Worked out in 128 bits: exact whatever the counter's frequency,
            // and with no overflow however long it has run.
            : (long)((Int128)GetTimestamp() * 1000 / TimestampFrequency);

    /// <summary>Gives how long the processor has worked for the process, which <c>CPU_TIME</c> gives.</summary>
    /// <returns>The time, of which only the difference between two says anything.</returns>
    public virtual TimeSpan GetCpuTime() => Environment.CpuUsage.TotalTime;
}
