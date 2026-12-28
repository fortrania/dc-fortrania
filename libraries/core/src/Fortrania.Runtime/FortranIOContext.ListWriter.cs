// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;

namespace Fortrania.Runtime;

/// <content>
/// A list-directed <c>WRITE</c> or <c>PRINT</c> to a unit written in
/// sequence, as a value the method that has the statement holds.
/// </content>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
sealed unsafe partial class FortranIOContext
{
    /// <summary>Begins a list-directed <c>WRITE</c> or <c>PRINT</c> to a unit written in sequence.</summary>
    /// <param name="programUnit">The program unit the statement is in.</param>
    /// <param name="unit">The unit number; 6 where the statement has an asterisk.</param>
    /// <returns>The statement, on which its items are written and which is then ended.</returns>
    /// <exception cref="ObjectDisposedException">The context has been disposed.</exception>
    public ListWriter BeginListWrite(FortranProgramUnit programUnit, int unit)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        SetCurrent(programUnit, unit);
        var connected = ConnectForText(programUnit, unit, isWrite: true, out var status);
        return new ListWriter(this, connected, default, status, _spareLines.Count > 0 ? _spareLines.Pop() : new byte[256]);
    }

    /// <summary>Begins a list-directed <c>WRITE</c> to a character variable.</summary>
    /// <param name="text">The first byte of the character variable, array or substring written to.</param>
    /// <param name="length">The length of one record.</param>
    /// <param name="records">The number of records.</param>
    /// <returns>The statement, on which its items are written and which is then ended.</returns>
    /// <exception cref="ObjectDisposedException">The context has been disposed.</exception>
    public ListWriter BeginListWrite(byte* text, int length, int records)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        return new ListWriter(this, null, new InternalFile(text, length, records), 0, _spareLines.Count > 0 ? _spareLines.Pop() : new byte[256]);
    }

    /// <summary>
    /// A list-directed <c>WRITE</c> that has begun: its items are written
    /// on it, each in the field the language gives a value of its type,
    /// and it is then ended, which is when its record goes to the file.
    /// The method that has the statement holds it, so that a statement
    /// begun while this one is not ended, by a function its list calls,
    /// has one of its own and changes nothing of this.
    /// </summary>
    /// <remarks>
    /// It is one statement's and is not to be copied: a copy would go on
    /// from where the statement was when it was made.
    /// </remarks>
    public ref struct ListWriter
    {
        private readonly FortranIOContext _io;
        private readonly Unit? _unit;
        private InternalFile _internal;
        private int _status;
        private bool _wroteItem;
        private bool _wroteText;
        private byte[] _line;
        private int _lineLength;

        internal ListWriter(FortranIOContext io, Unit? unit, InternalFile target, int status, byte[] line)
        {
            _io = io;
            _unit = unit;
            _internal = target;
            _status = status;
            _line = line;
        }

        /// <summary>Writes a character value, as it is: after a blank where what was written before it was no text.</summary>
        /// <param name="text">The first byte of the value.</param>
        /// <param name="length">Its length; below one it is an empty value.</param>
        public void Write(byte* text, int length)
        {
            if (_status != 0)
            {
                return;
            }

            if (!_wroteItem || !_wroteText)
            {
                PutBytes(" "u8);
            }

            PutBytes(new ReadOnlySpan<byte>(text, Math.Max(length, 0)));
            _wroteItem = true;
            _wroteText = true;
        }

        /// <summary>Writes a whole number, in the field the language gives one.</summary>
        /// <param name="value">The number.</param>
        public void Write(int value)
        {
            Span<byte> field = stackalloc byte[11];
            PutNumber(field[..NumberEditing.Integer(value, 11, -1, showsPlus: false, field)]);
        }

        /// <inheritdoc cref="Write(int)"/>
        public void Write(long value)
        {
            // As wide as the reference compiler writes one: its nineteen
            // digits and a sign.
            Span<byte> field = stackalloc byte[20];
            PutNumber(field[..NumberEditing.Integer(value, 20, -1, showsPlus: false, field)]);
        }

        /// <summary>Writes a real number, in the field the language gives one.</summary>
        /// <param name="value">The number.</param>
        public void Write(float value)
        {
            Span<byte> field = stackalloc byte[64];
            PutNumber(field[..NumberEditing.ListDirected(value, 16, 9, 2, field)]);
        }

        /// <inheritdoc cref="Write(float)"/>
        public void Write(double value)
        {
            Span<byte> field = stackalloc byte[64];
            PutNumber(field[..NumberEditing.ListDirected(value, 25, 17, 3, field)]);
        }

        /// <summary>Writes a logical value: <c>T</c> or <c>F</c>.</summary>
        /// <param name="value">The value.</param>
        public void Write(bool value) => PutNumber(value ? "T"u8 : "F"u8);

        /// <summary>Writes a complex number: its two parts in parentheses, a comma between them.</summary>
        /// <param name="value">The number.</param>
        public void Write(FortranComplex value) => PutComplex(value.Real, value.Imaginary, 16, 9, 2);

        /// <inheritdoc cref="Write(FortranComplex)"/>
        public void Write(FortranDoubleComplex value) => PutComplex(value.Real, value.Imaginary, 25, 17, 3);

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

        /// <summary>Ends the statement, which is when its record goes to the file. Nothing is written when an item failed.</summary>
        /// <returns>Zero, or what went wrong.</returns>
        public int End()
        {
            FinishTransfer(_unit);
            if (_status == 0)
            {
                _status = _internal.IsSet
                    ? _internal.Write(_io, _line.AsSpan(0, _lineLength))
                    : _io.WriteLineInSequence(_unit!, ref _line, _lineLength, endsLine: true);
            }

            _io._spareLines.Push(_line);
            return _status;
        }

        // A value that is no text, in the field the list gives it: always
        // after a blank.
        private void PutNumber(scoped ReadOnlySpan<byte> field)
        {
            if (_status != 0)
            {
                return;
            }

            PutBytes(" "u8);
            PutBytes(field);
            _wroteItem = true;
            _wroteText = false;
        }

        private void PutComplex(double real, double imaginary, int width, int digits, int exponentDigits)
        {
            // Each part with room for a digit more than a number by itself
            // has, the parentheses and the comma.
            Span<byte> text = stackalloc byte[(2 * (width + digits + exponentDigits + 16)) + 3];
            var length = 0;
            text[length++] = (byte)'(';
            length += NumberEditing.ListDirectedPart(real, width, digits, exponentDigits, text[length..]);
            text[length++] = (byte)',';
            length += NumberEditing.ListDirectedPart(imaginary, width, digits, exponentDigits, text[length..]);
            text[length++] = (byte)')';

            var whole = (2 * width) + 3;
            Span<byte> field = stackalloc byte[Math.Max(whole, length)];
            field.Fill(Blank);
            text[..length].CopyTo(field[Math.Max(whole - length, 0)..]);
            PutNumber(field);
        }

        private void PutBytes(scoped ReadOnlySpan<byte> bytes)
        {
            if (_lineLength + bytes.Length > _line.Length)
            {
                Array.Resize(ref _line, Math.Max(_lineLength + bytes.Length, _line.Length * 2));
            }

            bytes.CopyTo(_line.AsSpan(_lineLength));
            _lineLength += bytes.Length;
        }
    }
}
