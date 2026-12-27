// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.Collections.Generic;

namespace Fortrania.Runtime;

/// <summary>
/// Reads a format, the character value that says how a list of items is
/// laid out in records, into its items.
/// </summary>
internal ref struct FormatParser
{
    private readonly ReadOnlySpan<byte> _text;
    private int _position;

    private FormatParser(ReadOnlySpan<byte> text)
    {
        _text = text;
        _position = 0;
    }

    /// <summary>Reads a format.</summary>
    /// <param name="format">The format, parentheses included. What follows the closing one is not looked at.</param>
    /// <returns>Its items, or <see langword="null"/> where it is not a format this runtime reads.</returns>
    public static List<FormatItem>? Parse(ReadOnlySpan<byte> format)
    {
        var parser = new FormatParser(format);
        return parser.Peek() == '(' && parser.TryGroup(out var items) ? items : null;
    }

    // The next character that is not a blank, in upper case; zero at the
    // end. Blanks mean nothing in a format outside a character constant.
    private byte Peek()
    {
        while (_position < _text.Length && _text[_position] == ' ')
        {
            _position++;
        }

        if (_position >= _text.Length)
        {
            return 0;
        }

        var character = _text[_position];
        return character is >= (byte)'a' and <= (byte)'z' ? (byte)(character - 32) : character;
    }

    private bool TryNumber(out int number)
    {
        number = 0;
        var any = false;
        while (Peek() is >= (byte)'0' and <= (byte)'9' && number < 100_000_000)
        {
            number = (number * 10) + (_text[_position++] - '0');
            any = true;
        }

        return any;
    }

    // A list of items in parentheses; the opening one is next.
    private bool TryGroup(out List<FormatItem> items)
    {
        items = [];
        _position++;

        while (true)
        {
            switch (Peek())
            {
                case 0:
                    return false;
                case (byte)')':
                    _position++;
                    return true;
                case (byte)',':
                    _position++;
                    continue;
            }

            if (!TryItem(items))
            {
                return false;
            }
        }
    }

    private bool TryItem(List<FormatItem> items)
    {
        var negative = false;
        if (Peek() is (byte)'-' or (byte)'+')
        {
            negative = _text[_position++] == '-';
            if (!TryNumber(out var scale) || Peek() != 'P')
            {
                return false;
            }

            _position++;
            items.Add(new FormatItem { Kind = FormatKind.Scale, Scale = negative ? -scale : scale });
            return true;
        }

        // A group repeated without limit, of Fortran 2008: as often as
        // the list has items for it. One that takes no item would never
        // end, so it is no format.
        if (Peek() == '*')
        {
            _position++;
            if (Peek() != '(' || !TryGroup(out var unlimited) || !TakesData(unlimited))
            {
                return false;
            }

            items.Add(new FormatItem { Kind = FormatKind.Group, Repeat = int.MaxValue, Items = unlimited });
            return true;
        }

        var counted = TryNumber(out var count);
        var letter = Peek();
        if (letter == 0)
        {
            return false;
        }

        _position++;
        switch (letter)
        {
            case (byte)'(':
                _position--;
                if (!TryGroup(out var inner))
                {
                    return false;
                }

                items.Add(new FormatItem { Kind = FormatKind.Group, Repeat = counted ? count : 1, Items = inner });
                return true;

            case (byte)'P' when counted:
                items.Add(new FormatItem { Kind = FormatKind.Scale, Scale = count });
                return true;

            case (byte)'X':
                items.Add(new FormatItem { Kind = FormatKind.Skip, Width = counted ? count : 1 });
                return true;

            case (byte)'/':
                items.Add(new FormatItem { Kind = FormatKind.Slash, Repeat = counted ? count : 1 });
                return true;

            // BN and BZ: how a blank in a number read counts from here on.
            case (byte)'B' when !counted && Peek() is (byte)'N' or (byte)'Z':
                items.Add(new FormatItem { Kind = FormatKind.Blanks, BlanksAreZeros = _text[_position++] is (byte)'Z' or (byte)'z' });
                return true;

            // T and a column, TL and TR and a count of columns. The letter
            // kept is T, L or R.
            case (byte)'T' when !counted:
                var tab = Peek() is (byte)'L' or (byte)'R' ? _text[_position++] : (byte)'T';
                if (!TryNumber(out var columns) || columns == 0)
                {
                    return false;
                }

                items.Add(new FormatItem { Kind = FormatKind.Tab, Width = columns, Letter = (byte)(tab & ~0x20) });
                return true;

            // S, SP and SS.
            case (byte)'S' when !counted:
                var showsPlus = Peek() == 'P';
                if (Peek() is (byte)'P' or (byte)'S')
                {
                    _position++;
                }

                items.Add(new FormatItem { Kind = FormatKind.Sign, ShowsPlus = showsPlus });
                return true;

            case (byte)':' when !counted:
                items.Add(new FormatItem { Kind = FormatKind.Colon });
                return true;

            case (byte)'$' when !counted:
                items.Add(new FormatItem { Kind = FormatKind.Dollar });
                return true;

            // Text between two apostrophes, or between two quotation
            // marks, which FORTRAN 77 has not and every compiler takes.
            case (byte)'\'' or (byte)'"' when !counted:
                return TryLiteral(items, letter);

            // A count and an H: so many characters follow and are written
            // as they stand, blanks and apostrophes among them.
            case (byte)'H' when counted:
                if (count == 0 || _position + count > _text.Length)
                {
                    return false;
                }

                items.Add(new FormatItem { Kind = FormatKind.Literal, Characters = _text.Slice(_position, count).ToArray() });
                _position += count;
                return true;

            case (byte)'A':
                items.Add(new FormatItem { Kind = FormatKind.Text, Repeat = counted ? count : 1, Width = TryNumber(out var width) ? width : -1 });
                return true;

            // An L with no width is no standard's, and is in programs all
            // the same: it is one column, as the reference compiler takes it.
            case (byte)'L':
                if (!TryNumber(out var logicalWidth))
                {
                    logicalWidth = 1;
                }

                items.Add(new FormatItem { Kind = FormatKind.Logical, Repeat = counted ? count : 1, Width = logicalWidth });
                return true;

            case (byte)'I':
                if (!TryNumber(out var integerWidth))
                {
                    return false;
                }

                var least = -1;
                if (Peek() == '.')
                {
                    _position++;
                    if (!TryNumber(out least))
                    {
                        return false;
                    }
                }

                items.Add(new FormatItem { Kind = FormatKind.Integer, Repeat = counted ? count : 1, Width = integerWidth, Digits = least });
                return true;

            // The bits of a number, of Fortran 90: B after BN and BZ were
            // looked for above. A width of nothing is as wide as the
            // digits are.
            case (byte)'B' or (byte)'O' or (byte)'Z':
                if (!TryNumber(out var bitsWidth))
                {
                    return false;
                }

                var fewest = -1;
                if (Peek() == '.')
                {
                    _position++;
                    if (!TryNumber(out fewest))
                    {
                        return false;
                    }
                }

                items.Add(new FormatItem { Kind = FormatKind.Bits, Repeat = counted ? count : 1, Width = bitsWidth, Digits = fewest, Letter = letter });
                return true;

            case (byte)'F' or (byte)'E' or (byte)'D':
                return TryReal(items, letter, counted ? count : 1);

            // The digits may be left out where no number is written with
            // it. A width of nothing, of Fortran 2008, is as wide as what
            // is written, whatever its type.
            case (byte)'G':
                return TryGeneral(items, counted ? count : 1);

            default:
                return false;
        }
    }

    private static bool TakesData(List<FormatItem> items) =>
        items.Exists(item => item.Kind switch
        {
            FormatKind.Group => TakesData(item.Items),
            FormatKind.Text or FormatKind.Integer or FormatKind.Fixed or FormatKind.Exponent or FormatKind.General or FormatKind.Logical or FormatKind.Bits => true,
            _ => false,
        });

    private bool TryGeneral(List<FormatItem> items, int repeat)
    {
        if (!TryNumber(out var width))
        {
            return false;
        }

        var digits = -1;
        var exponent = -1;
        if (Peek() == '.')
        {
            // The digits of an exponent are not given with a width of
            // nothing.
            _position++;
            if (!TryNumber(out digits) || (Peek() == 'E' && (width == 0 || !TryExponentDigits(out exponent))))
            {
                return false;
            }
        }

        items.Add(new FormatItem { Kind = FormatKind.General, Repeat = repeat, Width = width, Digits = digits, ExponentDigits = exponent, Letter = (byte)'E' });
        return true;
    }

    // The count of digits an exponent is written with; its E is next.
    private bool TryExponentDigits(out int digits)
    {
        _position++;
        return TryNumber(out digits) && digits != 0;
    }

    private bool TryReal(List<FormatItem> items, byte letter, int repeat)
    {
        // ES of Fortran 90 is E with one digit before the point, and EN
        // E with an exponent that is a multiple of three.
        var isScientific = letter == 'E' && Peek() == 'S';
        var isEngineering = letter == 'E' && Peek() == 'N';
        if (isScientific || isEngineering)
        {
            _position++;
        }

        if (!TryNumber(out var width) || Peek() != '.')
        {
            return false;
        }

        _position++;
        if (!TryNumber(out var digits))
        {
            return false;
        }

        var exponent = -1;
        if (letter == 'E' && Peek() == 'E' && !TryExponentDigits(out exponent))
        {
            return false;
        }

        items.Add(new FormatItem
        {
            Kind = letter == 'F' ? FormatKind.Fixed : FormatKind.Exponent,
            Repeat = repeat,
            Width = width,
            Digits = digits,
            ExponentDigits = exponent,
            Letter = letter,
            IsScientific = isScientific,
            IsEngineering = isEngineering,
        });
        return true;
    }

    // A character constant; its opening apostrophe has been read. Two
    // apostrophes inside it stand for one.
    // The characters up to the mark that closes them. Two of the mark
    // stand for one.
    private bool TryLiteral(List<FormatItem> items, byte mark)
    {
        var characters = new List<byte>();
        while (_position < _text.Length)
        {
            var character = _text[_position++];
            if (character != mark)
            {
                characters.Add(character);
            }
            else if (_position < _text.Length && _text[_position] == mark)
            {
                characters.Add(character);
                _position++;
            }
            else
            {
                items.Add(new FormatItem { Kind = FormatKind.Literal, Characters = [.. characters] });
                return true;
            }
        }

        return false;
    }
}
