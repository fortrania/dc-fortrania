// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.IO;

namespace Fortrania.Runtime;

/// <content>
/// The records a formatted statement reads or writes by number.
/// </content>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
sealed unsafe partial class FortranIOContext
{
    // The unit a formatted statement reads or writes by record number,
    // connected as a statement connects one no OPEN has; or why it cannot
    // be. Where the record begins in the file is given, and the unit is
    // told which record comes after. Nothing of a statement is kept.
    private Unit? ConnectForDirectText(FortranProgramUnit programUnit, int unit, int record, out long start, out int status)
    {
        start = 0;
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
                status = failed ?? Fail(NotConnected, $"Unit {unit} is not connected to a file.");
                return null;
            }
            else
            {
                connected = Find(unit);
            }
        }

        if (status != 0)
        {
            // The screen or the keyboard could not be given: that is the statement's failure.
        }
        else if (connected is null)
        {
            status = Fail(NotConnected, $"Unit {unit} is not connected to a file.");
        }
        else if (!connected.IsDirect || !connected.IsFormatted)
        {
            status = Fail(OptionConflict, $"Unit {unit} is not opened for formatted direct access.");
        }
        else if (record < 1)
        {
            status = Fail(BadOption, $"Unit {unit} has no record {record}: records are counted from one.");
        }
        else
        {
            start = (long)(record - 1) * connected.RecordLength;
            connected.NextRecord = record + 1;
        }

        return StartTransfer(status == 0 ? connected : null, unit, ref status);
    }

    /// <summary>
    /// The records of a unit opened for formatted direct access, from the
    /// one a statement names by <c>REC</c>: each is as long as
    /// <c>OPEN</c> said and has no line ending, and where the format ends
    /// a record the next is the one after it in the file. A statement on
    /// one holds this, and it says where the next record begins.
    /// </summary>
    internal struct DirectRecords
    {
        private readonly Unit? _unit;
        private long _start;

        /// <summary>Initializes a new instance of the <see cref="DirectRecords"/> struct.</summary>
        /// <param name="unit">The unit, opened for formatted direct access.</param>
        /// <param name="start">Where the record the statement names begins in the file.</param>
        public DirectRecords(Unit unit, long start)
        {
            _unit = unit;
            _start = start;
        }

        /// <summary>Gets a value indicating whether the statement names a record by number.</summary>
        public readonly bool IsSet => _unit is not null;

        /// <summary>Gets the unit, for the statement to let go of as it ends.</summary>
        public readonly Unit? Unit => _unit;

        /// <summary>Reads the next record into memory the statement has for it.</summary>
        /// <param name="io">The context, for what goes wrong to be said through.</param>
        /// <param name="input">Where the record is read, at least as long as a record.</param>
        /// <param name="length">The record's length.</param>
        /// <returns>Zero, or what went wrong.</returns>
        public int Read(FortranIOContext io, byte[] input, out int length)
        {
            var unit = _unit!;
            length = 0;
            try
            {
                var record = input.AsSpan(0, unit.RecordLength);
                var read = unit.File.Read(_start, record);
                if (read == 0)
                {
                    return io.Fail(BadOption, $"Unit {unit.Number} has no record at the number asked for.");
                }

                unit.NextRecord = (int)(_start / unit.RecordLength) + 2;

                // A last record that the file ends in the middle of counts
                // as followed by blanks.
                record[read..].Fill(Blank);
                _start += unit.RecordLength;
                length = unit.RecordLength;
                return 0;
            }
            catch (IOException exception)
            {
                return io.Fail(SystemFailure, $"Unit {unit.Number} could not be read: {exception.Message}");
            }
        }

        /// <summary>Writes a record put together to its place in the file, blanks after it to the record's length.</summary>
        /// <param name="io">The context, for what goes wrong to be said through.</param>
        /// <param name="line">The memory the record was put together in, which is made longer where a record is.</param>
        /// <param name="length">How much of it the statement wrote.</param>
        /// <returns>Zero, or what went wrong.</returns>
        public int Write(FortranIOContext io, ref byte[] line, int length)
        {
            var unit = _unit!;
            var whole = unit.RecordLength;
            if (length > whole)
            {
                return io.Fail(EndOfRecord, $"A record of {length} characters was written to unit {unit.Number}, whose records hold {whole}.");
            }

            try
            {
                if (line.Length < whole)
                {
                    Array.Resize(ref line, whole);
                }

                line.AsSpan(length, whole - length).Fill(Blank);
                unit.File.Write(_start, line.AsSpan(0, whole));
                _start += whole;
                unit.NextRecord = (int)(_start / whole) + 1;
                return 0;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException or ObjectDisposedException)
            {
                return io.Fail(ToStatus(exception), $"A record could not be written: {exception.Message}");
            }
        }
    }
}
