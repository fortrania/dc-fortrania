// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;

namespace Fortrania.Runtime;

/// <content>
/// A character variable that a statement reads or writes as a file.
/// </content>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
sealed unsafe partial class FortranIOContext
{
    /// <summary>
    /// A character variable read or written as a file, an internal file as
    /// the language calls it: a record for the variable, or one for each
    /// element of an array of them, of the element's length. A statement
    /// on one holds this, and it says which record comes next.
    /// </summary>
    internal struct InternalFile
    {
        private readonly byte* _text;
        private readonly int _length;
        private readonly int _records;
        private int _next;

        /// <summary>Initializes a new instance of the <see cref="InternalFile"/> struct.</summary>
        /// <param name="text">The first byte of the character variable, array or substring.</param>
        /// <param name="length">The length of one record.</param>
        /// <param name="records">The number of records.</param>
        public InternalFile(byte* text, int length, int records)
        {
            _text = text;
            _length = Math.Max(length, 0);
            _records = Math.Max(records, 0);
            _next = 0;
        }

        /// <summary>Gets a value indicating whether the statement is on a character variable, and not on a unit.</summary>
        public readonly bool IsSet => _text != null;

        /// <summary>Gets the length of a record.</summary>
        public readonly int RecordLength => _length;

        /// <summary>Reads the next record into memory the statement has for it.</summary>
        /// <param name="io">The context, for what goes wrong to be said through.</param>
        /// <param name="input">Where the record is copied, at least as long as a record.</param>
        /// <param name="length">The record's length.</param>
        /// <returns>Zero, or the status of a file read past its end.</returns>
        public int Read(FortranIOContext io, byte[] input, out int length)
        {
            length = 0;
            if (_next >= _records)
            {
                return io.Fail(EndOfFile, "An internal file was read past its last record.");
            }

            new ReadOnlySpan<byte>(_text + ((long)_next * _length), _length).CopyTo(input);
            _next++;
            length = _length;
            return 0;
        }

        /// <summary>Writes a record put together to the next record, with blanks after it.</summary>
        /// <param name="io">The context, for what goes wrong to be said through.</param>
        /// <param name="line">What was put together.</param>
        /// <returns>Zero, or the status of a file written past its end or of a record too long.</returns>
        public int Write(FortranIOContext io, ReadOnlySpan<byte> line)
        {
            if (_next >= _records)
            {
                return io.Fail(EndOfFile, "An internal file was written past its last record.");
            }

            if (line.Length > _length)
            {
                return io.Fail(EndOfRecord, $"A record of {line.Length} characters was written to an internal file whose records hold {_length}.");
            }

            var record = new Span<byte>(_text + ((long)_next * _length), _length);
            line.CopyTo(record);
            record[line.Length..].Fill(Blank);
            _next++;
            return 0;
        }
    }
}
