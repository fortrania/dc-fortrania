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
    public FormattedWriter BeginFormattedWrite(FortranProgramUnit programUnit, int unit, ReadOnlySpan<byte> format) =>
        BeginFormattedWrite(programUnit, unit, FindOrParse(format));

    /// <summary>Begins a formatted <c>WRITE</c> to a unit written in sequence.</summary>
    /// <param name="programUnit">The program unit the statement is in.</param>
    /// <param name="unit">The unit number; 6 where the statement has an asterisk.</param>
    /// <param name="format">The format, read already.</param>
    /// <returns>The statement, on which its items are written and which is then ended.</returns>
    /// <exception cref="ObjectDisposedException">The context has been disposed.</exception>
    public FormattedWriter BeginFormattedWrite(FortranProgramUnit programUnit, int unit, FortranFormatSpecification format)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        SetCurrent(programUnit, unit);
        var connected = ConnectForText(programUnit, unit, isWrite: true, out var status);

        var cursor = MakeCursor(format, ref status);
        FinishTransferWhereFailed(connected, status);
        return new FormattedWriter(this, connected, default, status, cursor, _spareLines.Count > 0 ? _spareLines.Pop() : new byte[256]);
    }

    /// <summary>Begins a formatted <c>WRITE</c> of the record a statement names by <c>REC</c>, of a unit opened for direct access.</summary>
    /// <param name="programUnit">The program unit the statement is in.</param>
    /// <param name="unit">The unit number.</param>
    /// <param name="format">The format, parentheses included.</param>
    /// <param name="record">The record number, counted from one.</param>
    /// <returns>The statement, on which its items are written and which is then ended.</returns>
    /// <exception cref="ObjectDisposedException">The context has been disposed.</exception>
    public FormattedWriter BeginFormattedWrite(FortranProgramUnit programUnit, int unit, ReadOnlySpan<byte> format, int record) =>
        BeginFormattedWrite(programUnit, unit, FindOrParse(format), record);

    /// <summary>Begins a formatted <c>WRITE</c> of the record a statement names by <c>REC</c>, of a unit opened for direct access.</summary>
    /// <param name="programUnit">The program unit the statement is in.</param>
    /// <param name="unit">The unit number.</param>
    /// <param name="format">The format, read already.</param>
    /// <param name="record">The record number, counted from one.</param>
    /// <returns>The statement, on which its items are written and which is then ended.</returns>
    /// <exception cref="ObjectDisposedException">The context has been disposed.</exception>
    public FormattedWriter BeginFormattedWrite(FortranProgramUnit programUnit, int unit, FortranFormatSpecification format, int record)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        SetCurrent(programUnit, unit, record);
        var connected = ConnectForDirectText(programUnit, unit, record, out var start, out var status);
        status = RequireWritable(connected, unit, status);
        var cursor = MakeCursor(format, ref status);
        var writer = new FormattedWriter(this, null, default, status, cursor, _spareLines.Count > 0 ? _spareLines.Pop() : new byte[256]);
        if (status == 0)
        {
            writer.SetRecords(new DirectRecords(connected!, start));
        }
        else
        {
            // What stops the statement after the unit was taken, a format
            // that cannot be followed, leaves it nothing to let go of
            // the unit by.
            FinishTransfer(connected);
        }

        return writer;
    }

    /// <summary>Begins a formatted <c>WRITE</c> to a character variable.</summary>
    /// <param name="text">The first byte of the character variable, array or substring written to.</param>
    /// <param name="length">The length of one record.</param>
    /// <param name="records">The number of records.</param>
    /// <param name="format">The format, parentheses included.</param>
    /// <returns>The statement, on which its items are written and which is then ended.</returns>
    /// <exception cref="ObjectDisposedException">The context has been disposed.</exception>
    public FormattedWriter BeginFormattedWrite(byte* text, int length, int records, ReadOnlySpan<byte> format) =>
        BeginFormattedWrite(text, length, records, FindOrParse(format));

    /// <summary>Begins a formatted <c>WRITE</c> to a character variable.</summary>
    /// <param name="text">The first byte of the character variable, array or substring written to.</param>
    /// <param name="length">The length of one record.</param>
    /// <param name="records">The number of records.</param>
    /// <param name="format">The format, read already.</param>
    /// <returns>The statement, on which its items are written and which is then ended.</returns>
    /// <exception cref="ObjectDisposedException">The context has been disposed.</exception>
    public FormattedWriter BeginFormattedWrite(byte* text, int length, int records, FortranFormatSpecification format)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        var status = 0;
        var cursor = MakeCursor(format, ref status);
        return new FormattedWriter(this, null, new InternalFile(text, length, records), status, cursor, _spareLines.Count > 0 ? _spareLines.Pop() : new byte[256]);
    }

    // Where a statement begins in its format. No statement changes a
    // format that is kept, and each has its own place in it.
    private FormatCursor MakeCursor(FortranFormatSpecification format, ref int status)
    {
        ArgumentNullException.ThrowIfNull(format);
        if (format.Items is null && status == 0)
        {
            status = Fail(FormatError, "The format is not one this runtime can follow: " + Encoding.UTF8.GetString(format.Text));
        }

        return new FormatCursor(_spareFrames.Count > 0 ? _spareFrames.Pop() : [], format.Items, format.Reversion);
    }

    // A format given as its text, read: the one kept that says the same,
    // or read now and kept in the place of the one kept longest. A format
    // the program puts together as it runs comes this way; one written
    // in the source is given read already.
    private FortranFormatSpecification FindOrParse(ReadOnlySpan<byte> format)
    {
        foreach (var kept in _formats)
        {
            if (kept is not null && format.SequenceEqual(kept.Text))
            {
                return kept;
            }
        }

        var parsed = FortranFormatSpecification.Parse(format);
        if (_formats.Length > 0)
        {
            _formats[_formatReplaced] = parsed;
            _formatReplaced = (_formatReplaced + 1) % _formats.Length;
        }

        return parsed;
    }

    // Writes what a statement has of a record to a unit written in
    // sequence, with the end of a line or, for a statement that does not
    // advance, without one; and gives what went wrong, or nothing.
    private int WriteLineInSequence(Unit unit, ref byte[] line, int length, bool endsLine)
    {
        try
        {
            if (endsLine)
            {
                if (length + _newLineBytes.Length > line.Length)
                {
                    Array.Resize(ref line, Math.Max(length + _newLineBytes.Length, line.Length * 2));
                }

                _newLineBytes.CopyTo(line, length);
                length += _newLineBytes.Length;
            }

            unit.HasOpenRecord = !endsLine && (unit.HasOpenRecord || length > 0);
            unit.File.Write(unit.Position, line.AsSpan(0, length));
            unit.Position += length;
            if (unit.CanSeek)
            {
                // What was written is the end of the file from here on,
                // and what was read ahead of it is the file's no longer.
                unit.HasWritten = true;
                unit.IsAtEnd = false;
                unit.BufferCount = 0;
                unit.BufferStart = -1;
            }

            return 0;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException or ObjectDisposedException)
        {
            return Fail(ToStatus(exception), $"A record could not be written: {exception.Message}");
        }
    }

    // The unit a statement of text in sequence reads or writes, connected
    // as a statement connects one no OPEN has; or why it cannot be read or
    // written. Nothing of a statement is kept here.
    private Unit? ConnectForText(FortranProgramUnit programUnit, int unit, bool isWrite, out int status)
    {
        status = 0;
        var connected = Find(unit);
        if (connected is null)
        {
            if (_standard.Contains(unit))
            {
                connected = FindStandard(programUnit, unit, out status);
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

        if (connected is null && status == 0)
        {
            status = Fail(NotConnected, $"Unit {unit} is not connected to a file.");
        }

        if (status != 0 || connected is null)
        {
            return null;
        }

        if (!isWrite)
        {
            if (connected.StandardIO is FortranStandardIO.Output or FortranStandardIO.Error)
            {
                status = Fail(OptionConflict, $"Unit {unit} is the screen and cannot be read.");
                return null;
            }

            return StartTransfer(connected, unit, ref status);
        }

        if (connected.StandardIO == FortranStandardIO.Input)
        {
            status = Fail(OptionConflict, "Unit 5 is the keyboard and cannot be written.");
            return null;
        }

        if (!connected.File.CanWrite)
        {
            status = Fail(NotPermitted, $"Unit {unit} is connected to a file that cannot be written.");
            return null;
        }

        return StartTransfer(connected, unit, ref status);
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
        private InternalFile _internal;
        private DirectRecords _direct;
        private FormatCursor _cursor;
        private int _status;
        private int _scale;
        private bool _showsPlus;
        private bool _staysOnLine;
        private bool _keepsPlace;
        private byte[] _line;
        private int _lineLength;
        private int _column;

        internal FormattedWriter(FortranIOContext io, Unit? unit, InternalFile target, int status, FormatCursor cursor, byte[] line)
        {
            _io = io;
            _unit = unit;
            _internal = target;
            _status = status;
            _cursor = cursor;
            _line = line;
        }

        // The records the statement writes by number, where it names one.
        internal void SetRecords(DirectRecords records) => _direct = records;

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
            FinishTransfer(_unit ?? _direct.Unit);
            Next(atEnd: true);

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

            if (_cursor.Frames is { } frames)
            {
                frames.Clear();
                _io._spareFrames.Push(frames);
            }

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
                var item = _cursor.Next(atEnd, out var endsRecord);
                if (endsRecord)
                {
                    WriteLine(endsLine: true);
                    continue;
                }

                if (item is null)
                {
                    return null;
                }

                switch (item.Kind)
                {
                    case FormatKind.Skip:
                        _column += item.Width;
                        break;
                    case FormatKind.Tab:
                        _column = item.Letter switch
                        {
                            (byte)'L' => Math.Max(_column - item.Width, 0),
                            (byte)'R' => _column + item.Width,
                            _ => item.Width - 1,
                        };
                        break;
                    case FormatKind.Sign:
                        _showsPlus = item.ShowsPlus;
                        break;
                    case FormatKind.Slash:
                        for (var count = 0; count < item.Repeat && _status == 0; count++)
                        {
                            WriteLine(endsLine: true);
                        }

                        break;
                    case FormatKind.Dollar:
                        _staysOnLine = true;
                        break;
                    case FormatKind.Scale:
                        _scale = item.Scale;
                        break;
                    case FormatKind.Blanks:
                        break;
                    case FormatKind.Literal:
                        PutBytes(item.Characters);
                        break;
                    default:
                        return item;
                }
            }

            return null;
        }

        private void WriteLine(bool endsLine)
        {
            // A character variable takes the record whole, whether the
            // statement would have ended a line or not.
            var failed = _internal.IsSet
                ? _internal.Write(_io, _line.AsSpan(0, _lineLength))
                : _direct.IsSet
                    ? _direct.Write(_io, ref _line, _lineLength)
                    : _io.WriteLineInSequence(_unit!, ref _line, _lineLength, endsLine);
            if (failed != 0)
            {
                _status = failed;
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
