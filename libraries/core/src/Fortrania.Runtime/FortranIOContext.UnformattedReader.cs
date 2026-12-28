// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.Buffers.Binary;
using System.IO;
using System.Runtime.InteropServices;

namespace Fortrania.Runtime;

/// <content>
/// An unformatted <c>READ</c>, as a value the method that has the
/// statement holds.
/// </content>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
sealed unsafe partial class FortranIOContext
{
    /// <summary>Begins an unformatted <c>READ</c> of the next record of a unit read in sequence.</summary>
    /// <param name="programUnit">The program unit the statement is in.</param>
    /// <param name="unit">The unit number.</param>
    /// <returns>The statement, on which its items are read and which is then ended.</returns>
    /// <exception cref="ObjectDisposedException">The context has been disposed.</exception>
    public UnformattedReader BeginUnformattedRead(FortranProgramUnit programUnit, int unit)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        SetCurrent(programUnit, unit);
        var connected = ConnectForUnformatted(programUnit, unit, record: null, out _, out var status);
        long start = 0;
        var limit = 0;
        if (status == 0)
        {
            status = FindRecordInSequence(connected!, out start, out limit);
        }

        FinishTransferWhereFailed(connected, status);
        return new UnformattedReader(this, connected, isDirect: false, start, limit, status, TakeSpareRecord(0));
    }

    /// <summary>Begins an unformatted <c>READ</c> of the record a statement names by <c>REC</c>, of a unit opened for direct access.</summary>
    /// <param name="programUnit">The program unit the statement is in.</param>
    /// <param name="unit">The unit number.</param>
    /// <param name="record">The record number, counted from one.</param>
    /// <returns>The statement, on which its items are read and which is then ended.</returns>
    /// <exception cref="ObjectDisposedException">The context has been disposed.</exception>
    public UnformattedReader BeginUnformattedRead(FortranProgramUnit programUnit, int unit, int record)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        SetCurrent(programUnit, unit, record);
        var connected = ConnectForUnformatted(programUnit, unit, record, out var start, out var status);
        FinishTransferWhereFailed(connected, status);
        var length = status == 0 ? connected!.RecordLength : 0;
        return new UnformattedReader(this, connected, isDirect: true, start, length, status, TakeSpareRecord(length));
    }

    // Finds the next record of a unit read in sequence by the count
    // before it, and leaves the unit after the record: where its bytes
    // begin and how many they are. Nothing of the record is read yet.
    private int FindRecordInSequence(Unit connected, out long start, out int length)
    {
        start = 0;
        length = 0;
        var unit = connected.Number;
        if (connected.IsAtEnd)
        {
            return Fail(PastEndOfFile, $"Unit {unit} was read again after its end was reached.");
        }

        try
        {
            Span<byte> count = stackalloc byte[CountBytes];
            var read = connected.HasWritten ? 0 : connected.File.Read(connected.Position, count);
            if (read == 0)
            {
                connected.IsAtEnd = true;
                return Fail(EndOfFile, $"Unit {unit} has no more records.");
            }

            if (read < CountBytes)
            {
                return Fail(BadRecordCount, $"Unit {unit} ends inside the count of a record: the file is not one written unformatted in sequence.");
            }

            var counted = MemoryMarshal.Read<int>(count);
            if (connected.Swaps)
            {
                counted = BinaryPrimitives.ReverseEndianness(counted);
            }

            if (counted < 0)
            {
                return Fail(BadRecordCount, $"Unit {unit} has a record with a negative count, which is a record of two gigabytes or more written in pieces, or no such file; neither can be read.");
            }

            start = connected.Position + CountBytes;
            length = counted;
            connected.Position = start + counted + CountBytes;
            return 0;
        }
        catch (IOException exception)
        {
            return Fail(SystemFailure, $"Unit {unit} could not be read: {exception.Message}");
        }
    }

    /// <summary>
    /// An unformatted <c>READ</c> that has begun: its items take their
    /// bytes from the record one after another, and it is then ended. The
    /// method that has the statement holds it, so that a statement begun
    /// while this one is not ended, by a function its list calls, has one
    /// of its own.
    /// </summary>
    /// <remarks>
    /// It is one statement's and is not to be copied: a copy would go on
    /// from where the statement was when it was made.
    /// </remarks>
    public ref struct UnformattedReader
    {
        private readonly FortranIOContext _io;
        private readonly Unit? _unit;
        private readonly bool _isDirect;
        private readonly bool _swaps;
        private readonly long _recordStart;
        private readonly int _limit;
        private int _status;
        private byte[] _record;
        private int _position;
        private bool _isLoaded;

        internal UnformattedReader(FortranIOContext io, Unit? unit, bool isDirect, long recordStart, int limit, int status, byte[] record)
        {
            _io = io;
            _unit = status == 0 ? unit : null;
            _isDirect = isDirect;
            _swaps = unit is { Swaps: true };
            _recordStart = recordStart;
            _limit = limit;
            _status = status;
            _record = record;
        }

        /// <summary>Takes the bytes of an item from the record, after those taken so far.</summary>
        /// <param name="address">The first byte of the item.</param>
        /// <param name="bytes">How many bytes it has.</param>
        /// <param name="swapSize">The size its bytes are turned round in where the unit's file is of the other byte order: that of a number, and one for text.</param>
        public void Read(void* address, int bytes, int swapSize)
        {
            if (_status != 0)
            {
                return;
            }

            var unit = _unit!;
            if (bytes > _limit - _position)
            {
                _status = _io.Fail(ShortRecord, $"Unit {unit.Number} was read past the end of a record of {_limit} bytes.");
                return;
            }

            var item = new Span<byte>(address, bytes);
            try
            {
                if (!_isLoaded)
                {
                    // An item that is the whole record, an array most
                    // often, is read where it is to lie, and the record
                    // into memory of the statement's otherwise.
                    var length = _limit;
                    var whole = bytes == length;
                    if (!whole && _record.Length < length)
                    {
                        if (length >= CheckedRecordLength && _recordStart + length > unit.File.Length)
                        {
                            _status = _io.Fail(CorruptFile, $"Unit {unit.Number} has a record of {length} bytes by its count, which is more than the file holds: the file is cut short, is of the other byte order, or is not one written unformatted in sequence.");
                            return;
                        }

                        _record = new byte[length];
                    }

                    var target = whole ? item : _record.AsSpan(0, length);
                    var read = unit.File.Read(_recordStart, target);
                    if (read < length)
                    {
                        if (!_isDirect)
                        {
                            _status = _io.Fail(CorruptFile, $"Unit {unit.Number} ends inside a record of {length} bytes: the file is cut short, or is not one written unformatted in sequence.");
                            return;
                        }

                        if (read == 0)
                        {
                            _status = _io.Fail(BadOption, $"Unit {unit.Number} has no record at the number asked for.");
                            return;
                        }

                        target[read..].Clear();
                    }

                    _isLoaded = true;
                    if (whole)
                    {
                        _position = bytes;
                        if (_swaps)
                        {
                            ReverseEach(item, swapSize);
                        }

                        return;
                    }
                }

                _record.AsSpan(_position, bytes).CopyTo(item);
                _position += bytes;
                if (_swaps)
                {
                    ReverseEach(item, swapSize);
                }
            }
            catch (IOException exception)
            {
                _status = _io.Fail(SystemFailure, $"Unit {unit.Number} could not be read: {exception.Message}");
            }
        }

        /// <summary>Ends the statement.</summary>
        /// <returns>Zero, minus one at the end of the file, or what went wrong.</returns>
        public int End()
        {
            FinishTransfer(_unit);
            _io._spareRecords.Push(_record);
            return _status;
        }
    }
}
