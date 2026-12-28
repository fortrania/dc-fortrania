// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.Globalization;
using System.Text;

namespace Fortrania.Runtime;

/// <content>
/// A list-directed <c>READ</c> from a unit read in sequence, as a value
/// the method that has the statement holds.
/// </content>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
sealed unsafe partial class FortranIOContext
{
    private const byte Tab = 9;

    /// <summary>Begins a list-directed <c>READ</c> from a unit read in sequence, which reads its first record.</summary>
    /// <param name="programUnit">The program unit the statement is in.</param>
    /// <param name="unit">The unit number; 5 where the statement has an asterisk.</param>
    /// <returns>The statement, on which its items are read and which is then ended.</returns>
    /// <exception cref="ObjectDisposedException">The context has been disposed.</exception>
    public ListReader BeginListRead(FortranProgramUnit programUnit, int unit)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        SetCurrent(programUnit, unit);
        var connected = ConnectForText(programUnit, unit, isWrite: false, out var status);
        FinishTransferWhereFailed(connected, status);
        var reader = new ListReader(this, status == 0 ? connected : null, default, status, _spareLines.Count > 0 ? _spareLines.Pop() : new byte[256], []);
        reader.ReadFirstRecord();
        return reader;
    }

    /// <summary>Begins a list-directed <c>READ</c> from a character variable, which reads its first record.</summary>
    /// <param name="text">The first byte of the character variable, array or substring read from.</param>
    /// <param name="length">The length of one record.</param>
    /// <param name="records">The number of records.</param>
    /// <returns>The statement, on which its items are read and which is then ended.</returns>
    /// <exception cref="ObjectDisposedException">The context has been disposed.</exception>
    public ListReader BeginListRead(byte* text, int length, int records)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        var target = new InternalFile(text, length, records);
        var reader = new ListReader(this, null, target, 0, _spareLines.Count > 0 ? _spareLines.Pop() : new byte[256], TakeRecord(target.RecordLength));
        reader.ReadFirstRecord();
        return reader;
    }

    /// <summary>
    /// A list-directed <c>READ</c> that has begun: its items are read on
    /// it, each from the next value of the record, values being set apart
    /// by blanks or commas, and it is then ended. The method that has the
    /// statement holds it, so that a statement begun while this one is not
    /// ended, by a function its list calls, has one of its own and changes
    /// nothing of this.
    /// </summary>
    /// <remarks>
    /// It is one statement's and is not to be copied: a copy would go on
    /// from where the statement was when it was made.
    /// </remarks>
    public ref struct ListReader
    {
        private readonly FortranIOContext _io;
        private readonly Unit? _unit;
        private InternalFile _internal;
        private int _status;
        private byte[] _input;
        private int _inputStart;
        private int _inputLength;
        private int _column;

        // The value last read: its characters, whether it stood in quotes,
        // whether it was no value at all, and how often it is still to be
        // given, since a value may be written once with a count before it.
        private byte[] _token;
        private int _tokenLength;
        private bool _tokenIsQuoted;

        // Whether the item being read is a complex one, which is written
        // in parentheses with a comma inside that ends no value, and
        // whether the value last read was written so.
        private bool _wantsComplex;
        private bool _tokenIsComplex;
        private bool _tokenIsNull;
        private int _tokenRepeats;

        // Whether a slash has ended the list: the items left keep their values.
        private bool _listEnded;

        internal ListReader(FortranIOContext io, Unit? unit, InternalFile target, int status, byte[] token, byte[] input)
        {
            _io = io;
            _unit = unit;
            _internal = target;
            _status = status;
            _token = token;
            _input = input;
        }

        private readonly byte Current => _input[_inputStart + _column];

        /// <summary>Reads a character value: the next value of the list, in quotes or not.</summary>
        /// <param name="text">The first byte of the variable read into.</param>
        /// <param name="length">Its length.</param>
        public void Read(byte* text, int length) => ReadValue(text, length);

        /// <summary>Reads a whole number: the next value of the list.</summary>
        /// <param name="value">Where to store the number.</param>
        public void Read(int* value) => ReadValue(value);

        /// <inheritdoc cref="Read(int*)"/>
        public void Read(long* value) => ReadValue(value);

        /// <summary>Reads a real number: the next value of the list.</summary>
        /// <param name="value">Where to store the number.</param>
        public void Read(float* value)
        {
            double number;
            if (ReadReal(&number))
            {
                *value = (float)number;
            }
        }

        /// <inheritdoc cref="Read(float*)"/>
        public void Read(double* value)
        {
            double number;
            if (ReadReal(&number))
            {
                *value = number;
            }
        }

        /// <summary>Reads a logical value: the next value of the list.</summary>
        /// <param name="value">Where to store it: one for true and nothing for false.</param>
        public void ReadLogical(int* value) => ReadLogicalValue(value);

        /// <summary>Reads a complex number: the next value of the list, its two parts in parentheses.</summary>
        /// <param name="value">Where to store the number.</param>
        public void Read(FortranComplex* value)
        {
            double real;
            double imaginary;
            if (ReadComplexValue(&real, &imaginary))
            {
                *value = new FortranComplex((float)real, (float)imaginary);
            }
        }

        /// <inheritdoc cref="Read(FortranComplex*)"/>
        public void Read(FortranDoubleComplex* value)
        {
            double real;
            double imaginary;
            if (ReadComplexValue(&real, &imaginary))
            {
                *value = new FortranDoubleComplex(real, imaginary);
            }
        }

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
        public void Read(FortranComplex* values, int count)
        {
            for (var index = 0; index < count; index++)
            {
                Read(values + index);
            }
        }

        /// <inheritdoc cref="Read(int*, int)"/>
        public void Read(FortranDoubleComplex* values, int count)
        {
            for (var index = 0; index < count; index++)
            {
                Read(values + index);
            }
        }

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

        /// <summary>Ends the statement.</summary>
        /// <returns>Zero, minus one at the end of the file, or what went wrong.</returns>
        public int End()
        {
            FinishTransfer(_unit);
            _io._spareLines.Push(_token);
            if (_internal.IsSet)
            {
                _io._spareLines.Push(_input);
            }

            return _status;
        }

        // The first record, which the statement reads as it begins.
        internal void ReadFirstRecord()
        {
            if (_status == 0)
            {
                NextRecord();
            }
        }

        private void NextRecord()
        {
            _column = 0;
            var failed = _internal.IsSet
                ? _internal.Read(_io, _input, out _inputLength)
                : _io.ReadRecordInSequence(_unit!, ref _input, ref _inputStart, ref _inputLength);
            if (failed != 0)
            {
                _status = failed;
            }
        }

        // Reads the next value of the list into the token. False where the
        // item is to keep the value it has, or the statement has failed.
        private bool NextValue()
        {
            if (_status != 0 || _listEnded)
            {
                return false;
            }

            if (_tokenRepeats > 0)
            {
                _tokenRepeats--;
                return !_tokenIsNull;
            }

            // Blanks and the ends of records lie between values.
            while (true)
            {
                while (_column < _inputLength && Current is Blank or Tab)
                {
                    _column++;
                }

                if (_column < _inputLength)
                {
                    break;
                }

                NextRecord();
                if (_status != 0)
                {
                    return false;
                }
            }

            _tokenLength = 0;
            _tokenIsQuoted = false;
            _tokenIsComplex = false;
            _tokenIsNull = false;

            if (Current == '/')
            {
                _listEnded = true;
                return false;
            }

            // A count and an asterisk before a value give it that many times.
            var start = _column;
            var count = 0;
            while (_column < _inputLength && Current is >= (byte)'0' and <= (byte)'9' && count < 100_000_000)
            {
                count = (count * 10) + (Current - '0');
                _column++;
            }

            if (_column > start && _column < _inputLength && Current == '*' && count > 0)
            {
                _column++;
                _tokenRepeats = count - 1;
            }
            else
            {
                _column = start;
            }

            if (_column >= _inputLength || Current is Blank or Tab or (byte)',' or (byte)'/')
            {
                // Nothing stands where a value would: two commas in a row, or
                // a count with nothing after it.
                _tokenIsNull = true;
            }
            else if (Current is (byte)'\'' or (byte)'"')
            {
                ReadQuoted(Current);
            }
            else if (_wantsComplex && Current == '(')
            {
                ReadParenthesized();
            }
            else
            {
                while (_column < _inputLength && Current is not (Blank or Tab or (byte)',' or (byte)'/'))
                {
                    Append(Current);
                    _column++;
                }
            }

            // One comma after a value belongs to it.
            while (_column < _inputLength && Current is Blank or Tab)
            {
                _column++;
            }

            if (_column < _inputLength && Current == ',')
            {
                _column++;
            }

            return _status == 0 && !_tokenIsNull;
        }

        // A value in apostrophes or quotation marks. Two of the mark stand for
        // one, and the value goes on into the next record where this one ends
        // before it does.
        private void ReadQuoted(byte mark)
        {
            _tokenIsQuoted = true;
            _column++;
            while (true)
            {
                if (_column >= _inputLength)
                {
                    NextRecord();
                    if (_status != 0)
                    {
                        return;
                    }

                    continue;
                }

                var character = Current;
                _column++;
                if (character != mark)
                {
                    Append(character);
                }
                else if (_column < _inputLength && Current == mark)
                {
                    Append(mark);
                    _column++;
                }
                else
                {
                    return;
                }
            }
        }

        // A complex value: what stands between the parentheses, without its
        // blanks. The record may end inside, and the value goes on in the next.
        private void ReadParenthesized()
        {
            _tokenIsComplex = true;
            _column++;
            while (true)
            {
                if (_column >= _inputLength)
                {
                    NextRecord();
                    if (_status != 0)
                    {
                        return;
                    }

                    continue;
                }

                var character = Current;
                _column++;
                if (character == ')')
                {
                    return;
                }

                if (character is not (Blank or Tab))
                {
                    Append(character);
                }
            }
        }

        // Reads a complex value of a list: two numbers with a comma between.
        private bool ReadComplexValue(double* real, double* imaginary)
        {
            _wantsComplex = true;
            var isGiven = NextValue();
            _wantsComplex = false;
            if (!isGiven)
            {
                return false;
            }

            var token = _token.AsSpan(0, _tokenLength);
            var comma = token.IndexOf((byte)',');
            if (_tokenIsComplex
                && comma > 0
                && NumberEditing.TryReal(token[..comma], decimals: 0, scale: 0, blanksAreZeros: false, out *real)
                && NumberEditing.TryReal(token[(comma + 1)..], decimals: 0, scale: 0, blanksAreZeros: false, out *imaginary))
            {
                return true;
            }

            BadListValue("a complex value");
            return false;
        }

        private void Append(byte character)
        {
            if (_tokenLength == _token.Length)
            {
                Array.Resize(ref _token, _token.Length * 2);
            }

            _token[_tokenLength++] = character;
        }

        private void ReadValue(byte* text, int length)
        {
            if (NextValue())
            {
                var target = new Span<byte>(text, Math.Max(length, 0));
                var value = _token.AsSpan(0, Math.Min(_tokenLength, target.Length));
                value.CopyTo(target);
                target[value.Length..].Fill(Blank);
            }
        }

        private void ReadValue(int* value)
        {
            if (NextValue())
            {
                if (!_tokenIsQuoted && int.TryParse(_token.AsSpan(0, _tokenLength), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number))
                {
                    *value = number;
                }
                else
                {
                    BadListValue("an integer");
                }
            }
        }

        private void ReadValue(long* value)
        {
            if (NextValue())
            {
                if (!_tokenIsQuoted && long.TryParse(_token.AsSpan(0, _tokenLength), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number))
                {
                    *value = number;
                }
                else
                {
                    BadListValue("an integer");
                }
            }
        }

        private bool ReadReal(double* value)
        {
            if (!NextValue())
            {
                return false;
            }

            if (!_tokenIsQuoted && NumberEditing.TryReal(_token.AsSpan(0, _tokenLength), decimals: 0, scale: 0, blanksAreZeros: false, out *value))
            {
                return true;
            }

            BadListValue("a number");
            return false;
        }

        private void ReadLogicalValue(int* value)
        {
            if (NextValue())
            {
                if (!_tokenIsQuoted && NumberEditing.TryLogical(_token.AsSpan(0, _tokenLength), out var answer))
                {
                    *value = answer ? 1 : 0;
                }
                else
                {
                    BadListValue("a logical value");
                }
            }
        }

        private void BadListValue(string wanted) =>
            _status = _io.Fail(BadValue, $"A value read as {wanted} is not one: {Encoding.UTF8.GetString(_token, 0, _tokenLength)}");
    }
}
