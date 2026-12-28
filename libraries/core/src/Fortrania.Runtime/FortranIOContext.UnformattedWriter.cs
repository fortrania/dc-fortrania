// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace Fortrania.Runtime;

/// <content>
/// An unformatted <c>WRITE</c>, as a value the method that has the
/// statement holds.
/// </content>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
sealed unsafe partial class FortranIOContext
{
    // The memory unformatted statements put their records together in,
    // kept for the next as large as it grew. A statement that is left
    // unfinished gives none back, and what it had is then nobody's.
    private readonly Stack<byte[]> _spareRecords = new();

    /// <summary>Begins an unformatted <c>WRITE</c> of the next record of a unit written in sequence.</summary>
    /// <param name="programUnit">The program unit the statement is in.</param>
    /// <param name="unit">The unit number.</param>
    /// <returns>The statement, on which its items are written and which is then ended.</returns>
    /// <exception cref="ObjectDisposedException">The context has been disposed.</exception>
    public UnformattedWriter BeginUnformattedWrite(FortranProgramUnit programUnit, int unit)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        SetCurrent(programUnit, unit);
        var connected = ConnectForUnformatted(programUnit, unit, record: null, out _, out var status);
        status = RequireWritable(connected, unit, status);
        FinishTransferWhereFailed(connected, status);
        return new UnformattedWriter(this, connected, isDirect: false, 0, status, TakeSpareRecord(0));
    }

    /// <summary>Begins an unformatted <c>WRITE</c> of the record a statement names by <c>REC</c>, of a unit opened for direct access.</summary>
    /// <param name="programUnit">The program unit the statement is in.</param>
    /// <param name="unit">The unit number.</param>
    /// <param name="record">The record number, counted from one.</param>
    /// <returns>The statement, on which its items are written and which is then ended.</returns>
    /// <exception cref="ObjectDisposedException">The context has been disposed.</exception>
    public UnformattedWriter BeginUnformattedWrite(FortranProgramUnit programUnit, int unit, int record)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        SetCurrent(programUnit, unit, record);
        var connected = ConnectForUnformatted(programUnit, unit, record, out var start, out var status);
        status = RequireWritable(connected, unit, status);
        FinishTransferWhereFailed(connected, status);
        var memory = TakeSpareRecord(status == 0 ? connected!.RecordLength : 0);
        if (status == 0)
        {
            // What the items do not fill is nothing.
            Array.Clear(memory, 0, connected!.RecordLength);
        }

        return new UnformattedWriter(this, connected, isDirect: true, start, status, memory);
    }

    // The unit an unformatted statement reads or writes, connected as a
    // statement connects one no OPEN has; or why it cannot be. With a
    // record number, where that record begins in the file, and the unit
    // is told which record comes after. Nothing of a statement is kept.
    private Unit? ConnectForUnformatted(FortranProgramUnit programUnit, int unit, int? record, out long start, out int status)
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
            else if (OpenImplicitly(programUnit, unit, isFormatted: false) is not 0 and var failed)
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
        else if (record is { } number)
        {
            if (!connected.IsDirect || connected.IsFormatted)
            {
                status = Fail(OptionConflict, $"Unit {unit} is not opened for unformatted direct access.");
            }
            else if (number < 1)
            {
                status = Fail(BadOption, $"Unit {unit} has no record {number}: records are counted from one.");
            }
            else
            {
                start = (long)(number - 1) * connected.RecordLength;
                connected.NextRecord = number + 1;
            }
        }
        else if (connected.IsFormatted)
        {
            status = Fail(OptionConflict, $"Unit {unit} is opened for formatted transfer, and the statement has no format.");
        }
        else if (connected.IsDirect)
        {
            status = Fail(MissingOption, $"Unit {unit} is opened for direct access, and the statement names no record.");
        }

        return StartTransfer(status == 0 ? connected : null, unit, ref status);
    }

    private int RequireWritable(Unit? connected, int unit, int status) =>
        status == 0 && connected is { File.CanWrite: false }
            ? Fail(NotPermitted, $"Unit {unit} is connected to a file that cannot be written.")
            : status;

    // Memory for a record, at least so long.
    private byte[] TakeSpareRecord(int length)
    {
        var spare = _spareRecords.Count > 0 ? _spareRecords.Pop() : [];
        return spare.Length >= length ? spare : new byte[length];
    }

    /// <summary>
    /// An unformatted <c>WRITE</c> that has begun: the bytes of its items
    /// are put together on it, and it is then ended, which is when the
    /// record goes to the file. The method that has the statement holds
    /// it, so that a statement begun while this one is not ended, by a
    /// function its list calls, has one of its own.
    /// </summary>
    /// <remarks>
    /// It is one statement's and is not to be copied: a copy would go on
    /// from where the statement was when it was made.
    /// </remarks>
    public ref struct UnformattedWriter
    {
        private readonly FortranIOContext _io;
        private readonly Unit? _unit;
        private readonly bool _isDirect;
        private readonly bool _swaps;
        private readonly long _recordStart;
        private int _status;
        private byte[] _record;
        private int _position;
        private int _limit;

        internal UnformattedWriter(FortranIOContext io, Unit? unit, bool isDirect, long recordStart, int status, byte[] record)
        {
            _io = io;
            _unit = status == 0 ? unit : null;
            _isDirect = isDirect;
            _swaps = unit is { Swaps: true };
            _recordStart = recordStart;
            _status = status;
            _record = record;

            // A record in sequence has its length before it and after
            // it, and room is left for the first; one by number is as
            // long as OPEN said.
            _position = isDirect ? 0 : CountBytes;
            _limit = isDirect ? unit?.RecordLength ?? 0 : record.Length - CountBytes;
        }

        /// <summary>Puts the bytes of an item after those put so far.</summary>
        /// <param name="address">The first byte of the item.</param>
        /// <param name="bytes">How many bytes it has.</param>
        /// <param name="swapSize">The size its bytes are turned round in where the unit's file is of the other byte order: that of a number, and one for text.</param>
        public void Write(void* address, int bytes, int swapSize)
        {
            if (_status != 0)
            {
                return;
            }

            if (bytes > _limit - _position && !TryExtend(bytes))
            {
                return;
            }

            var target = _record.AsSpan(_position, bytes);
            new ReadOnlySpan<byte>(address, bytes).CopyTo(target);
            _position += bytes;
            if (_swaps)
            {
                ReverseEach(target, swapSize);
            }
        }

        /// <summary>Ends the statement, which is when the record goes to the file. Nothing is written when an item failed.</summary>
        /// <returns>Zero, or what went wrong.</returns>
        public int End()
        {
            FinishTransfer(_unit);
            if (_status == 0)
            {
                var unit = _unit!;
                try
                {
                    if (_isDirect)
                    {
                        unit.File.Write(_recordStart, _record.AsSpan(0, unit.RecordLength));
                    }
                    else
                    {
                        // The count goes before the items and after them,
                        // and the three to the file by one call.
                        var length = _position - CountBytes;
                        var whole = _position + CountBytes;
                        var count = _swaps ? BinaryPrimitives.ReverseEndianness(length) : length;
                        MemoryMarshal.Write(_record, in count);
                        MemoryMarshal.Write(_record.AsSpan(_position), in count);
                        unit.File.Write(unit.Position, _record.AsSpan(0, whole));
                        unit.Position += whole;

                        // What was written is the end of the file from here on.
                        unit.HasWritten = true;
                        unit.IsAtEnd = false;
                    }
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException)
                {
                    _status = _io.Fail(ToStatus(exception), $"Unit {unit.Number} could not be written: {exception.Message}");
                }
            }

            _io._spareRecords.Push(_record);
            return _status;
        }

        // Room for more of a record in sequence, which is as long as its
        // items make it; one by number is as long as it is.
        private bool TryExtend(int bytes)
        {
            var unit = _unit!;
            if (_isDirect)
            {
                _status = _io.Fail(RecordOverrun, $"Unit {unit.Number} was written past the end of a record of {unit.RecordLength} bytes.");
                return false;
            }

            var needed = (long)_position + bytes + CountBytes;
            if (needed > Array.MaxLength)
            {
                _status = _io.Fail(RecordOverrun, $"Unit {unit.Number} was written a record of two gigabytes or more, which is not written yet.");
                return false;
            }

            var length = (int)Math.Min(Array.MaxLength, Math.Max(needed, Math.Max(256, 2L * _record.Length)));
            Array.Resize(ref _record, length);
            _limit = length - CountBytes;
            return true;
        }
    }
}
