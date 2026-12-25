// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.Globalization;

namespace Fortrania.Runtime;

/// <content>
/// Numbers into the characters a format asks for. Each field is laid out
/// in bytes its caller gives, and no string is made on the way: a program
/// that writes a table writes one field after another, and what each
/// costs is all the table costs.
/// </content>
/// <remarks>
/// <para>
/// The digits of a real come from its shortest form, the fewest digits
/// that say the number apart from every other of its precision, wherever
/// those give the same as rounding its exact value would. They do unless
/// what follows the last digit kept is a five and nothing more, which may
/// be a number exactly half way or one a hair to either side; or the
/// shortest form has no more digits than are kept and more than fifteen
/// are. For those the exact expansion is asked for, as far as is needed.
/// </para>
/// <para>
/// Why the shortest form may stand in. It lies within half the distance
/// to the next number of the precision. Where it has more digits than
/// are kept, and they are not that one five, no number half way between
/// two rounded ones lies between it and the exact value: such a number
/// would say the value apart in fewer digits, and be the shortest form
/// itself. And padded with zeros to no more than fifteen digits it is
/// the nearest number of so many digits, those lying further apart than
/// the numbers of the precision do. That last holds for a number with
/// all the bits of its precision, and not for the smallest, which have
/// lost some: those are always rounded from their exact value. And a
/// shortest form of seventeen digits is the exact value rounded to
/// seventeen: the nearest number of so many digits always says the
/// value apart, those lying closer together than the numbers of the
/// precision, and the shortest form is the nearest of those that do.
/// </para>
/// </remarks>
internal static partial class NumberEditing
{
    /// <summary>The bytes a caller may take from the stack for a field or for digits; more is taken from the heap.</summary>
    public const int StackRoom = 512;

    // The digits the shortest form of a number of 64 bits has at most.
    private const int ShortestDigits = 17;

    // Up to this many digits, the shortest form padded with zeros is the
    // exact value rounded.
    private const int PaddedDigits = 15;

    // The digits kept past the last one written, which say which way the
    // exact value rounds in all but the rarest case.
    private const int GuardDigits = 20;

    /// <summary>Says how many bytes a field may take: its width, or where it has none, room for the largest number with so many digits after the point.</summary>
    /// <param name="width">The field's width; nothing for as wide as the number.</param>
    /// <param name="digits">The digits after the point, or the fewest of a whole number.</param>
    /// <returns>The bytes to give the method that lays the field out.</returns>
    public static int GetRoom(int width, int digits) => width > 0 ? width : Math.Max(digits, 0) + 344;

    /// <summary><c>Iw</c> or <c>Iw.m</c>.</summary>
    /// <param name="value">The number.</param>
    /// <param name="width">The field's width.</param>
    /// <param name="least">The fewest digits to write, or -1 for no such limit. With zero, a zero is written as blanks.</param>
    /// <param name="showsPlus">Whether a number that is not negative is written with a plus sign, as <c>SP</c> asks.</param>
    /// <param name="destination">Where the field is laid out, of <see cref="GetRoom"/> bytes.</param>
    /// <returns>The length of the field.</returns>
    public static int Integer(long value, int width, int least, bool showsPlus, Span<byte> destination)
    {
        Span<byte> digits = stackalloc byte[20];
        var count = 0;

        // The size of the most negative number is one more than the
        // largest has.
        for (var left = value < 0 ? (ulong)(-(value + 1)) + 1 : (ulong)value; left != 0; left /= 10)
        {
            digits[^++count] = (byte)('0' + (int)(left % 10));
        }

        // Nothing is one digit, unless none is asked for at least.
        var shown = Math.Max(count, least < 0 ? 1 : least);
        if (shown == 0)
        {
            return Field([], width, destination);
        }

        var sign = value < 0 ? (byte)'-' : showsPlus ? (byte)'+' : (byte)0;
        var length = shown + (sign != 0 ? 1 : 0);
        Span<byte> text = length <= StackRoom ? stackalloc byte[StackRoom] : new byte[length];
        text = text[..length];
        text.Fill((byte)'0');
        if (sign != 0)
        {
            text[0] = sign;
        }

        digits[^count..].CopyTo(text[^count..]);
        return Field(text, width, destination);
    }

    /// <summary><c>Lw</c>.</summary>
    /// <param name="value">The value.</param>
    /// <param name="width">The field's width.</param>
    /// <param name="destination">Where the field is laid out.</param>
    /// <returns>The length of the field: <c>T</c> or <c>F</c> at its right end.</returns>
    public static int Logical(bool value, int width, Span<byte> destination) => Field(value ? "T"u8 : "F"u8, width, destination);

    /// <summary><c>Fw.d</c>.</summary>
    /// <param name="value">The number.</param>
    /// <param name="width">The field's width.</param>
    /// <param name="decimals">The digits after the point.</param>
    /// <param name="scale">The scale factor in effect: the number is written multiplied by ten to that power.</param>
    /// <param name="showsPlus">Whether a number that is not negative is written with a plus sign, as <c>SP</c> asks.</param>
    /// <param name="destination">Where the field is laid out, of <see cref="GetRoom"/> bytes.</param>
    /// <returns>The length of the field.</returns>
    public static int Fixed(double value, int width, int decimals, int scale, bool showsPlus, Span<byte> destination)
    {
        if (!double.IsFinite(value))
        {
            return NotFinite(value, width, showsPlus, destination);
        }

        // The scale factor moves the point and no digit: so many more of
        // the number's own digits are kept, and none is worked out twice.
        var most = Math.Max(decimals + scale, 0) + 330;
        Span<byte> digits = most <= StackRoom ? stackalloc byte[StackRoom] : new byte[most];
        var count = Round(Math.Abs(value), significant: null, decimals + scale, digits, out var exponent);
        digits = digits[..count];
        if (count > 0)
        {
            exponent += scale;
        }

        // The digits stand for 0.d1d2... times ten to the exponent; the
        // point goes after the first so many of them.
        var before = Math.Max(exponent, 0);
        Span<byte> parts = before + decimals <= StackRoom ? stackalloc byte[StackRoom] : new byte[before + decimals];
        var whole = parts[..before];
        var fraction = parts.Slice(before, decimals);
        parts[..(before + decimals)].Fill((byte)'0');
        if (exponent > 0)
        {
            digits[..Math.Min(exponent, count)].CopyTo(whole);
        }

        if (exponent >= 0)
        {
            if (exponent < count)
            {
                var rest = digits[exponent..];
                rest[..Math.Min(rest.Length, decimals)].CopyTo(fraction);
            }
        }
        else if (-exponent < decimals)
        {
            digits[..Math.Min(count, decimals + exponent)].CopyTo(fraction[-exponent..]);
        }

        return Pointed(GetSign(value, showsPlus), whole, fraction, [], width, destination);
    }

    /// <summary><c>Ew.d</c>, <c>Ew.dEe</c> or <c>Dw.d</c>.</summary>
    /// <param name="value">The number.</param>
    /// <param name="width">The field's width.</param>
    /// <param name="decimals">The digits after the point.</param>
    /// <param name="exponentDigits">The digits of the exponent, or -1 where the format gives none.</param>
    /// <param name="letter">The letter before the exponent.</param>
    /// <param name="scale">The scale factor in effect: how many digits stand before the point.</param>
    /// <param name="showsPlus">Whether a number that is not negative is written with a plus sign, as <c>SP</c> asks.</param>
    /// <param name="destination">Where the field is laid out, of <see cref="GetRoom"/> bytes.</param>
    /// <returns>The length of the field.</returns>
    public static int Exponent(double value, int width, int decimals, int exponentDigits, byte letter, int scale, bool showsPlus, Span<byte> destination)
    {
        if (!double.IsFinite(value))
        {
            return NotFinite(value, width, showsPlus, destination);
        }

        // With no scale factor the digits follow the point. A positive one
        // puts so many digits before it and writes one digit more in all;
        // a negative one puts so many zeros after it in place of digits.
        var significant = scale > 0 ? decimals + 1 : decimals + scale;
        if (scale > decimals + 1 || significant < 1)
        {
            return Fill(width, destination);
        }

        // Its zeros where the scale factor is negative, then the digits.
        var zeros = scale > 0 ? 0 : -scale;
        var room = zeros + significant + 1;
        Span<byte> parts = room <= StackRoom ? stackalloc byte[StackRoom] : new byte[room];
        parts[..room].Fill((byte)'0');
        var digits = parts.Slice(zeros, significant + 1);
        var exponent = 0;
        if (value != 0)
        {
            Round(Math.Abs(value), significant, decimals: null, digits, out exponent);
            exponent -= scale;
        }

        var whole = scale > 0 ? digits[..scale] : [];
        var fraction = scale > 0 ? digits[scale..significant] : parts[..(zeros + significant)];
        Span<byte> tail = stackalloc byte[Math.Max(exponentDigits, 3) + 2];
        var length = GetExponentText(exponent, exponentDigits, letter, tail);
        return length < 0
            ? Fill(width, destination)
            : Pointed(GetSign(value, showsPlus), whole, fraction, tail[..length], width, destination);
    }

    /// <summary>
    /// <c>ENw.d</c> or <c>ENw.dEe</c> of Fortran 90: a number with an
    /// exponent that is a multiple of three, and so with one to three
    /// digits before the point, the first of them no zero unless the
    /// number is. The scale factor does not count for it.
    /// </summary>
    /// <param name="value">The number.</param>
    /// <param name="width">The field's width.</param>
    /// <param name="decimals">The digits after the point.</param>
    /// <param name="exponentDigits">The digits of the exponent, or -1 where the format gives none.</param>
    /// <param name="showsPlus">Whether a number that is not negative is written with a plus sign, as <c>SP</c> asks.</param>
    /// <param name="destination">Where the field is laid out, of <see cref="GetRoom"/> bytes.</param>
    /// <returns>The length of the field.</returns>
    public static int Engineering(double value, int width, int decimals, int exponentDigits, bool showsPlus, Span<byte> destination)
    {
        if (!double.IsFinite(value))
        {
            return NotFinite(value, width, showsPlus, destination);
        }

        var room = decimals + 5;
        Span<byte> digits = room <= StackRoom ? stackalloc byte[StackRoom] : new byte[room];
        digits[..room].Fill((byte)'0');
        var before = 1;
        var power = 0;
        if (value != 0)
        {
            // Where the first digit stands says how many digits come
            // before the point. Rounding to that many and the decimals
            // may carry into a place more: the number is then a one and
            // zeros, with a digit more before the point, or, where there
            // were three already, with one and the next exponent.
            var size = Math.Abs(value);
            var first = GetFirstPlace(size) - 1;
            before = (((first % 3) + 3) % 3) + 1;
            var count = Round(size, before + decimals, decimals: null, digits, out var exponent);
            power = first - before + 1;
            if (exponent - 1 > first)
            {
                if (before == 3)
                {
                    before = 1;
                    power += 3;
                }
                else
                {
                    // One digit more before the point: a zero after the
                    // digits there are.
                    digits[count] = (byte)'0';
                    before++;
                }
            }
        }

        Span<byte> tail = stackalloc byte[Math.Max(exponentDigits, 3) + 2];
        var length = GetExponentText(power, exponentDigits, (byte)'E', tail);
        return length < 0
            ? Fill(width, destination)
            : Pointed(GetSign(value, showsPlus), digits[..before], digits.Slice(before, decimals), tail[..length], width, destination);
    }

    /// <summary>
    /// <c>Gw.d</c> or <c>Gw.dEe</c>: a number that rounds to less than a
    /// tenth, or to more than <paramref name="digits"/> digits before the
    /// point, is written as <c>E</c> writes it. Any other is written
    /// without an exponent, with as many digits in all, and with blanks
    /// where the exponent would stand; the scale factor does not count
    /// for it.
    /// </summary>
    /// <param name="value">The number.</param>
    /// <param name="width">The field's width; more than none.</param>
    /// <param name="digits">The significant digits; more than none.</param>
    /// <param name="exponentDigits">The digits of the exponent, or -1 where the format gives none.</param>
    /// <param name="scale">The scale factor in effect.</param>
    /// <param name="showsPlus">Whether a number that is not negative is written with a plus sign, as <c>SP</c> asks.</param>
    /// <param name="destination">Where the field is laid out, of <paramref name="width"/> bytes.</param>
    /// <returns>The length of the field.</returns>
    public static int General(double value, int width, int digits, int exponentDigits, int scale, bool showsPlus, Span<byte> destination)
    {
        if (!double.IsFinite(value))
        {
            return NotFinite(value, width, showsPlus, destination);
        }

        // The number rounded to its digits says the form: where its point
        // then falls before the first digit or among the digits, it is
        // written without an exponent. Zero is written as a number below
        // ten is.
        var places = 1;
        if (value != 0)
        {
            Span<byte> rounded = digits + 1 <= StackRoom ? stackalloc byte[StackRoom] : new byte[digits + 1];
            Round(Math.Abs(value), digits, decimals: null, rounded, out places);
        }

        if (places < 0 || places > digits)
        {
            return Exponent(value, width, digits, exponentDigits, (byte)'E', scale, showsPlus, destination);
        }

        // A field too narrow for the blanks keeps one place for the number.
        var blanks = Math.Min(exponentDigits > 0 ? exponentDigits + 2 : 4, width - 1);
        var plain = Fixed(value, width - blanks, digits - places, 0, showsPlus, destination);
        if (destination[0] == '*')
        {
            return Fill(width, destination);
        }

        destination.Slice(plain, blanks).Fill(Blank);
        return width;
    }

    /// <summary>
    /// A number as list-directed output has it: with all the digits its
    /// type holds, as a plain number where it is neither very large nor
    /// very small, followed by blanks where an exponent would stand, and
    /// with an exponent otherwise.
    /// </summary>
    /// <param name="value">The number.</param>
    /// <param name="width">The field's width.</param>
    /// <param name="digits">The significant digits to write.</param>
    /// <param name="exponentDigits">The digits of an exponent.</param>
    /// <param name="destination">Where the field is laid out, with room for the number where it is wider than the field.</param>
    /// <returns>The length of the field.</returns>
    public static int ListDirected(double value, int width, int digits, int exponentDigits, Span<byte> destination)
    {
        if (!double.IsFinite(value))
        {
            return NotFinite(value, width, showsPlus: false, destination);
        }

        Span<byte> all = stackalloc byte[digits + 1];
        all.Fill((byte)'0');
        var exponent = 1;
        if (value != 0)
        {
            Round(Math.Abs(value), digits, decimals: null, all, out exponent);
        }

        Span<byte> text = stackalloc byte[digits + exponentDigits + 16];
        var length = 0;
        if (double.IsNegative(value))
        {
            text[length++] = (byte)'-';
        }

        if (exponent >= 0 && exponent <= digits)
        {
            if (exponent > 0)
            {
                all[..exponent].CopyTo(text[length..]);
                length += exponent;
            }
            else
            {
                text[length++] = (byte)'0';
            }

            text[length++] = (byte)'.';
            all[exponent..digits].CopyTo(text[length..]);
            length += digits - exponent;

            // At the right of the places before the blanks an exponent
            // would take, and the blanks after it.
            var start = Math.Max(width - exponentDigits - 2 - length, 0);
            var whole = Math.Max(start + length, width);
            destination[..whole].Fill(Blank);
            text[..length].CopyTo(destination[start..]);
            return whole;
        }

        var power = exponent - 1;
        text[length++] = all[0];
        text[length++] = (byte)'.';
        all[1..digits].CopyTo(text[length..]);
        length += digits - 1;
        text[length++] = (byte)'E';
        text[length++] = power < 0 ? (byte)'-' : (byte)'+';
        length += WriteSize(Math.Abs(power), exponentDigits, text[length..]);

        var from = Math.Max(width - length, 0);
        destination[..from].Fill(Blank);
        text[..length].CopyTo(destination[from..]);
        return from + length;
    }

    /// <summary>
    /// A part of a complex value as list-directed output has it: as
    /// <see cref="ListDirected"/> writes the number, without the blanks around
    /// it, and with one digit more where it has an exponent, which is how
    /// the reference compiler writes a part and not a number by itself.
    /// </summary>
    /// <param name="value">The part.</param>
    /// <param name="width">The width of the field a number by itself is given.</param>
    /// <param name="digits">The significant digits a number by itself is written with.</param>
    /// <param name="exponentDigits">The digits of an exponent.</param>
    /// <param name="destination">Where the part is laid out.</param>
    /// <returns>The length of the part's text.</returns>
    public static int ListDirectedPart(double value, int width, int digits, int exponentDigits, Span<byte> destination)
    {
        Span<byte> field = stackalloc byte[width + digits + exponentDigits + 16];
        var alone = field[..ListDirected(value, width, digits, exponentDigits, field)].Trim(Blank);
        if (!double.IsFinite(value) || alone.IndexOf((byte)'E') < 0)
        {
            alone.CopyTo(destination);
            return alone.Length;
        }

        Span<byte> all = stackalloc byte[digits + 2];
        Round(Math.Abs(value), digits + 1, decimals: null, all, out var exponent);
        var power = exponent - 1;
        var length = 0;
        if (double.IsNegative(value))
        {
            destination[length++] = (byte)'-';
        }

        destination[length++] = all[0];
        destination[length++] = (byte)'.';
        all[1..(digits + 1)].CopyTo(destination[length..]);
        length += digits;
        destination[length++] = (byte)'E';
        destination[length++] = power < 0 ? (byte)'-' : (byte)'+';
        return length + WriteSize(Math.Abs(power), exponentDigits, destination[length..]);
    }

    // A whole number that is not negative in no fewer digits than asked
    // for, with zeros before it; how many were written.
    private static int WriteSize(int size, int least, Span<byte> destination)
    {
        Span<byte> digits = stackalloc byte[10];
        var count = 0;
        do
        {
            digits[^++count] = (byte)('0' + (size % 10));
            size /= 10;
        }
        while (size != 0);

        var length = Math.Max(count, least);
        destination[..(length - count)].Fill((byte)'0');
        digits[^count..].CopyTo(destination[(length - count)..]);
        return length;
    }

    // Sets a number with a point into its field. The zero before the
    // point is optional and goes first when the field is too narrow.
    private static int Pointed(byte sign, ReadOnlySpan<byte> whole, ReadOnlySpan<byte> fraction, ReadOnlySpan<byte> tail, int width, Span<byte> destination)
    {
        var signed = sign != 0 ? 1 : 0;
        var rest = 1 + fraction.Length + tail.Length;

        // A point with no digit on either side of it is no number, so the
        // zero is written there whether it fits or not.
        var hasZero = whole.Length == 0 && (signed + 1 + rest <= width || fraction.Length == 0);
        var length = signed + (hasZero ? 1 : whole.Length) + rest;
        if (width != 0 && length > width)
        {
            return Fill(width, destination);
        }

        var at = width == 0 ? 0 : width - length;
        destination[..at].Fill(Blank);
        if (sign != 0)
        {
            destination[at++] = sign;
        }

        if (hasZero)
        {
            destination[at++] = (byte)'0';
        }
        else
        {
            whole.CopyTo(destination[at..]);
            at += whole.Length;
        }

        destination[at++] = (byte)'.';
        fraction.CopyTo(destination[at..]);
        at += fraction.Length;
        tail.CopyTo(destination[at..]);
        return at + tail.Length;
    }

    private static byte GetSign(double value, bool showsPlus) => double.IsNegative(value) ? (byte)'-' : showsPlus ? (byte)'+' : (byte)0;

    // The exponent of a number as E and D editing write it: the letter, a
    // sign and two digits, or as many digits as the format gives; three
    // digits where it gives none take the place of the letter. Less than
    // nothing where the exponent has more digits than there is room for.
    private static int GetExponentText(int exponent, int exponentDigits, byte letter, Span<byte> destination)
    {
        var size = Math.Abs(exponent);
        var count = size < 10 ? 1 : size < 100 ? 2 : size < 1000 ? 3 : size < 10000 ? 4 : 5;
        var mark = exponent < 0 ? (byte)'-' : (byte)'+';
        if (exponentDigits > 0)
        {
            if (count > exponentDigits)
            {
                return -1;
            }

            destination[0] = letter;
            destination[1] = mark;
            return 2 + WriteSize(size, exponentDigits, destination[2..]);
        }

        switch (count)
        {
            case <= 2:
                destination[0] = letter;
                destination[1] = mark;
                return 2 + WriteSize(size, 2, destination[2..]);
            case 3:
                destination[0] = mark;
                return 1 + WriteSize(size, 3, destination[1..]);
            default:
                return -1;
        }
    }

    private static int NotFinite(double value, int width, bool showsPlus, Span<byte> destination)
    {
        if (double.IsNaN(value))
        {
            return Field("NaN"u8, width, destination);
        }

        var sign = value < 0 ? (byte)'-' : showsPlus ? (byte)'+' : (byte)0;
        var signed = sign != 0 ? 1 : 0;
        Span<byte> text = stackalloc byte[9];
        text[0] = sign;
        var name = signed + 8 <= width ? "Infinity"u8 : "Inf"u8;
        name.CopyTo(text[signed..]);
        return Field(text[..(signed + name.Length)], width, destination);
    }

    // A field of asterisks: what was to be written does not fit.
    private static int Fill(int width, Span<byte> destination)
    {
        destination[..width].Fill((byte)'*');
        return width;
    }

    // Puts what is to be written at the right end of its field. A width of
    // zero takes whatever the number needs.
    private static int Field(ReadOnlySpan<byte> text, int width, Span<byte> destination)
    {
        if (width == 0)
        {
            text.CopyTo(destination);
            return text.Length;
        }

        if (text.Length > width)
        {
            return Fill(width, destination);
        }

        destination[..(width - text.Length)].Fill(Blank);
        text.CopyTo(destination[(width - text.Length)..]);
        return width;
    }

    // Rounds a positive number to so many significant digits, or to so
    // many decimals, and gives the digits kept, as many as it says, with
    // the power of ten that makes them the number when a point is put
    // before the first. The digits are given room for one more than are
    // kept.
    private static int Round(double value, int? significant, int? decimals, Span<byte> result, out int exponent)
    {
        exponent = 0;
        if (value == 0)
        {
            var zeros = significant ?? 0;
            result[..zeros].Fill((byte)'0');
            return zeros;
        }

        // Where the first digit of the shortest form stands is where
        // that of the exact value does, but for a power of ten the value
        // lies a hair below, which comes to the same once rounded.
        Span<byte> shortest = stackalloc byte[ShortestDigits + 1];
        var length = GetShortest(value, shortest, out var first);
        var kept = significant ?? first + decimals!.Value;
        if (kept < 0)
        {
            // Its first digit lies after the last place kept, and not next
            // to it: nothing is left of the number.
            return 0;
        }

        bool isUp;
        if (double.IsNormal(value)
            && (kept >= length
                ? kept <= PaddedDigits || (kept == ShortestDigits && length == ShortestDigits)
                : !(length == kept + 1 && shortest[kept] == '5')))
        {
            exponent = first;
            result[..kept].Fill((byte)'0');
            shortest[..Math.Min(kept, length)].CopyTo(result);
            isUp = kept < length && shortest[kept] >= '5';
        }
        else
        {
            // The exact value, as far as the digits kept and a guard of
            // more, which say which way to round in all but the rarest
            // case. Where the first digit stands is found with them, and
            // may be a place before where the shortest form has it.
            var asked = kept + GuardDigits + 1;
            Span<byte> digits = asked + 1 <= StackRoom ? stackalloc byte[StackRoom] : new byte[asked + 1];
            var count = Split(value, asked, digits, out exponent);
            kept = significant ?? exponent + decimals!.Value;
            if (kept < 0)
            {
                exponent = 0;
                return 0;
            }

            var tail = digits[kept..count];
            isUp = tail[0] >= '5';
            if (tail[0] == '5' && tail[1..].IndexOfAnyExcept((byte)'0') < 0)
            {
                // It looks exactly half way, which the guard cannot
                // settle: the number's whole expansion can.
                var whole = new byte[ExactDigits + 2];
                var exact = whole.AsSpan(kept, Split(value, ExactDigits, whole, out _) - kept);
                var isHalf = exact[0] == '5' && exact[1..].IndexOfAnyExcept((byte)'0') < 0;
                isUp = isHalf ? kept > 0 && (digits[kept - 1] - '0') % 2 == 1 : exact[0] >= '5';
            }

            digits[..kept].CopyTo(result);
        }

        if (!isUp)
        {
            return kept;
        }

        var index = kept - 1;
        while (index >= 0 && result[index] == '9')
        {
            result[index--] = (byte)'0';
        }

        if (index >= 0)
        {
            result[index]++;
            return kept;
        }

        // Every digit was a nine, or none was kept: the number rounds up
        // to a one in the place before, with the zeros after it where a
        // count of decimals is kept, and in as many digits as before
        // where a count of digits is.
        exponent++;
        if (significant is null)
        {
            result[kept] = (byte)'0';
            result[0] = (byte)'1';
            return kept + 1;
        }

        result[0] = (byte)'1';
        return Math.Max(kept, 1);
    }

    // Where the first digit of a positive number's exact value stands:
    // the power of ten that makes its digits the number when a point is
    // put before the first.
    private static int GetFirstPlace(double value)
    {
        Span<byte> shortest = stackalloc byte[ShortestDigits + 1];
        var length = GetShortest(value, shortest, out var first);
        if (length != 1 || shortest[0] != '1')
        {
            return first;
        }

        // A power of ten as its shortest form, which the value may lie a
        // hair below.
        Span<byte> digits = stackalloc byte[GuardDigits + 2];
        Split(value, GuardDigits, digits, out var exact);
        return exact;
    }

    // The fewest digits that say a positive number apart from every other
    // of double precision, with no zero before the first or after the
    // last; how many, and the power of ten that makes them the number
    // when a point is put before the first.
    private static int GetShortest(double value, Span<byte> digits, out int exponent)
    {
        // The platform's own shortest form, which is plain digits with a
        // point somewhere, or digits and an exponent.
        Span<byte> text = stackalloc byte[32];
        if (!value.TryFormat(text, out var written, "R", CultureInfo.InvariantCulture))
        {
            throw new InvalidOperationException("The shortest form of a number has no room in the bytes given for it.");
        }

        var count = 0;
        var beforePoint = -1;
        var power = 0;
        for (var index = 0; index < written; index++)
        {
            var character = text[index];
            if (character == '.')
            {
                beforePoint = count;
            }
            else if (character is (byte)'E' or (byte)'e')
            {
                power = ParseWhole(text[(index + 1)..written]);
                break;
            }
            else if (count > 0 || character != '0')
            {
                digits[count++] = character;
            }
            else if (beforePoint >= 0)
            {
                // A zero after the point and before the first digit.
                power--;
            }
        }

        // With no point, every digit stands before it; a zero passed
        // over before the point stood for no place.
        exponent = (beforePoint < 0 ? count : beforePoint) + power;
        while (count > 1 && digits[count - 1] == '0')
        {
            count--;
        }

        return count;
    }

    // The digits of a positive number written with so many after the
    // first, the last of them rounded; how many, and the power of ten
    // that makes them the number when a point is put before the first.
    private static int Split(double value, int precision, Span<byte> digits, out int exponent)
    {
        Span<char> format = stackalloc char[12];
        format[0] = 'E';
        precision.TryFormat(format[1..], out var formatted, default, CultureInfo.InvariantCulture);
        var room = precision + 16;
        Span<byte> text = room <= StackRoom ? stackalloc byte[StackRoom] : new byte[room];
        if (!value.TryFormat(text, out var written, format[..(formatted + 1)], CultureInfo.InvariantCulture))
        {
            throw new InvalidOperationException("The digits of a number have no room in the bytes given for them.");
        }

        text = text[..written];
        var mark = text.IndexOf((byte)'E');
        digits[0] = text[0];
        var count = 1;
        if (mark > 1)
        {
            text[2..mark].CopyTo(digits[1..]);
            count = mark - 1;
        }

        exponent = ParseWhole(text[(mark + 1)..]) + 1;
        return count;
    }

    // A whole number with a sign before it or none.
    private static int ParseWhole(ReadOnlySpan<byte> text)
    {
        var isNegative = text.Length > 0 && text[0] == '-';
        var number = 0;
        foreach (var character in text[(text.Length > 0 && text[0] is (byte)'-' or (byte)'+' ? 1 : 0)..])
        {
            number = (number * 10) + (character - '0');
        }

        return isNegative ? -number : number;
    }
}
