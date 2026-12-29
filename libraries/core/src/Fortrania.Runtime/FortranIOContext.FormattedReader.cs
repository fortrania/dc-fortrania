// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.IO;

namespace Fortrania.Runtime;

/// <content>
/// A formatted <c>READ</c> from a unit read in sequence, as a value the
/// method that has the statement holds.
/// </content>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
sealed unsafe partial class FortranIOContext
{
    /// <summary>Begins a formatted <c>READ</c> from a unit read in sequence, which reads its first record.</summary>
    /// <param name="programUnit">The program unit the statement is in.</param>
    /// <param name="unit">The unit number; 5 where the statement has an asterisk.</param>
    /// <param name="format">The format, parentheses included.</param>
    /// <returns>The statement, on which its items are read and which is then ended.</returns>
    /// <exception cref="ObjectDisposedException">The context has been disposed.</exception>
    public FormattedReader BeginFormattedRead(FortranProgramUnit programUnit, int unit, ReadOnlySpan<byte> format) =>
        BeginFormattedRead(programUnit, unit, FindOrParse(format));

    /// <summary>Begins a formatted <c>READ</c> from a unit read in sequence, which reads its first record.</summary>
    /// <param name="programUnit">The program unit the statement is in.</param>
    /// <param name="unit">The unit number; 5 where the statement has an asterisk.</param>
    /// <param name="format">The format, read already.</param>
    /// <returns>The statement, on which its items are read and which is then ended.</returns>
    /// <exception cref="ObjectDisposedException">The context has been disposed.</exception>
    public FormattedReader BeginFormattedRead(FortranProgramUnit programUnit, int unit, FortranFormatSpecification format)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        SetCurrent(programUnit, unit);
        var connected = ConnectForText(programUnit, unit, isWrite: false, out var status);
        var cursor = MakeCursor(format, ref status);
        FinishTransferWhereFailed(connected, status);
        var reader = new FormattedReader(this, status == 0 ? connected : null, default, status, cursor, []);
        reader.ReadFirstRecord();
        return reader;
    }

    /// <summary>Begins a formatted <c>READ</c> of the record a statement names by <c>REC</c>, of a unit opened for direct access.</summary>
    /// <param name="programUnit">The program unit the statement is in.</param>
    /// <param name="unit">The unit number.</param>
    /// <param name="format">The format, parentheses included.</param>
    /// <param name="record">The record number, counted from one.</param>
    /// <returns>The statement, on which its items are read and which is then ended.</returns>
    /// <exception cref="ObjectDisposedException">The context has been disposed.</exception>
    public FormattedReader BeginFormattedRead(FortranProgramUnit programUnit, int unit, ReadOnlySpan<byte> format, int record) =>
        BeginFormattedRead(programUnit, unit, FindOrParse(format), record);

    /// <summary>Begins a formatted <c>READ</c> of the record a statement names by <c>REC</c>, of a unit opened for direct access.</summary>
    /// <param name="programUnit">The program unit the statement is in.</param>
    /// <param name="unit">The unit number.</param>
    /// <param name="format">The format, read already.</param>
    /// <param name="record">The record number, counted from one.</param>
    /// <returns>The statement, on which its items are read and which is then ended.</returns>
    /// <exception cref="ObjectDisposedException">The context has been disposed.</exception>
    public FormattedReader BeginFormattedRead(FortranProgramUnit programUnit, int unit, FortranFormatSpecification format, int record)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        SetCurrent(programUnit, unit, record);
        var connected = ConnectForDirectText(programUnit, unit, record, out var start, out var status);
        var cursor = MakeCursor(format, ref status);
        var reader = new FormattedReader(this, connected, default, status, cursor, status == 0 ? TakeRecord(connected!.RecordLength) : []);
        if (status == 0)
        {
            reader.SetRecords(new DirectRecords(connected!, start));
        }
        else
        {
            // A format that cannot be followed is found after the unit
            // was taken, and the statement has nothing to let go of it by.
            FinishTransfer(connected);
        }

        reader.ReadFirstRecord();
        return reader;
    }

    /// <summary>Begins a formatted <c>READ</c> from a character variable, which reads its first record.</summary>
    /// <param name="text">The first byte of the character variable, array or substring read from.</param>
    /// <param name="length">The length of one record.</param>
    /// <param name="records">The number of records.</param>
    /// <param name="format">The format, parentheses included.</param>
    /// <returns>The statement, on which its items are read and which is then ended.</returns>
    /// <exception cref="ObjectDisposedException">The context has been disposed.</exception>
    public FormattedReader BeginFormattedRead(byte* text, int length, int records, ReadOnlySpan<byte> format) =>
        BeginFormattedRead(text, length, records, FindOrParse(format));

    /// <summary>Begins a formatted <c>READ</c> from a character variable, which reads its first record.</summary>
    /// <param name="text">The first byte of the character variable, array or substring read from.</param>
    /// <param name="length">The length of one record.</param>
    /// <param name="records">The number of records.</param>
    /// <param name="format">The format, read already.</param>
    /// <returns>The statement, on which its items are read and which is then ended.</returns>
    /// <exception cref="ObjectDisposedException">The context has been disposed.</exception>
    public FormattedReader BeginFormattedRead(byte* text, int length, int records, FortranFormatSpecification format)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        var status = 0;
        var cursor = MakeCursor(format, ref status);
        var target = new InternalFile(text, length, records);
        var reader = new FormattedReader(this, null, target, status, cursor, TakeRecord(target.RecordLength));
        reader.ReadFirstRecord();
        return reader;
    }

    // Memory for a record of a character variable, which a statement
    // reads a copy of: kept for the next statement where it is long enough.
    private byte[] TakeRecord(int length)
    {
        var spare = _spareLines.Count > 0 ? _spareLines.Pop() : new byte[256];
        return spare.Length >= length ? spare : new byte[length];
    }

    // Reads the next record of a unit read in sequence, for the statement
    // to hold; and gives what went wrong, or nothing.
    private int ReadRecordInSequence(Unit unit, ref byte[] input, ref int start, ref int length)
    {
        if (unit.CanSeek && unit.IsAtEnd)
        {
            return Fail(PastEndOfFile, $"Unit {unit.Number} was read again after its end was reached.");
        }

        try
        {
            if (!unit.CanSeek)
            {
                if (!ReadLineInSequence(unit))
                {
                    return Fail(EndOfFile, unit.StandardIO == FortranStandardIO.Input ? "The keyboard's input has ended." : $"Unit {unit.Number} has no more records.");
                }
            }
            else if (unit.HasWritten || !ReadLine(unit))
            {
                unit.IsAtEnd = true;
                return Fail(EndOfFile, $"Unit {unit.Number} has no more records.");
            }

            (input, start, length) = (_input, _inputStart, _inputLength);
            return 0;
        }
        catch (IOException exception)
        {
            return Fail(SystemFailure, $"Unit {unit.Number} could not be read: {exception.Message}");
        }
    }

    /// <summary>
    /// A formatted <c>READ</c> that has begun: its items are read on it,
    /// each as the format says, and it is then ended. The method that has
    /// the statement holds it, so that a statement begun while this one is
    /// not ended, by a function its list calls, has one of its own and
    /// changes nothing of this.
    /// </summary>
    /// <remarks>
    /// It is one statement's and is not to be copied: a copy would go on
    /// from where the statement was when it was made.
    /// </remarks>
    public ref struct FormattedReader
    {
        private readonly FortranIOContext _io;
        private readonly Unit? _unit;
        private InternalFile _internal;
        private DirectRecords _direct;
        private FormatCursor _cursor;
        private int _status;
        private int _scale;
        private bool _blanksAreZeros;
        private byte[] _input;
        private int _inputStart;
        private int _inputLength;
        private int _column;

        internal FormattedReader(FortranIOContext io, Unit? unit, InternalFile target, int status, FormatCursor cursor, byte[] input)
        {
            _io = io;
            _unit = unit;
            _internal = target;
            _status = status;
            _cursor = cursor;
            _blanksAreZeros = unit is { BlanksAreZeros: true };
            _input = input;
        }

        /// <summary>Reads a character value, as the next part of the format that takes a value says.</summary>
        /// <param name="text">The first byte of the variable read into.</param>
        /// <param name="length">Its length.</param>
        public void Read(byte* text, int length)
        {
            if (NextData() is { } item)
            {
                if (item.Kind is not (FormatKind.Text or FormatKind.General))
                {
                    Mismatch(item, "a character value");
                    return;
                }

                // A field wider than the value gives its last characters, and
                // a narrower one is followed by blanks.
                var target = new Span<byte>(text, Math.Max(length, 0));
                var field = Field(item.Width < 0 ? target.Length : item.Width);
                if (field.Length > target.Length)
                {
                    field = field[(field.Length - target.Length)..];
                }

                field.CopyTo(target);
                target[field.Length..].Fill(Blank);
            }
        }

        /// <summary>Reads a whole number, as the next part of the format that takes a value says.</summary>
        /// <param name="value">Where to store the number.</param>
        public void Read(int* value)
        {
            if (NextData() is { } item)
            {
                if (item.Kind == FormatKind.Bits)
                {
                    if (TryReadBits(item, 32, out var bits))
                    {
                        *value = (int)(uint)bits;
                    }
                }
                else if (item.Kind is not (FormatKind.Integer or FormatKind.General))
                {
                    Mismatch(item, "an integer");
                }
                else if (NumberEditing.TryInteger(Field(item.Width), _blanksAreZeros, out var number))
                {
                    *value = number;
                }
                else
                {
                    _status = _io.Fail(BadValue, "A field read as an integer does not hold one.");
                }
            }
        }

        /// <inheritdoc cref="Read(int*)"/>
        public void Read(long* value)
        {
            if (NextData() is { } item)
            {
                if (item.Kind == FormatKind.Bits)
                {
                    if (TryReadBits(item, 64, out var bits))
                    {
                        *value = (long)bits;
                    }
                }
                else if (item.Kind is not (FormatKind.Integer or FormatKind.General))
                {
                    Mismatch(item, "an integer");
                }
                else if (NumberEditing.TryInteger8(Field(item.Width), _blanksAreZeros, out var number))
                {
                    *value = number;
                }
                else
                {
                    _status = _io.Fail(BadValue, "A field read as an integer does not hold one.");
                }
            }
        }

        /// <summary>Reads a real number, as the next part of the format that takes a value says.</summary>
        /// <param name="value">Where to store the number.</param>
        public void Read(float* value)
        {
            double number;
            if (GetReal(&number))
            {
                *value = (float)number;
            }
        }

        /// <inheritdoc cref="Read(float*)"/>
        public void Read(double* value)
        {
            double number;
            if (GetReal(&number))
            {
                *value = number;
            }
        }

        /// <summary>Reads a logical value, as the next part of the format that takes a value says.</summary>
        /// <param name="value">Where to store it: one for true and nothing for false.</param>
        public void ReadLogical(int* value)
        {
            if (NextData() is { } item)
            {
                if (item.Kind is not (FormatKind.Logical or FormatKind.General))
                {
                    Mismatch(item, "a logical value");
                }
                else if (NumberEditing.TryLogical(Field(item.Width), out var answer))
                {
                    *value = answer ? 1 : 0;
                }
                else
                {
                    _status = _io.Fail(BadValue, "A field read as a logical value does not hold one.");
                }
            }
        }

        /// <summary>Reads a complex number: its two parts, each as a real number is read.</summary>
        /// <param name="value">Where to store the number.</param>
        public void Read(FortranComplex* value) => Read((float*)value, 2);

        /// <inheritdoc cref="Read(FortranComplex*)"/>
        public void Read(FortranDoubleComplex* value) => Read((double*)value, 2);

        /// <summary>Reads the elements of an array of character values, one after another.</summary>
        /// <param name="text">The first byte of the first element.</param>
        /// <param name="length">The length of an element.</param>
        /// <param name="count">How many elements.</param>
        public void Read(byte* text, int length, int count)
        {
            for (var index = 0; index < count; index++)
            {
                Read(text + ((long)index * length), length);
            }
        }

        /// <summary>Reads the elements of an array, one after another.</summary>
        /// <param name="values">The first element.</param>
        /// <param name="count">How many elements.</param>
        public void Read(int* values, int count)
        {
            for (var index = 0; index < count; index++)
            {
                Read(values + index);
            }
        }

        /// <inheritdoc cref="Read(int*, int)"/>
        public void Read(long* values, int count)
        {
            for (var index = 0; index < count; index++)
            {
                Read(values + index);
            }
        }

        /// <inheritdoc cref="Read(int*, int)"/>
        public void Read(float* values, int count)
        {
            for (var index = 0; index < count; index++)
            {
                Read(values + index);
            }
        }

        /// <inheritdoc cref="Read(int*, int)"/>
        public void Read(double* values, int count)
        {
            for (var index = 0; index < count; index++)
            {
                Read(values + index);
            }
        }

        /// <inheritdoc cref="Read(int*, int)"/>
        public void Read(FortranComplex* values, int count) => Read((float*)values, 2 * count);

        /// <inheritdoc cref="Read(int*, int)"/>
        public void Read(FortranDoubleComplex* values, int count) => Read((double*)values, 2 * count);

        /// <summary>Reads the elements of an array of logical values, one after another.</summary>
        /// <param name="values">The first element.</param>
        /// <param name="count">How many elements.</param>
        public void ReadLogicals(int* values, int count)
        {
            for (var index = 0; index < count; index++)
            {
                ReadLogical(values + index);
            }
        }

        /// <summary>Ends the statement. What the format still has before its next part that takes a value is done all the same.</summary>
        /// <returns>Zero, minus one at the end of the file, or what went wrong.</returns>
        public int End()
        {
            FinishTransfer(_unit ?? _direct.Unit);
            Next(atEnd: true);
            if (_internal.IsSet || _direct.IsSet)
            {
                _io._spareLines.Push(_input);
            }

            if (_cursor.Frames is { } frames)
            {
                frames.Clear();
                _io._spareFrames.Push(frames);
            }

            return _status;
        }

        // The records the statement reads by number, where it names one.
        internal void SetRecords(DirectRecords records) => _direct = records;

        // The first record, which the statement reads as it begins.
        internal void ReadFirstRecord()
        {
            if (_status == 0)
            {
                NextRecord();
            }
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
                    NextRecord();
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
                    case FormatKind.Slash:
                        for (var count = 0; count < item.Repeat && _status == 0; count++)
                        {
                            NextRecord();
                        }

                        break;
                    case FormatKind.Scale:
                        _scale = item.Scale;
                        break;
                    case FormatKind.Blanks:
                        _blanksAreZeros = item.BlanksAreZeros;
                        break;
                    case FormatKind.Sign or FormatKind.Dollar:
                        break;
                    case FormatKind.Literal:
                        _status = _io.Fail(FormatError, "A format with a character constant cannot be read by.");
                        return null;
                    default:
                        return item;
                }
            }

            return null;
        }

        private void NextRecord()
        {
            _column = 0;

            // A record of a character variable is read as a copy, in
            // memory the statement has for it; one of a unit is the unit's.
            var failed = _internal.IsSet
                ? _internal.Read(_io, _input, out _inputLength)
                : _direct.IsSet
                    ? _direct.Read(_io, _input, out _inputLength)
                    : _io.ReadRecordInSequence(_unit!, ref _input, ref _inputStart, ref _inputLength);
            if (failed != 0)
            {
                _status = failed;
            }
        }

        // The next field of the record: as much of it as the record has.
        private ReadOnlySpan<byte> Field(int width)
        {
            var available = Math.Clamp(_inputLength - _column, 0, width);
            var field = _input.AsSpan(_inputStart + Math.Min(_column, _inputLength), available);
            _column += width;
            return field;
        }

        private bool GetReal(double* value)
        {
            if (NextData() is not { } item)
            {
                return false;
            }

            if (item.Kind is not (FormatKind.Fixed or FormatKind.Exponent or FormatKind.General))
            {
                Mismatch(item, "a real number");
                return false;
            }

            if (!NumberEditing.TryReal(Field(item.Width), item.Digits, _scale, _blanksAreZeros, out *value))
            {
                _status = _io.Fail(BadValue, "A field read as a number does not hold one.");
                return false;
            }

            return true;
        }

        private bool TryReadBits(FormatItem item, int size, out ulong bits)
        {
            bits = 0;
            var shift = item.Letter switch
            {
                (byte)'Z' => 4,
                (byte)'O' => 3,
                _ => 1,
            };
            foreach (var character in Field(item.Width))
            {
                var digit = character switch
                {
                    >= (byte)'0' and <= (byte)'9' => character - '0',
                    >= (byte)'A' and <= (byte)'F' => character - 'A' + 10,
                    >= (byte)'a' and <= (byte)'f' => character - 'a' + 10,
                    Blank when _blanksAreZeros => 0,
                    Blank => -1,
                    _ => int.MaxValue,
                };
                if (digit < 0)
                {
                    continue;
                }

                // A digit the base has not, or one more than the number has
                // room for.
                if (digit >= 1 << shift || bits >> (size - shift) != 0)
                {
                    _status = _io.Fail(BadValue, "A field read as bits does not hold a number of them that fits.");
                    return false;
                }

                bits = (bits << shift) | (uint)digit;
            }

            return true;
        }

        private void Mismatch(FormatItem item, string given) =>
            _status = _io.Fail(FormatError, $"The format has {item.Kind} editing where the list has {given}.");
    }
}
