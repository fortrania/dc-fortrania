// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Fortrania.Runtime;

/// <content>
/// The functions of Fortran 90 over character values. Where what one gives
/// is a part of its argument, it is given as that part, an address into the
/// argument and a length, and nothing is copied: <c>TRIM</c> always, and
/// <c>ADJUSTL</c> where the blanks it would end in do not count. A
/// translation writes the length to a local the call is given, and reads it
/// after the address, as it does a concatenation's.
/// </content>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
static unsafe partial class Fortran
{
    /// <summary>Gives a character value without its trailing blanks, as <c>TRIM</c> does, as the value's own first part.</summary>
    /// <param name="text">The value.</param>
    /// <param name="length">The length of the value.</param>
    /// <param name="trimmed">Where to store the length of what is given.</param>
    /// <returns><paramref name="text"/>, whose first <paramref name="trimmed"/> characters are the value without its trailing blanks.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static byte* Trim(byte* text, int length, int* trimmed)
    {
        *trimmed = LenTrim(text, length);
        return text;
    }

    /// <summary>
    /// Gives a character value from its first character that is not a
    /// blank, as the value's own last part: what <c>ADJUSTL</c> gives without
    /// the blanks it ends in, where those do not count, as in an assignment
    /// or a comparison, which take a shorter value as followed by blanks.
    /// </summary>
    /// <param name="text">The value.</param>
    /// <param name="length">The length of the value.</param>
    /// <param name="remaining">Where to store the length of what is given.</param>
    /// <returns>The address of the value's first character that is not a blank, or of its end when it is all blanks.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static byte* SkipLeadingBlanks(byte* text, int length, int* remaining)
    {
        length = Math.Max(length, 0);
        var skipped = new ReadOnlySpan<byte>(text, length).IndexOfAnyExcept(Blank);
        skipped = skipped < 0 ? length : skipped;
        *remaining = length - skipped;
        return text + skipped;
    }

    /// <summary>Moves a character value left as <c>ADJUSTL</c> does: its leading blanks go to its end.</summary>
    /// <param name="target">Where to put what is given, as long as the value, and not overlapping it.</param>
    /// <param name="text">The value.</param>
    /// <param name="length">The length of the value, which is that of what is given.</param>
    /// <returns><paramref name="target"/>.</returns>
    public static byte* AdjustLeft(byte* target, byte* text, int length)
    {
        int remaining;
        var start = SkipLeadingBlanks(text, length, &remaining);
        Assign(target, length, start, remaining);
        return target;
    }

    /// <summary>Moves a character value right as <c>ADJUSTR</c> does: its trailing blanks go to its start.</summary>
    /// <param name="target">Where to put what is given, as long as the value, and not overlapping it.</param>
    /// <param name="text">The value.</param>
    /// <param name="length">The length of the value, which is that of what is given.</param>
    /// <returns><paramref name="target"/>.</returns>
    public static byte* AdjustRight(byte* target, byte* text, int length)
    {
        length = Math.Max(length, 0);
        var kept = LenTrim(text, length);
        new Span<byte>(target, length - kept).Fill(Blank);
        new ReadOnlySpan<byte>(text, kept).CopyTo(new Span<byte>(target + length - kept, kept));
        return target;
    }

    /// <summary>Gives the character of a code, as <c>CHAR</c> and <c>ACHAR</c> do, where a procedure can be given its address.</summary>
    /// <param name="code">The code. Only its lowest byte counts, as the reference compiler stores it.</param>
    /// <returns>The address of the character in a table of every byte, kept in the assembly's image, which is not to be written.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static byte* ToCharacter(int code) =>
        (byte*)Unsafe.AsPointer(ref MemoryMarshal.GetReference(EveryByte)) + (byte)code;

    /// <summary>Finds where one character value occurs in another, from the front or from the back, as <c>INDEX</c> does.</summary>
    /// <param name="text">The value searched.</param>
    /// <param name="textLength">The length of the value searched.</param>
    /// <param name="sought">The value looked for.</param>
    /// <param name="soughtLength">The length of the value looked for.</param>
    /// <param name="back">Whether the last occurrence is wanted, and not the first.</param>
    /// <returns>
    /// The position of its first character, counted from one, or zero when it
    /// does not occur. A value of no length occurs at the front, and from the
    /// back after the end.
    /// </returns>
    public static int Index(byte* text, int textLength, byte* sought, int soughtLength, bool back)
    {
        textLength = Math.Max(textLength, 0);
        soughtLength = Math.Max(soughtLength, 0);
        if (soughtLength == 0)
        {
            return back ? textLength + 1 : 1;
        }

        var searched = new ReadOnlySpan<byte>(text, textLength);
        var value = new ReadOnlySpan<byte>(sought, soughtLength);
        return (back ? searched.LastIndexOf(value) : searched.IndexOf(value)) + 1;
    }

    /// <summary>Finds the first or the last character of a value that is one of a set, as <c>SCAN</c> does.</summary>
    /// <param name="text">The value searched.</param>
    /// <param name="textLength">The length of the value searched.</param>
    /// <param name="set">The characters looked for.</param>
    /// <param name="setLength">How many characters the set has.</param>
    /// <param name="back">Whether the last is wanted, and not the first.</param>
    /// <returns>Its position, counted from one, or zero when the value has none of the set.</returns>
    public static int Scan(byte* text, int textLength, byte* set, int setLength, bool back)
    {
        var searched = new ReadOnlySpan<byte>(text, Math.Max(textLength, 0));
        var any = new ReadOnlySpan<byte>(set, Math.Max(setLength, 0));
        return (back ? searched.LastIndexOfAny(any) : searched.IndexOfAny(any)) + 1;
    }

    /// <summary>Finds the first or the last character of a value that is none of a set, as <c>VERIFY</c> does.</summary>
    /// <param name="text">The value searched.</param>
    /// <param name="textLength">The length of the value searched.</param>
    /// <param name="set">The characters passed over.</param>
    /// <param name="setLength">How many characters the set has.</param>
    /// <param name="back">Whether the last is wanted, and not the first.</param>
    /// <returns>Its position, counted from one, or zero when every character of the value is one of the set.</returns>
    public static int Verify(byte* text, int textLength, byte* set, int setLength, bool back)
    {
        var searched = new ReadOnlySpan<byte>(text, Math.Max(textLength, 0));
        var passed = new ReadOnlySpan<byte>(set, Math.Max(setLength, 0));
        return (back ? searched.LastIndexOfAnyExcept(passed) : searched.IndexOfAnyExcept(passed)) + 1;
    }

    // Every byte once, in order, so that the character of a code is an
    // address into the image and nothing is stored.
    private static ReadOnlySpan<byte> EveryByte =>
    [
        0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15,
        16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31,
        32, 33, 34, 35, 36, 37, 38, 39, 40, 41, 42, 43, 44, 45, 46, 47,
        48, 49, 50, 51, 52, 53, 54, 55, 56, 57, 58, 59, 60, 61, 62, 63,
        64, 65, 66, 67, 68, 69, 70, 71, 72, 73, 74, 75, 76, 77, 78, 79,
        80, 81, 82, 83, 84, 85, 86, 87, 88, 89, 90, 91, 92, 93, 94, 95,
        96, 97, 98, 99, 100, 101, 102, 103, 104, 105, 106, 107, 108, 109, 110, 111,
        112, 113, 114, 115, 116, 117, 118, 119, 120, 121, 122, 123, 124, 125, 126, 127,
        128, 129, 130, 131, 132, 133, 134, 135, 136, 137, 138, 139, 140, 141, 142, 143,
        144, 145, 146, 147, 148, 149, 150, 151, 152, 153, 154, 155, 156, 157, 158, 159,
        160, 161, 162, 163, 164, 165, 166, 167, 168, 169, 170, 171, 172, 173, 174, 175,
        176, 177, 178, 179, 180, 181, 182, 183, 184, 185, 186, 187, 188, 189, 190, 191,
        192, 193, 194, 195, 196, 197, 198, 199, 200, 201, 202, 203, 204, 205, 206, 207,
        208, 209, 210, 211, 212, 213, 214, 215, 216, 217, 218, 219, 220, 221, 222, 223,
        224, 225, 226, 227, 228, 229, 230, 231, 232, 233, 234, 235, 236, 237, 238, 239,
        240, 241, 242, 243, 244, 245, 246, 247, 248, 249, 250, 251, 252, 253, 254, 255,
    ];
}
