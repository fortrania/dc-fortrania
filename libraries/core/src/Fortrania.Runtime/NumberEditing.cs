// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.Buffers;
using System.Globalization;
using System.Text;

namespace Fortrania.Runtime;

/// <summary>
/// Turns numbers into the characters a format asks for, and back. A field
/// too narrow for its number is filled with asterisks, as the language has
/// it. Rounding is of the number's exact value, and a value exactly half
/// way goes to the even digit, as in the reference compiler's library.
/// </summary>
internal static partial class NumberEditing
{
    // More digits than any number of 64 bits has after its first, so that
    // asking for this many gives the exact value.
    private const int ExactDigits = 770;

    // The largest exponent a field read as a number may have, either way.
    private const int LargestExponent = 9999;

    private const byte Blank = (byte)' ';

    private static readonly SearchValues<char> MantissaCharacters = SearchValues.Create("+-.0123456789");

    /// <summary>Reads a field as an integer.</summary>
    /// <param name="field">The field's characters. A field of blanks is zero.</param>
    /// <param name="blanksAreZeros">Whether a blank after the field's first character that is none counts as a zero; otherwise blanks do not count.</param>
    /// <param name="value">The number.</param>
    /// <returns>Whether the field holds an integer that fits.</returns>
    public static bool TryInteger(ReadOnlySpan<byte> field, bool blanksAreZeros, out int value)
    {
        value = 0;
        var index = field.IndexOfAnyExcept(Blank);
        if (index < 0)
        {
            return true;
        }

        var isNegative = field[index] == '-';
        if (field[index] is (byte)'+' or (byte)'-')
        {
            index++;
        }

        // Kept below zero, where the most negative integer fits.
        long number = 0;
        var hasDigits = false;
        for (; index < field.Length; index++)
        {
            var character = field[index];
            if (character == Blank)
            {
                if (!blanksAreZeros)
                {
                    continue;
                }

                character = (byte)'0';
            }
            else if (character is < (byte)'0' or > (byte)'9')
            {
                return false;
            }

            hasDigits = true;
            number = (number * 10) - (character - '0');
            if (number < int.MinValue)
            {
                return false;
            }
        }

        if (!hasDigits || (!isNegative && number == int.MinValue))
        {
            return false;
        }

        value = (int)(isNegative ? number : -number);
        return true;
    }

    /// <summary>Reads a field as an integer of 64 bits.</summary>
    /// <param name="field">The field's characters. A field of blanks is zero.</param>
    /// <param name="blanksAreZeros">Whether a blank after the field's first character that is none counts as a zero; otherwise blanks do not count.</param>
    /// <param name="value">The number.</param>
    /// <returns>Whether the field holds an integer that fits.</returns>
    public static bool TryInteger8(ReadOnlySpan<byte> field, bool blanksAreZeros, out long value)
    {
        value = 0;
        var index = field.IndexOfAnyExcept(Blank);
        if (index < 0)
        {
            return true;
        }

        var isNegative = field[index] == '-';
        if (field[index] is (byte)'+' or (byte)'-')
        {
            index++;
        }

        // Kept below zero, where the most negative integer fits, and
        // wider, so that one too many digits is seen.
        Int128 number = 0;
        var hasDigits = false;
        for (; index < field.Length; index++)
        {
            var character = field[index];
            if (character == Blank)
            {
                if (!blanksAreZeros)
                {
                    continue;
                }

                character = (byte)'0';
            }
            else if (character is < (byte)'0' or > (byte)'9')
            {
                return false;
            }

            hasDigits = true;
            number = (number * 10) - (character - '0');
            if (number < long.MinValue)
            {
                return false;
            }
        }

        if (!hasDigits || (!isNegative && number == long.MinValue))
        {
            return false;
        }

        value = (long)(isNegative ? number : -number);
        return true;
    }

    /// <summary>Reads a field as a number, for <c>F</c>, <c>E</c>, <c>D</c> or <c>G</c>, as the reference compiler's library reads one.</summary>
    /// <param name="field">The field's characters. A field of blanks is zero.</param>
    /// <param name="decimals">Where the field has no point: how many of its last digits follow one.</param>
    /// <param name="scale">The scale factor in effect, which a field without an exponent is divided by ten to the power of.</param>
    /// <param name="blanksAreZeros">Whether a blank after the field's first character that is none counts as a zero; otherwise blanks do not count.</param>
    /// <param name="value">The number.</param>
    /// <returns>Whether the field holds a number.</returns>
    public static bool TryReal(ReadOnlySpan<byte> field, int decimals, int scale, bool blanksAreZeros, out double value)
    {
        value = 0;
        var index = field.IndexOfAnyExcept(Blank);
        if (index < 0)
        {
            return true;
        }

        var isNegative = field[index] == '-';
        if (field[index] is (byte)'+' or (byte)'-')
        {
            // A sign with nothing after it is zero, and not a negative one.
            if (field[++index..].IndexOfAnyExcept(Blank) < 0)
            {
                return true;
            }
        }

        // The digits and the point, then E and an exponent of at most
        // five digits, which is what is given to the conversion.
        var text = field.Length <= 256 ? stackalloc char[field.Length + 8] : new char[field.Length + 8];
        var length = 0;
        var hasPoint = false;
        for (; index < field.Length; index++)
        {
            var character = field[index];
            if (character == Blank)
            {
                if (blanksAreZeros)
                {
                    text[length++] = '0';
                }
            }
            else if (character is >= (byte)'0' and <= (byte)'9')
            {
                text[length++] = (char)character;
            }
            else if (character == '.' && !hasPoint)
            {
                hasPoint = true;
                text[length++] = '.';
            }
            else
            {
                break;
            }
        }

        // The exponent comes after a letter, or after a sign alone.
        // Blanks between the letter and what follows never count.
        long exponent = -scale;
        if (index < field.Length)
        {
            var letter = field[index] | 0x20;
            if (letter is 'e' or 'd' or 'q')
            {
                index++;
                var next = field[index..].IndexOfAnyExcept(Blank);
                index = next < 0 ? field.Length : index + next;
            }
            else if (field[index] is not ((byte)'+' or (byte)'-'))
            {
                return false;
            }

            var isSmall = index < field.Length && field[index] == '-';
            if (index < field.Length && field[index] is (byte)'+' or (byte)'-')
            {
                index++;
            }

            exponent = 0;
            var hasDigits = false;
            for (; index < field.Length; index++)
            {
                var character = field[index];
                if (character == Blank)
                {
                    if (!blanksAreZeros)
                    {
                        continue;
                    }

                    character = (byte)'0';
                }
                else if (character is < (byte)'0' or > (byte)'9')
                {
                    return false;
                }

                hasDigits = true;
                exponent = Math.Min((exponent * 10) + (character - '0'), LargestExponent + 1L + int.MaxValue);
            }

            if (!hasDigits)
            {
                return false;
            }

            exponent = isSmall ? -exponent : exponent;
        }

        if (!hasPoint)
        {
            exponent -= decimals;
        }

        // The reference compiler's library takes no exponent of more than
        // four digits, counted once the point is where the format has it.
        if (Math.Abs(exponent) > LargestExponent)
        {
            return false;
        }

        if (text[..length].IndexOfAnyExcept('.') >= 0)
        {
            text[length++] = 'E';
            exponent.TryFormat(text[length..], out var written, default, CultureInfo.InvariantCulture);
            if (!double.TryParse(text[..(length + written)], NumberStyles.Float, CultureInfo.InvariantCulture, out value))
            {
                return false;
            }
        }

        if (isNegative)
        {
            value = -value;
        }

        return true;
    }

    /// <summary>Reads a field as a logical value: its first letter decides, after blanks and an optional point.</summary>
    /// <param name="field">The field's characters.</param>
    /// <param name="value">The value.</param>
    /// <returns>Whether the field begins with <c>T</c> or <c>F</c>.</returns>
    public static bool TryLogical(ReadOnlySpan<byte> field, out bool value)
    {
        // Read where it lies: the first character that is no blank and
        // no point.
        var first = field.IndexOfAnyExcept(Blank, (byte)'.');
        var letter = first < 0 ? (byte)0 : field[first];
        value = letter is (byte)'T' or (byte)'t';
        return value || letter is (byte)'F' or (byte)'f';
    }
}
