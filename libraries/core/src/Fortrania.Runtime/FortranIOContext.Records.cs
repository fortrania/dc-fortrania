// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.Buffers.Binary;
using System.IO;
using System.Runtime.InteropServices;

namespace Fortrania.Runtime;

/// <content>
/// Unformatted transfer, by record number or of the next record in
/// sequence. A <c>READ</c> or <c>WRITE</c> is three kinds of call: one that
/// names the unit, and the record where it goes by number, one for each
/// item of the list, and one that ends the statement and gives its status.
/// After the first failure the rest of the statement does nothing. Items
/// are copied as the bytes they are, in the machine's own order, and each
/// number is turned round on the way where the unit's file is of the other.
/// </content>
/// <remarks>
/// A record in sequence has its length before it and after it, each a
/// count of 4 bytes in the machine's order, which is how the reference
/// compiler and the compilers in use beside it lay such a file out. The
/// counts are put on and taken off here, so a file sees bytes at an offset
/// as it does for any other access.
/// </remarks>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
sealed unsafe partial class FortranIOContext
{
    // The reference compiler library's numbers for a file in sequence that
    // is not laid out as one: the count of a record cut short, and a
    // record shorter than its count.
    private const int BadRecordCount = 5009;
    private const int CorruptFile = 5017;

    // The bytes of the count before and after a record in sequence.
    private const int CountBytes = sizeof(int);

    // From this length on a record in sequence is set against the file's
    // length before a buffer is made for it, which is a call to the system
    // for a file on disk. A count read from a file that is no such file,
    // or is of the other byte order, is as often as not a huge one.
    private const int CheckedRecordLength = 1 << 20;

    // Turns round each run of so many bytes, where it stands: a number of
    // a file of the other byte order, or an array of them. Text, of size
    // one, is left as it is. Kept out of Get and Put, which are called for
    // every item and mostly have nothing to turn.
    private static void ReverseEach(Span<byte> bytes, int size)
    {
        switch (size)
        {
            case <= 1:
                break;
            case 2:
                var shorts = MemoryMarshal.Cast<byte, short>(bytes);
                BinaryPrimitives.ReverseEndianness(shorts, shorts);
                break;
            case 4:
                var ints = MemoryMarshal.Cast<byte, int>(bytes);
                BinaryPrimitives.ReverseEndianness(ints, ints);
                break;
            case 8:
                var longs = MemoryMarshal.Cast<byte, long>(bytes);
                BinaryPrimitives.ReverseEndianness(longs, longs);
                break;
            default:
                for (var start = 0; start + size <= bytes.Length; start += size)
                {
                    bytes.Slice(start, size).Reverse();
                }

                break;
        }
    }
}
