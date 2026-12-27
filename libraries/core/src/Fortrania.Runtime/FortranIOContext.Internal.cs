// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Fortrania.Runtime;

/// <content>
/// Internal files, a character variable read and written as text, and
/// <c>BACKSPACE</c>. An internal file has as many records as the variable
/// has elements, each as long as one element: a variable that is not an
/// array is one record. Writing fills each record whole, blanks after what
/// is written; reading gives each record as it is. Nothing of a record is
/// written that does not fit it.
/// </content>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
sealed unsafe partial class FortranIOContext
{
    private const int EndOfRecord = -2;
    private const int NotConnected = 5005;

    /// <summary>
    /// <c>BACKSPACE</c>: moves a unit opened for sequential access, formatted
    /// or not, back to the start of the record before. After a read found the
    /// end of the file, it moves back before that end, and the next read
    /// finds it again.
    /// </summary>
    /// <param name="programUnit">The program unit the statement is in.</param>
    /// <param name="unit">The unit number.</param>
    /// <returns>Zero, or what went wrong.</returns>
    public int Backspace(FortranProgramUnit programUnit, int unit)
    {
        SetCurrent(programUnit, unit);
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        if (Find(unit) is not { } connected)
        {
            return Fail(NotConnected, $"Unit {unit} is not connected to a file, and cannot be backspaced.");
        }

        if (connected.IsDirect)
        {
            return Fail(OptionConflict, $"Unit {unit} is opened for direct access and cannot be backspaced.");
        }

        if (!connected.CanSeek)
        {
            return Fail(OptionConflict, $"Unit {unit} is connected to a file that takes bytes only in the order they come, and cannot be backspaced.");
        }

        if (connected.IsAtEnd)
        {
            connected.IsAtEnd = false;
            return 0;
        }

        try
        {
            Settle(connected);
            if (connected.IsFormatted)
            {
                connected.Position = StartOfRecordBefore(connected.File, connected.Position);
            }
            else
            {
                var start = StartOfCountedRecordBefore(connected.File, connected.Position, connected.Swaps);
                if (start < 0)
                {
                    return Fail(BadRecordCount, $"Unit {unit} could not be backspaced: the count after the record before does not fit the file, which is cut short or is not one written unformatted in sequence.");
                }

                connected.Position = start;
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return Fail(ToStatus(exception), $"Unit {unit} could not be backspaced: {exception.Message}");
        }

        return 0;
    }

    // Where the record that ends at a position begins: back over its line
    // ending, whichever of the three it is, and on to the ending before it
    // or the start of the file.
    private static long StartOfRecordBefore(FortranFile file, long position)
    {
        Span<byte> before = stackalloc byte[2];
        if (position >= 1)
        {
            var count = (int)Math.Min(position, 2);
            file.Read(position - count, before[..count]);
            var last = before[count - 1];
            if (last == '\n')
            {
                position -= count == 2 && before[0] == '\r' ? 2 : 1;
            }
            else if (last == '\r')
            {
                position--;
            }
        }

        Span<byte> chunk = stackalloc byte[4096];
        while (position > 0)
        {
            var count = (int)Math.Min(position, chunk.Length);
            var read = chunk[..count];
            file.Read(position - count, read);
            var ending = read.LastIndexOfAny((byte)'\r', (byte)'\n');
            if (ending >= 0)
            {
                return position - count + ending + 1;
            }

            position -= count;
        }

        return 0;
    }

    // Where the unformatted record that ends at a position begins, by the
    // count after it, which is what that count is written for. Less than
    // zero where the count cannot be one.
    private static long StartOfCountedRecordBefore(FortranFile file, long position, bool swaps)
    {
        if (position == 0)
        {
            return 0;
        }

        Span<byte> count = stackalloc byte[CountBytes];
        if (position < 2 * CountBytes || file.Read(position - CountBytes, count) < CountBytes)
        {
            return -1;
        }

        var length = MemoryMarshal.Read<int>(count);
        if (swaps)
        {
            length = System.Buffers.Binary.BinaryPrimitives.ReverseEndianness(length);
        }

        var start = position - (2 * CountBytes) - length;
        return length < 0 || start < 0 ? -1 : start;
    }
}
