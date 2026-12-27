// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Fortrania.Runtime;

/// <content>
/// A formatted <c>WRITE</c> to a unit written in sequence, as a value the
/// method that has the statement holds.
/// </content>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
sealed unsafe partial class FortranIOContext
{
    // What a statement writes its record in and follows its format by,
    // kept for the next. A statement that is left unfinished gives none
    // back, and what it had is then nobody's: there is nothing to set
    // right after it.
    private readonly Stack<byte[]> _spareLines = new();
    private readonly Stack<List<Frame>> _spareFrames = new();

    /// <summary>Begins a formatted <c>WRITE</c> to a unit written in sequence.</summary>
    /// <param name="programUnit">The program unit the statement is in.</param>
    /// <param name="unit">The unit number; 6 where the statement has an asterisk.</param>
    /// <param name="format">The format, parentheses included.</param>
    /// <returns>The statement, on which its items are written and which is then ended.</returns>
    /// <exception cref="ObjectDisposedException">The context has been disposed.</exception>
    public FormattedWriter BeginFormattedWrite(FortranProgramUnit programUnit, int unit, ReadOnlySpan<byte> format)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        SetCurrent(programUnit, unit);
        var connected = ConnectForFormattedWrite(programUnit, unit, out var status);

        // The format as it was read last is kept, since a statement is
        // mostly run again with the format it had. No statement changes
        // what is kept: each has its own place in it.
        if (_format is null || !format.SequenceEqual(_formatText))
        {
            _format = FormatParser.Parse(format);
            _formatText = format.ToArray();
            if (_format is not null)
            {
                _reversion = Math.Max(_format.FindLastIndex(item => item.Kind == FormatKind.Group), 0);
            }
        }

        if (_format is null && status == 0)
        {
            status = Fail(FormatError, "The format is not one this runtime can follow: " + Encoding.UTF8.GetString(format));
        }

        var frames = _spareFrames.Count > 0 ? _spareFrames.Pop() : [];
        if (_format is not null)
        {
            frames.Add(new Frame(_format, 1));
        }

        return new FormattedWriter(this, connected, status, frames, _reversion, _spareLines.Count > 0 ? _spareLines.Pop() : new byte[256]);
    }

    // The unit a formatted WRITE in sequence writes, connected as a
    // statement connects one no OPEN has; or why it cannot be written.
    // Nothing of a statement is kept here.
    private Unit? ConnectForFormattedWrite(FortranProgramUnit programUnit, int unit, out int status)
    {
        status = 0;
        var connected = Find(unit);
        if (connected is null)
        {
            if (_standard.Contains(unit))
            {
                connected = FindStandard(programUnit, unit);
            }
            else if (OpenImplicitly(programUnit, unit, isFormatted: true) is not 0 and var failed)
            {
                // A failure to open such a file is the statement's, with
                // the status the OPEN would have given.
                status = failed ?? Fail(NotConnected, $"Unit {unit} is not connected to a file.");
                return null;
            }
            else
            {
                connected = Find(unit);
            }
        }
        else if (!connected.IsFormatted)
        {
            status = Fail(OptionConflict, $"Unit {unit} is opened for unformatted transfer, and the statement has a format or is list-directed.");
        }
        else if (connected.IsDirect)
        {
            status = Fail(MissingOption, $"Unit {unit} is opened for direct access, and the statement names no record.");
        }

        if (status != 0 || connected is null)
        {
            return null;
        }

        if (connected.Standard == FortranStandardUnit.Input)
        {
            status = Fail(OptionConflict, "Unit 5 is the keyboard and cannot be written.");
            return null;
        }

        if (!connected.File.CanWrite)
        {
            status = Fail(NotPermitted, $"Unit {unit} is connected to a file that cannot be written.");
            return null;
        }

        return connected;
    }

    /// <summary>
    /// A formatted <c>WRITE</c> that has begun: its items are written on
    /// it, each as the format says, and it is then ended. The method that
    /// has the statement holds it, so that a statement begun while this
    /// one is not ended, by a function its list calls, has one of its own
    /// and changes nothing of this.
    /// </summary>
    /// <remarks>
    /// It is one statement's and is not to be copied: a copy would go on
    /// from where the statement was when it was made.
    /// </remarks>
    public ref struct FormattedWriter
    {
        private readonly FortranIOContext _io;
        private readonly Unit? _unit;
        private readonly List<Frame> _frames;
        private readonly int _reversion;
        private int _status;
        private bool _sawData;
        private int _scale;
        private bool _showsPlus;
        private bool _staysOnLine;
        private bool _keepsPlace;
        private byte[] _line;
        private int _lineLength;
        private int _column;

        internal FormattedWriter(FortranIOContext io, Unit? unit, int status, List<Frame> frames, int reversion, byte[] line)
        {
            _io = io;
            _unit = unit;
            _status = status;
            _frames = frames;
            _reversion = reversion;
            _line = line;
        }

        /// <summary>Writes a character value, as the next part of the format that takes a value says.</summary>
        /// <param name="text">The first byte of the value.</param>
        /// <param name="length">Its length; below one it is an empty value.</param>
        public void Write(byte* text, int length)
        {
            if (NextData() is { } item)
            {
                if (item.Kind is not (FormatKind.Text or FormatKind.General))
                {
                    Mismatch(item, "a character value");
                    return;
                }

                PutText(item, new ReadOnlySpan<byte>(text, Math.Max(length, 0)));
            }
        }

        /// <summary>Writes a whole number, as the next part of the format that takes a value says.</summary>
        /// <param name="value">The number.</param>
        public void Write(int value)
        {
            if (NextData() is { } item)
            {
                switch (item.Kind)
                {
                    case FormatKind.Integer:
                        PutInteger(value, item.Width, item.Digits);
                        break;
                    case FormatKind.General:
                        PutInteger(value, item.Width, -1);
                        break;
                    case FormatKind.Bits:
                        PutBits(item, (uint)value);
                        break;
                    case FormatKind.Text:
                        PutText(item, new ReadOnlySpan<byte>(&value, sizeof(int)));
                        break;
                    default:
                        Mismatch(item, "an integer");
                        break;
                }
            }
        }

        /// <inheritdoc cref="Write(int)"/>
        public void Write(long value)
        {
            if (NextData() is { } item)
            {
                switch (item.Kind)
                {
                    case FormatKind.Integer:
                        PutInteger(value, item.Width, item.Digits);
                        break;
                    case FormatKind.General:
                        PutInteger(value, item.Width, -1);
                        break;
                    case FormatKind.Bits:
                        PutBits(item, (ulong)value);
                        break;
                    case FormatKind.Text:
                        PutText(item, new ReadOnlySpan<byte>(&value, sizeof(long)));
                        break;
                    default:
                        Mismatch(item, "an integer");
                        break;
                }
            }
        }

        /// <summary>Writes a real number, as the next part of the format that takes a value says.</summary>
        /// <param name="value">The number.</param>
        public void Write(float value)
        {
            if (NextData() is { } item)
            {
                if (item.Kind == FormatKind.Text)
                {
                    PutText(item, new ReadOnlySpan<byte>(&value, sizeof(float)));
                }
                else if (item.Kind == FormatKind.Bits)
                {
                    PutBits(item, BitConverter.SingleToUInt32Bits(value));
                }
                else
                {
                    PutReal(item, value, isSingle: true);
                }
            }
        }

        /// <inheritdoc cref="Write(float)"/>
        public void Write(double value)
        {
            if (NextData() is { } item)
            {
                if (item.Kind == FormatKind.Text)
                {
                    PutText(item, new ReadOnlySpan<byte>(&value, sizeof(double)));
                }
                else if (item.Kind == FormatKind.Bits)
                {
                    PutBits(item, BitConverter.DoubleToUInt64Bits(value));
                }
                else
                {
                    PutReal(item, value, isSingle: false);
                }
            }
        }

        /// <summary>Writes a logical value, as the next part of the format that takes a value says.</summary>
        /// <param name="value">The value.</param>
        public void Write(bool value)
        {
            if (NextData() is { } item)
            {
                if (item.Kind is not (FormatKind.Logical or FormatKind.General))
                {
                    Mismatch(item, "a logical value");
                    return;
                }

                var room = Math.Max(item.Width, 1);
                Span<byte> field = room <= NumberEditing.StackRoom ? stackalloc byte[NumberEditing.StackRoom] : new byte[room];
                PutBytes(field[..NumberEditing.Logical(value, item.Width, field)]);
            }
        }

        /// <summary>Writes a complex number: its two parts, each as a real number is written.</summary>
        /// <param name="value">The number.</param>
        public void Write(FortranComplex value)
        {
            Write(value.Real);
            Write(value.Imaginary);
        }

        /// <inheritdoc cref="Write(FortranComplex)"/>
        public void Write(FortranDoubleComplex value)
        {
            Write(value.Real);
            Write(value.Imaginary);
        }

        /// <summary>Writes the elements of an array of character values, one after another.</summary>
        /// <param name="text">The first byte of the first element.</param>
        /// <param name="length">The length of an element.</param>
        /// <param name="count">How many elements.</param>
        public void Write(byte* text, int length, int count)
        {
            for (var index = 0; index < count; index++)
            {
                Write(text + ((long)index * length), length);
            }
        }

        /// <summary>Writes the elements of an array, one after another.</summary>
        /// <param name="values">The first element.</param>
        /// <param name="count">How many elements.</param>
        public void Write(int* values, int count)
        {
            for (var index = 0; index < count; index++)
            {
                Write(values[index]);
            }
        }

        /// <inheritdoc cref="Write(int*, int)"/>
        public void Write(long* values, int count)
        {
            for (var index = 0; index < count; index++)
            {
                Write(values[index]);
            }
        }

        /// <inheritdoc cref="Write(int*, int)"/>
        public void Write(float* values, int count)
        {
            for (var index = 0; index < count; index++)
            {
                Write(values[index]);
            }
        }

        /// <inheritdoc cref="Write(int*, int)"/>
        public void Write(double* values, int count)
        {
            for (var index = 0; index < count; index++)
            {
                Write(values[index]);
            }
        }

        /// <inheritdoc cref="Write(int*, int)"/>
        public void Write(FortranComplex* values, int count)
        {
            for (var index = 0; index < count; index++)
            {
                Write(values[index]);
            }
        }

        /// <inheritdoc cref="Write(int*, int)"/>
        public void Write(FortranDoubleComplex* values, int count)
        {
            for (var index = 0; index < count; index++)
            {
                Write(values[index]);
            }
        }

        /// <summary>Writes the elements of an array of logical values, one after another.</summary>
        /// <param name="values">The first element.</param>
        /// <param name="count">How many elements.</param>
        public void WriteLogicals(int* values, int count)
        {
            for (var index = 0; index < count; index++)
            {
                Write(values[index] != 0);
            }
        }

        /// <summary>
        /// Says whether the statement ends its record, as <c>ADVANCE=</c>
        /// says it: with <c>NO</c> the record is left open, and the next
        /// statement on the unit goes on in it.
        /// </summary>
        /// <param name="value">The word given: <c>YES</c> or <c>NO</c>, in either case, blanks after it or none.</param>
        /// <param name="length">The length of the word.</param>
        public void SetAdvance(byte* value, int length)
        {
            if (_status != 0)
            {
                return;
            }

            var word = new ReadOnlySpan<byte>(value, length).TrimEnd(Blank);
            if (Ascii.EqualsIgnoreCase(word, "NO"u8))
            {
                _staysOnLine = true;
                _keepsPlace = true;
            }
            else if (!Ascii.EqualsIgnoreCase(word, "YES"u8))
            {
                _status = _io.Fail(BadOption, "ADVANCE is YES or NO.");
            }
        }

        /// <summary>Ends the statement, which is when its last record goes to the file. Nothing of that record is written when an item failed.</summary>
        /// <returns>Zero, or what went wrong.</returns>
        public int End()
        {
            if (_frames.Count > 0)
            {
                Next(atEnd: true);
            }

            if (_status == 0)
            {
                // A statement that does not advance stops where its format
                // left it, which may be past what it wrote: the blanks
                // are the record's. The $ descriptor writes none.
                if (_keepsPlace && _column > _lineLength)
                {
                    Reserve(_column);
                    _line.AsSpan(_lineLength, _column - _lineLength).Fill(Blank);
                    _lineLength = _column;
                }

                WriteLine(endsLine: !_staysOnLine);
            }

            _frames.Clear();
            _io._spareFrames.Push(_frames);
            _io._spareLines.Push(_line);
            return _status;
        }

        private FormatItem? NextData()
        {
            if (_status != 0)
            {
                return null;
            }

            var item = Next(atEnd: false);
            if (item is null && _status == 0)
            {
                _status = _io.Fail(FormatError, "The format has nothing for an item of the list.");
            }

            return item;
        }

        private FormatItem? Next(bool atEnd)
        {
            while (_status == 0)
            {
                var frame = _frames[^1];
                if (frame.Index == frame.Items.Count)
                {
                    if (_frames.Count > 1)
                    {
                        if (--frame.Rounds > 0)
                        {
                            frame.Index = 0;
                        }
                        else
                        {
                            _frames.RemoveAt(_frames.Count - 1);
                        }

                        continue;
                    }

                    if (atEnd || !_sawData)
                    {
                        return null;
                    }

                    WriteLine(endsLine: true);
                    _sawData = false;
                    frame.Index = _reversion;
                    continue;
                }

                var item = frame.Items[frame.Index];
                switch (item.Kind)
                {
                    case FormatKind.Group:
                        frame.Index++;
                        _frames.Add(new Frame(item.Items, item.Repeat));
                        break;
                    case FormatKind.Colon:
                        if (atEnd)
                        {
                            return null;
                        }

                        frame.Index++;
                        break;
                    case FormatKind.Skip:
                        _column += item.Width;
                        frame.Index++;
                        break;
                    case FormatKind.Tab:
                        _column = item.Letter switch
                        {
                            (byte)'L' => Math.Max(_column - item.Width, 0),
                            (byte)'R' => _column + item.Width,
                            _ => item.Width - 1,
                        };
                        frame.Index++;
                        break;
                    case FormatKind.Sign:
                        _showsPlus = item.ShowsPlus;
                        frame.Index++;
                        break;
                    case FormatKind.Slash:
                        for (var count = 0; count < item.Repeat && _status == 0; count++)
                        {
                            WriteLine(endsLine: true);
                        }

                        frame.Index++;
                        break;
                    case FormatKind.Dollar:
                        _staysOnLine = true;
                        frame.Index++;
                        break;
                    case FormatKind.Scale:
                        _scale = item.Scale;
                        frame.Index++;
                        break;
                    case FormatKind.Blanks:
                        frame.Index++;
                        break;
                    case FormatKind.Literal:
                        PutBytes(item.Characters);
                        frame.Index++;
                        break;
                    default:
                        if (atEnd)
                        {
                            return null;
                        }

                        if (frame.Used == 0)
                        {
                            frame.Used = item.Repeat;
                        }

                        if (--frame.Used == 0)
                        {
                            frame.Index++;
                        }

                        _sawData = true;
                        return item;
                }
            }

            return null;
        }

        private void WriteLine(bool endsLine)
        {
            try
            {
                var unit = _unit!;
                if (endsLine)
                {
                    Reserve(_lineLength + _io._newLineBytes.Length);
                    _io._newLineBytes.CopyTo(_line, _lineLength);
                    _lineLength += _io._newLineBytes.Length;
                }

                unit.HasOpenRecord = !endsLine && (unit.HasOpenRecord || _lineLength > 0);
                unit.File.Write(unit.Position, _line.AsSpan(0, _lineLength));
                unit.Position += _lineLength;
                if (unit.CanSeek)
                {
                    unit.HasWritten = true;
                    unit.IsAtEnd = false;
                    unit.BufferCount = 0;
                    unit.BufferStart = -1;
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException or ObjectDisposedException)
            {
                _status = _io.Fail(ToStatus(exception), $"A record could not be written: {exception.Message}");
            }

            _lineLength = 0;
            _column = 0;
        }

        private void PutInteger(long value, int width, int least)
        {
            var room = NumberEditing.GetRoom(width, least);
            Span<byte> field = room <= NumberEditing.StackRoom ? stackalloc byte[NumberEditing.StackRoom] : new byte[room];
            PutBytes(field[..NumberEditing.Integer(value, width, least, _showsPlus, field)]);
        }

        private void PutReal(FormatItem item, double value, bool isSingle)
        {
            var room = NumberEditing.GetRoom(item.Width, item.Digits + Math.Max(item.ExponentDigits, 0));
            Span<byte> field = room <= NumberEditing.StackRoom ? stackalloc byte[NumberEditing.StackRoom] : new byte[room];
            switch (item.Kind)
            {
                case FormatKind.General when item.Width == 0:
                    PutBytes(field[..NumberEditing.General(value, 48, item.Digits >= 0 ? item.Digits : isSingle ? 9 : 17, isSingle ? 2 : 3, _scale, _showsPlus, field)].Trim(Blank));
                    break;
                case FormatKind.Fixed:
                    PutBytes(field[..NumberEditing.Fixed(value, item.Width, item.Digits, _scale, _showsPlus, field)]);
                    break;
                case FormatKind.Exponent:
                    PutBytes(field[..(item.IsEngineering
                        ? NumberEditing.Engineering(value, item.Width, item.Digits, item.ExponentDigits, _showsPlus, field)
                        : NumberEditing.Exponent(value, item.Width, item.Digits, item.ExponentDigits, item.Letter, item.IsScientific ? 1 : _scale, _showsPlus, field))]);
                    break;
                case FormatKind.General when item.Digits <= 0 && double.IsFinite(value):
                    _status = _io.Fail(FormatError, "G editing of a number needs a count of digits, and more than none.");
                    break;
                case FormatKind.General:
                    PutBytes(field[..NumberEditing.General(value, item.Width, item.Digits, item.ExponentDigits, _scale, _showsPlus, field)]);
                    break;
                default:
                    Mismatch(item, "a real number");
                    break;
            }
        }

        private void PutText(FormatItem item, scoped ReadOnlySpan<byte> text)
        {
            var width = item.Width < 0 || (item.Kind == FormatKind.General && item.Width == 0) ? text.Length : item.Width;
            if (width > text.Length)
            {
                _column += width - text.Length;
                PutBytes(text);
            }
            else
            {
                PutBytes(text[..width]);
            }
        }

        private void PutBits(FormatItem item, ulong bits)
        {
            if (item.Digits > item.Width && item.Width > 0)
            {
                _status = _io.Fail(FormatError, "A field of bits has fewer places than the digits it is to have at least.");
                return;
            }

            var shift = item.Letter switch
            {
                (byte)'Z' => 4,
                (byte)'O' => 3,
                _ => 1,
            };
            Span<byte> digits = stackalloc byte[64];
            var count = 0;
            for (var left = bits; left != 0; left >>= shift)
            {
                digits[^++count] = "0123456789ABCDEF"u8[(int)(left & ((1UL << shift) - 1))];
            }

            // Nothing is one digit, unless the item asks for none at least,
            // which leaves the field blank.
            var shown = Math.Max(count, item.Digits < 0 ? 1 : item.Digits);
            var width = item.Width > 0 ? item.Width : Math.Max(shown, 1);
            Span<byte> field = width <= 256 ? stackalloc byte[width] : new byte[width];
            if (shown > width)
            {
                field.Fill((byte)'*');
            }
            else
            {
                field[..(width - shown)].Fill(Blank);
                field.Slice(width - shown, shown - count).Fill((byte)'0');
                digits[^count..].CopyTo(field[(width - count)..]);
            }

            PutBytes(field);
        }

        private void PutBytes(scoped ReadOnlySpan<byte> bytes)
        {
            Reserve(_column + bytes.Length);
            if (_column > _lineLength)
            {
                _line.AsSpan(_lineLength, _column - _lineLength).Fill(Blank);
            }

            bytes.CopyTo(_line.AsSpan(_column));
            _column += bytes.Length;
            _lineLength = Math.Max(_lineLength, _column);
        }

        private void Reserve(int length)
        {
            if (length > _line.Length)
            {
                Array.Resize(ref _line, Math.Max(length, _line.Length * 2));
            }
        }

        private void Mismatch(FormatItem item, string given) =>
            _status = _io.Fail(FormatError, $"The format has {item.Kind} editing where the list has {given}.");
    }
}
