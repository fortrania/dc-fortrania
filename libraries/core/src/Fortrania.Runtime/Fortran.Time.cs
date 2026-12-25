// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.Globalization;
using System.Text;

namespace Fortrania.Runtime;

/// <content>
/// <c>CPU_TIME</c>, <c>SYSTEM_CLOCK</c> and <c>DATE_AND_TIME</c>, which read
/// the clock of the context they are given, <see cref="FortranContext.Clock"/>,
/// which the host can replace. An argument left out is no address, and is
/// passed over.
/// </content>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
static unsafe partial class Fortran
{
    /// <summary><c>CALL CPU_TIME ( TIME )</c>: how long the processor has worked for the process.</summary>
    /// <param name="context">The context whose clock is read.</param>
    /// <param name="time">Is set to the seconds, of which only the difference between two calls says anything.</param>
    public static void CpuTime(FortranContext context, float* time) => *time = (float)context.Clock.GetCpuTime().TotalSeconds;

    /// <summary><c>CALL CPU_TIME ( TIME )</c>, for a variable of double precision.</summary>
    /// <param name="context">The context whose clock is read.</param>
    /// <param name="time">Is set to the seconds, of which only the difference between two calls says anything.</param>
    public static void CpuTime(FortranContext context, double* time) => *time = context.Clock.GetCpuTime().TotalSeconds;

    /// <summary><c>CALL SYSTEM_CLOCK ( COUNT )</c>: a count of milliseconds, as the reference compiler counts for a default integer.</summary>
    /// <param name="context">The context whose clock is read.</param>
    /// <param name="count">Is set to the count, which goes back to nothing past the largest; nothing where it is left out.</param>
    public static void SystemClock(FortranContext context, int* count) => SystemClock(context, count, null, null);

    /// <summary><c>CALL SYSTEM_CLOCK ( COUNT, COUNT_RATE )</c>.</summary>
    /// <param name="context">The context whose clock is read.</param>
    /// <param name="count">Is set to the count; nothing where it is left out.</param>
    /// <param name="countRate">Is set to how many counts make a second, a thousand; nothing where it is left out.</param>
    public static void SystemClock(FortranContext context, int* count, int* countRate) => SystemClock(context, count, countRate, null);

    /// <summary><c>CALL SYSTEM_CLOCK ( COUNT, COUNT_RATE, COUNT_MAX )</c>.</summary>
    /// <param name="context">The context whose clock is read.</param>
    /// <param name="count">Is set to the count; nothing where it is left out.</param>
    /// <param name="countRate">Is set to how many counts make a second, a thousand; nothing where it is left out.</param>
    /// <param name="countMax">Is set to the largest count, the largest default integer; nothing where it is left out.</param>
    public static void SystemClock(FortranContext context, int* count, int* countRate, int* countMax)
    {
        // The milliseconds of the counter of the context's clock, which only
        // goes forward and is read as finely as the system gives it: only
        // the difference between two counts says anything. They are worked
        // out in 128 bits, exact whatever the counter's frequency and with
        // no overflow however long it has run.
        if (count is not null)
        {
            var provider = context.Clock.TimeProvider;
            var milliseconds = (long)((Int128)provider.GetTimestamp() * 1000 / provider.TimestampFrequency);
            *count = (int)(milliseconds % ((long)int.MaxValue + 1));
        }

        if (countRate is not null)
        {
            *countRate = 1000;
        }

        if (countMax is not null)
        {
            *countMax = int.MaxValue;
        }
    }

    /// <summary><c>CALL SYSTEM_CLOCK ( COUNT )</c>, for a variable of 64 bits: a count of nanoseconds.</summary>
    /// <param name="context">The context whose clock is read.</param>
    /// <param name="count">Is set to the count; nothing where it is left out.</param>
    public static void SystemClock(FortranContext context, long* count) => SystemClock(context, count, null, null);

    /// <summary><c>CALL SYSTEM_CLOCK ( COUNT, COUNT_RATE )</c>, for variables of 64 bits.</summary>
    /// <param name="context">The context whose clock is read.</param>
    /// <param name="count">Is set to the count; nothing where it is left out.</param>
    /// <param name="countRate">Is set to how many counts make a second, a thousand million; nothing where it is left out.</param>
    public static void SystemClock(FortranContext context, long* count, long* countRate) => SystemClock(context, count, countRate, null);

    /// <summary><c>CALL SYSTEM_CLOCK ( COUNT, COUNT_RATE, COUNT_MAX )</c>, for variables of 64 bits.</summary>
    /// <param name="context">The context whose clock is read.</param>
    /// <param name="count">Is set to the count; nothing where it is left out.</param>
    /// <param name="countRate">Is set to how many counts make a second, a thousand million; nothing where it is left out.</param>
    /// <param name="countMax">Is set to the largest count, the largest integer of 64 bits; nothing where it is left out.</param>
    public static void SystemClock(FortranContext context, long* count, long* countRate, long* countMax)
    {
        // Nanoseconds of the same counter, on every system: a program
        // that asks with whole numbers of 64 bits asks for a finer count
        // than a thousandth of a second, and the counter is read as
        // finely as the system gives it.
        const long Rate = 1_000_000_000;
        if (count is not null)
        {
            var provider = context.Clock.TimeProvider;
            var nanoseconds = (Int128)provider.GetTimestamp() * Rate / provider.TimestampFrequency;
            *count = (long)(nanoseconds % ((Int128)long.MaxValue + 1));
        }

        if (countRate is not null)
        {
            *countRate = Rate;
        }

        if (countMax is not null)
        {
            *countMax = long.MaxValue;
        }
    }

    /// <summary><c>CALL DATE_AND_TIME ( DATE )</c>.</summary>
    /// <param name="context">The context whose clock is read.</param>
    /// <param name="date">Is set to the date as <c>CCYYMMDD</c>.</param>
    /// <param name="dateLength">The length of <paramref name="date"/>.</param>
    public static void DateAndTime(FortranContext context, byte* date, int dateLength) => DateAndTime(context, date, dateLength, null, 0, null, 0, null);

    /// <summary><c>CALL DATE_AND_TIME ( DATE, TIME )</c>.</summary>
    /// <param name="context">The context whose clock is read.</param>
    /// <param name="date">Is set to the date as <c>CCYYMMDD</c>.</param>
    /// <param name="dateLength">The length of <paramref name="date"/>.</param>
    /// <param name="time">Is set to the time as <c>hhmmss.sss</c>.</param>
    /// <param name="timeLength">The length of <paramref name="time"/>.</param>
    public static void DateAndTime(FortranContext context, byte* date, int dateLength, byte* time, int timeLength) =>
        DateAndTime(context, date, dateLength, time, timeLength, null, 0, null);

    /// <summary><c>CALL DATE_AND_TIME ( DATE, TIME, ZONE )</c>.</summary>
    /// <param name="context">The context whose clock is read.</param>
    /// <param name="date">Is set to the date as <c>CCYYMMDD</c>.</param>
    /// <param name="dateLength">The length of <paramref name="date"/>.</param>
    /// <param name="time">Is set to the time as <c>hhmmss.sss</c>.</param>
    /// <param name="timeLength">The length of <paramref name="time"/>.</param>
    /// <param name="zone">Is set to the difference from universal time as <c>+hhmm</c>.</param>
    /// <param name="zoneLength">The length of <paramref name="zone"/>.</param>
    public static void DateAndTime(FortranContext context, byte* date, int dateLength, byte* time, int timeLength, byte* zone, int zoneLength) =>
        DateAndTime(context, date, dateLength, time, timeLength, zone, zoneLength, null);

    /// <summary><c>CALL DATE_AND_TIME ( DATE, TIME, ZONE, VALUES )</c>: the local date and time, as text and as numbers.</summary>
    /// <param name="context">The context whose clock is read.</param>
    /// <param name="date">Is set to the date as <c>CCYYMMDD</c>.</param>
    /// <param name="dateLength">The length of <paramref name="date"/>.</param>
    /// <param name="time">Is set to the time as <c>hhmmss.sss</c>.</param>
    /// <param name="timeLength">The length of <paramref name="time"/>.</param>
    /// <param name="zone">Is set to the difference from universal time as <c>+hhmm</c>.</param>
    /// <param name="zoneLength">The length of <paramref name="zone"/>.</param>
    /// <param name="values">
    /// Eight integers that are set to the year, the month, the day, the
    /// difference from universal time in minutes, the hour, the minute, the
    /// second and the millisecond.
    /// </param>
    public static void DateAndTime(FortranContext context, byte* date, int dateLength, byte* time, int timeLength, byte* zone, int zoneLength, int* values)
    {
        var now = context.Clock.TimeProvider.GetLocalNow();
        var offset = (int)now.Offset.TotalMinutes;
        var culture = CultureInfo.InvariantCulture;

        SetText(date, dateLength, now.ToString("yyyyMMdd", culture));
        SetText(time, timeLength, now.ToString("HHmmss.fff", culture));
        SetText(zone, zoneLength, string.Create(culture, $"{(offset < 0 ? '-' : '+')}{Math.Abs(offset) / 60:00}{Math.Abs(offset) % 60:00}"));

        if (values != null)
        {
            values[0] = now.Year;
            values[1] = now.Month;
            values[2] = now.Day;
            values[3] = offset;
            values[4] = now.Hour;
            values[5] = now.Minute;
            values[6] = now.Second;
            values[7] = now.Millisecond;
        }
    }

    // A value stored in a character variable: as many of its bytes as fit,
    // and blanks after them; nothing where there is no variable.
    internal static void SetText(byte* text, int length, string value)
    {
        if (text == null || length <= 0)
        {
            return;
        }

        var target = new Span<byte>(text, length);
        target.Fill(Blank);
        var bytes = Encoding.UTF8.GetBytes(value);
        bytes.AsSpan(0, Math.Min(bytes.Length, length)).CopyTo(target);
    }
}
