// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace Fortrania.Runtime;

/// <content>
/// The functions of Fortran 90 over the bits of a whole number, and
/// <c>MVBITS</c>: a bit tested, set and cleared, a run of bits taken out,
/// turned round and moved. A place is counted from the lowest bit, which is
/// place nothing. A place or a length the language does not allow, below
/// nothing or past the number's bits, gives what the processor's shift
/// does with it and no failure, as a compiled program does.
/// </content>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
static unsafe partial class Fortran
{
    /// <summary>Says whether a bit of a whole number is one, as <c>BTEST</c> does.</summary>
    /// <param name="value">The whole number.</param>
    /// <param name="place">The bit, counted from the lowest at nothing.</param>
    /// <returns><see langword="true"/> where the bit is one.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Btest(int value, int place) => ((value >>> place) & 1) != 0;

    /// <inheritdoc cref="Btest(int, int)"/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Btest(long value, int place) => ((value >>> place) & 1L) != 0;

    /// <summary>Gives a whole number with one bit set to one, as <c>IBSET</c> does.</summary>
    /// <param name="value">The whole number.</param>
    /// <param name="place">The bit, counted from the lowest at nothing.</param>
    /// <returns>The number with that bit one and every other as it was.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Ibset(int value, int place) => value | (1 << place);

    /// <inheritdoc cref="Ibset(int, int)"/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static long Ibset(long value, int place) => value | (1L << place);

    /// <summary>Gives a whole number with one bit set to nothing, as <c>IBCLR</c> does.</summary>
    /// <param name="value">The whole number.</param>
    /// <param name="place">The bit, counted from the lowest at nothing.</param>
    /// <returns>The number with that bit nothing and every other as it was.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Ibclr(int value, int place) => value & ~(1 << place);

    /// <inheritdoc cref="Ibclr(int, int)"/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static long Ibclr(long value, int place) => value & ~(1L << place);

    /// <summary>Takes a run of bits out of a whole number, as <c>IBITS</c> does.</summary>
    /// <param name="value">The whole number.</param>
    /// <param name="place">The lowest bit of the run, counted from the lowest at nothing.</param>
    /// <param name="length">How many bits the run has.</param>
    /// <returns>The run as the lowest bits of a number whose other bits are nothing.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Ibits(int value, int place, int length) =>
        length >= 32 ? value >>> place : (value >>> place) & ((1 << length) - 1);

    /// <inheritdoc cref="Ibits(int, int, int)"/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static long Ibits(long value, int place, int length) =>
        length >= 64 ? value >>> place : (value >>> place) & ((1L << length) - 1);

    /// <summary>Turns all the bits of a whole number round, as <c>ISHFTC</c> with two arguments does.</summary>
    /// <param name="value">The whole number.</param>
    /// <param name="count">How many places: to the left for a positive count, to the right for a negative one.</param>
    /// <returns>The bits turned, those pushed out at one end coming in at the other.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Ishftc(int value, int count) => (int)BitOperations.RotateLeft((uint)value, count);

    /// <inheritdoc cref="Ishftc(int, int)"/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static long Ishftc(long value, int count) => (long)BitOperations.RotateLeft((ulong)value, count);

    /// <summary>Turns the lowest bits of a whole number round, as <c>ISHFTC</c> with three arguments does.</summary>
    /// <param name="value">The whole number.</param>
    /// <param name="count">How many places: to the left for a positive count, to the right for a negative one.</param>
    /// <param name="size">How many of the lowest bits are turned; the rest stay as they are.</param>
    /// <returns>The number with those bits turned among themselves.</returns>
    public static int Ishftc(int value, int count, int size)
    {
        if (size >= 32)
        {
            return Ishftc(value, count);
        }

        var mask = (1u << size) - 1;
        return (int)(((uint)value & ~mask) | (uint)Turn((uint)value & mask, count, size));
    }

    /// <inheritdoc cref="Ishftc(int, int, int)"/>
    public static long Ishftc(long value, int count, int size)
    {
        if (size >= 64)
        {
            return Ishftc(value, count);
        }

        var mask = (1UL << size) - 1;
        return (long)(((ulong)value & ~mask) | Turn((ulong)value & mask, count, size));
    }

    /// <summary>
    /// <c>CALL MVBITS ( FROM, FROMPOS, LEN, TO, TOPOS )</c>: a run of bits
    /// of one whole number copied over a run of another, whose other bits
    /// stay as they are. The two may be one variable: the run is read
    /// before anything is stored.
    /// </summary>
    /// <param name="context">The context of the program that calls.</param>
    /// <param name="from">The number the run is read from.</param>
    /// <param name="fromPlace">The lowest bit of the run read.</param>
    /// <param name="length">How many bits the run has.</param>
    /// <param name="to">The number the run is stored in.</param>
    /// <param name="toPlace">The lowest bit of where it is stored.</param>
    public static void MoveBits(FortranContext context, int* from, int* fromPlace, int* length, int* to, int* toPlace)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (*length <= 0)
        {
            return;
        }

        var mask = *length >= 32 ? uint.MaxValue : (1u << *length) - 1;
        var run = ((uint)*from >> *fromPlace) & mask;
        *to = (int)(((uint)*to & ~(mask << *toPlace)) | (run << *toPlace));
    }

    // The lowest bits of a number turned round among themselves: the rest
    // of the number is nothing here.
    private static ulong Turn(ulong low, int count, int size)
    {
        var by = ((count % size) + size) % size;
        return by == 0 ? low : ((low << by) | (low >> (size - by))) & ((1UL << size) - 1);
    }
}
