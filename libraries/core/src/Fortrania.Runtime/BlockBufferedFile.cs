// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.Buffers;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Fortrania.Runtime;

/// <summary>
/// A file with some of its blocks held in memory in front of it: what a
/// unit reads comes from a block that is held, and what it writes goes
/// into one, and reaches the file behind when the block is wanted for
/// another part of the file, at a flush and when the file is closed. The
/// provider of the disk's files puts one in front of a file that is given
/// a buffer, <see cref="FortranIOOptions.BufferSize"/>.
/// </summary>
/// <remarks>
/// <para>
/// The blocks are of 1,024 bytes and need not lie together: a program
/// that reads a record, changes it and writes it back, and looks at
/// records elsewhere in between, has each of them in a block of its own.
/// Their memory is taken four blocks at a time, as the file comes to need
/// it, and given back when the file is closed.
/// </para>
/// <para>
/// It takes no lock, and two of them on one file each hold what they
/// read as it was when they read it: a <see cref="FortranIO"/> has one
/// for a file and has every unit on the file read and write through it,
/// one at a time. It asks the file behind for its length once and keeps
/// count from then on.
/// </para>
/// </remarks>
[SkipLocalsInit]
internal sealed class BlockBufferedFile : FortranFile
{
    private const int BlockShift = 10;
    private const int BlockSize = 1 << BlockShift;
    private const int BlocksPerPage = 4;
    private const int PageSize = BlockSize * BlocksPerPage;

    // A read or a write of more than this goes to the file behind as it
    // is: it would fill most of a small buffer by itself, to no use.
    private const int DirectSize = PageSize;

    // Up to so many blocks are looked through for the one wanted, their
    // numbers lying side by side; more are found by a table. Measured,
    // BlockLookupTrials: looking through 32 costs more than the table
    // does for any number.
    private const int ScanLimit = 16;

    // The most blocks that lie together in the file written in one call.
    private const int LongestRun = 16;

    private const nint Empty = -1;

    private readonly nint[] _blocks;
    private readonly Slot[] _slots;
    private readonly byte[]?[] _pages;
    private readonly Dictionary<nint, int>? _index;

    private FortranFile _inner;

    private int _used;
    private int _hand;
    private int _last;

    // The file's length with what is held counted in; less than zero
    // until the file behind has been asked.
    private long _length = -1;
    private long _writtenEnd;

    // The block after the last one read, which a read in sequence asks
    // for next; none before the first read.
    private nint _nextInSequence = Empty;

    /// <summary>Initializes a new instance of the <see cref="BlockBufferedFile"/> class.</summary>
    /// <param name="inner">The file behind, which this one owns and disposes.</param>
    /// <param name="bufferSize">The bytes of memory the blocks may take in all, which is made up to whole pages of 4,096.</param>
    public BlockBufferedFile(FortranFile inner, int bufferSize)
    {
        ArgumentNullException.ThrowIfNull(inner);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bufferSize);

        _inner = inner;
        var pages = (int)(((long)bufferSize + PageSize - 1) / PageSize);
        _pages = new byte[pages][];
        _blocks = new nint[pages * BlocksPerPage];
        _blocks.AsSpan().Fill(Empty);
        _slots = new Slot[_blocks.Length];
        _index = _blocks.Length > ScanLimit ? new Dictionary<nint, int>(_blocks.Length) : null;
        ByteOrder = inner.ByteOrder;
    }

    /// <inheritdoc/>
    public override long Length => _length >= 0 ? _length : _length = Math.Max(_inner.Length, _writtenEnd);

    /// <inheritdoc/>
    public override bool CanWrite => _inner.CanWrite;

    /// <inheritdoc/>
    public override bool HasOtherConnections => _inner.HasOtherConnections;

    /// <inheritdoc/>
    public override bool IsSynchronized => _inner.IsSynchronized;

    internal override bool CanCallBack => _inner.CanCallBack;

    /// <summary>
    /// Puts another opening of the same file behind the blocks, which is
    /// how a file that was opened only to be read comes to be written:
    /// what is held stays, and the one that was behind is disposed.
    /// </summary>
    /// <param name="inner">The file behind from now on, which this one owns and disposes.</param>
    public void Rebase(FortranFile inner)
    {
        ArgumentNullException.ThrowIfNull(inner);
        WriteOutAll();
        var before = _inner;
        _inner = inner;
        before.Dispose();
    }

    /// <inheritdoc/>
    public override int Read(long offset, Span<byte> buffer)
    {
        if (buffer.Length > DirectSize || IsBeyondReach(offset + buffer.Length))
        {
            WriteOutRange(offset, buffer.Length);
            return ReadBehind(offset, buffer);
        }

        var total = 0;
        while (total < buffer.Length)
        {
            var at = offset + total;
            var block = (nint)(at >> BlockShift);
            var from = (int)(at & (BlockSize - 1));
            var count = Math.Min(BlockSize - from, buffer.Length - total);
            var slot = Find(block);
            if (slot < 0 || from < _slots[slot].ValidFrom || from + count > _slots[slot].ValidTo)
            {
                slot = Load(block, slot);
            }

            ref var state = ref _slots[slot];
            state.IsReferenced = true;

            // Fewer than asked for where the file ends in this block.
            var available = Math.Min(count, state.ValidTo - from);
            if (available > 0)
            {
                GetBlock(slot).Slice(from, available).CopyTo(buffer[total..]);
                total += available;
            }

            if (available < count)
            {
                break;
            }
        }

        if (total > 0)
        {
            _nextInSequence = (nint)((offset + total - 1) >> BlockShift) + 1;
        }

        return total;
    }

    /// <inheritdoc/>
    public override void Write(long offset, ReadOnlySpan<byte> buffer)
    {
        if (buffer.IsEmpty)
        {
            return;
        }

        var end = offset + buffer.Length;
        if (buffer.Length > DirectSize || IsBeyondReach(end))
        {
            // What is held of that part goes first, so that what is
            // written now lies over it, and is then let go.
            WriteOutRange(offset, buffer.Length);
            DropRange(offset, end);
            _inner.Write(offset, buffer);
        }
        else
        {
            var total = 0;
            while (total < buffer.Length)
            {
                var at = offset + total;
                var block = (nint)(at >> BlockShift);
                var from = (int)(at & (BlockSize - 1));
                var count = Math.Min(BlockSize - from, buffer.Length - total);
                Store(block, from, buffer.Slice(total, count));
                total += count;
            }
        }

        _writtenEnd = Math.Max(_writtenEnd, end);
        if (_length >= 0)
        {
            _length = Math.Max(_length, end);
        }
    }

    /// <inheritdoc/>
    public override void Truncate(long length)
    {
        // A unit written in sequence says where its file ends after every
        // record, which is most often where it ends already.
        var before = Length;
        if (length == before)
        {
            return;
        }

        if (length < before)
        {
            for (var slot = 0; slot < _used; slot++)
            {
                if (_blocks[slot] == Empty)
                {
                    continue;
                }

                // What is held past the new end is let go unwritten.
                var kept = length - ((long)_blocks[slot] << BlockShift);
                ref var state = ref _slots[slot];
                if (kept <= state.ValidFrom)
                {
                    Drop(slot);
                }
                else if (kept < state.ValidTo)
                {
                    state.ValidTo = (ushort)kept;
                    state.DirtyTo = Math.Min(state.DirtyTo, state.ValidTo);
                    state.DirtyFrom = Math.Min(state.DirtyFrom, state.DirtyTo);
                }
            }
        }

        _inner.Truncate(length);
        _length = length;
        _writtenEnd = Math.Min(_writtenEnd, length);
    }

    /// <inheritdoc/>
    public override void Flush()
    {
        WriteOutAll();
        _inner.Flush();
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }

        try
        {
            WriteOutAll();
        }
        finally
        {
            for (var page = 0; page < _pages.Length; page++)
            {
                if (_pages[page] is { } memory)
                {
                    _pages[page] = null;
                    ArrayPool<byte>.Shared.Return(memory);
                }
            }

            _used = 0;
            _inner.Dispose();
        }
    }

    // Reads from the file behind, and gives zeros where it ends before the
    // file does with what is held counted in: what lies between is not
    // written yet, and is nothing.
    private int ReadBehind(long offset, Span<byte> buffer)
    {
        var got = Math.Max(_inner.Read(offset, buffer), 0);
        if (got < buffer.Length)
        {
            var there = (int)Math.Clamp(Length - offset, got, buffer.Length);
            buffer[got..there].Clear();
            got = there;
        }

        return got;
    }

    // A block's number is held in a word of the machine, so that looking
    // through the numbers costs the same on every machine; a file of a
    // 32-bit one is read and written past two terabytes as it is.
    private static bool IsBeyondReach(long end) => (end >> BlockShift) >= nint.MaxValue;

    private Span<byte> GetBlock(int slot) => _pages[slot >> 2].AsSpan((slot & (BlocksPerPage - 1)) << BlockShift, BlockSize);

    // The slot that holds a block, or less than zero. A program is most
    // often at the block it was at last.
    private int Find(nint block)
    {
        if (_blocks[_last] == block)
        {
            return _last;
        }

        var slot = FindQuietly(block);
        if (slot >= 0)
        {
            _last = slot;
        }

        return slot;
    }

    private int FindQuietly(nint block) =>
        _index is null ? _blocks.AsSpan(0, _used).IndexOf(block) : _index.TryGetValue(block, out var slot) ? slot : -1;

    // Puts bytes into a block, which is not read from the file for it: a
    // block may hold only what was written to it.
    private void Store(nint block, int from, ReadOnlySpan<byte> bytes)
    {
        var to = from + bytes.Length;
        var slot = Find(block);
        if (slot < 0)
        {
            slot = Take(block);
            _slots[slot].ValidFrom = (ushort)from;
            _slots[slot].ValidTo = (ushort)to;
        }
        else if (from > _slots[slot].ValidTo || to < _slots[slot].ValidFrom)
        {
            // Apart from what it holds: the file's own lies between.
            slot = Load(block, slot);
        }

        ref var state = ref _slots[slot];
        var memory = GetBlock(slot);
        if (from > state.ValidTo)
        {
            // Past the end of the file, where what lies between is zeros.
            memory[state.ValidTo..from].Clear();
        }

        bytes.CopyTo(memory[from..]);
        state.ValidFrom = (ushort)Math.Min(state.ValidFrom, from);
        state.ValidTo = (ushort)Math.Max(state.ValidTo, to);
        if (state.IsDirty)
        {
            state.DirtyFrom = (ushort)Math.Min(state.DirtyFrom, from);
            state.DirtyTo = (ushort)Math.Max(state.DirtyTo, to);
        }
        else
        {
            state.DirtyFrom = (ushort)from;
            state.DirtyTo = (ushort)to;
        }

        state.IsReferenced = true;
    }

    // Reads a block from the file behind, into the slot that holds a part
    // of it already or into one taken for it. A read that follows the last
    // one brings the blocks after it in the same call.
    private int Load(nint block, int slot)
    {
        Span<byte> read = stackalloc byte[PageSize];
        var ahead = slot < 0 && block == _nextInSequence ? Math.Min(BlocksPerPage, _blocks.Length / 2) : 1;

        // Which of those after it are not held, said before the file is
        // read: one that is held may be newer than the file, and taking a
        // slot for another may write it out and let it go, after which
        // what was read of it here would be the older.
        var absent = 0;
        for (var next = 1; next < ahead; next++)
        {
            if (FindQuietly(block + next) < 0)
            {
                absent |= 1 << next;
            }
        }

        var got = ReadBehind((long)block << BlockShift, read[..(ahead * BlockSize)]);

        // Those after it first, so that the one asked for is the last
        // placed and none of them is given its slot.
        for (var next = ahead - 1; next >= 1; next--)
        {
            var bytes = Math.Min(BlockSize, got - (next * BlockSize));
            if (bytes <= 0 || (absent & (1 << next)) == 0)
            {
                continue;
            }

            var placed = Take(block + next);
            read.Slice(next * BlockSize, bytes).CopyTo(GetBlock(placed));
            _slots[placed].ValidTo = (ushort)bytes;
        }

        var first = Math.Clamp(got, 0, BlockSize);
        if (slot < 0)
        {
            slot = Take(block);
            read[..first].CopyTo(GetBlock(slot));
            _slots[slot].ValidTo = (ushort)first;
            return slot;
        }

        // What it holds is newer than the file's: kept, with the file's
        // before it and after it.
        ref var state = ref _slots[slot];
        var memory = GetBlock(slot);
        read[..Math.Min(first, state.ValidFrom)].CopyTo(memory);
        if (first < state.ValidFrom)
        {
            memory[first..state.ValidFrom].Clear();
        }

        if (first > state.ValidTo)
        {
            read[state.ValidTo..first].CopyTo(memory[state.ValidTo..]);
            state.ValidTo = (ushort)first;
        }

        state.ValidFrom = 0;
        return slot;
    }

    // A slot for a block that is not held: one never used while there is
    // one, and then the next that has not been used since the hand last
    // passed it, written out first where it holds what the file has not.
    private int Take(nint block)
    {
        int slot;
        if (_used < _blocks.Length)
        {
            slot = _used++;
            _pages[slot >> 2] ??= ArrayPool<byte>.Shared.Rent(PageSize);
        }
        else
        {
            while (true)
            {
                slot = _hand;
                _hand = _hand + 1 == _blocks.Length ? 0 : _hand + 1;
                if (_blocks[slot] == Empty)
                {
                    break;
                }

                ref var state = ref _slots[slot];
                if (state.IsReferenced)
                {
                    state.IsReferenced = false;
                    continue;
                }

                if (state.IsDirty)
                {
                    WriteOut(slot);
                }

                _index?.Remove(_blocks[slot]);
                break;
            }
        }

        _blocks[slot] = block;
        _slots[slot] = new Slot { IsReferenced = true };
        _index?.Add(block, slot);
        return slot;
    }

    private void Drop(int slot)
    {
        _index?.Remove(_blocks[slot]);
        _blocks[slot] = Empty;
        _slots[slot] = default;
    }

    // Writes what a slot holds that the file has not, and with it what
    // the blocks beside it in the file hold so, in one call: a file filled
    // from its start to its end is written a run at a time.
    private void WriteOut(int slot)
    {
        var firstBlock = _blocks[slot];
        var lastBlock = firstBlock;
        var firstSlot = slot;
        var lastSlot = slot;
        var count = 1;
        while (count < LongestRun && _slots[firstSlot].DirtyFrom == 0
            && FindQuietly(firstBlock - 1) is >= 0 and var before && _slots[before].IsDirty && _slots[before].DirtyTo == BlockSize)
        {
            firstSlot = before;
            firstBlock--;
            count++;
        }

        while (count < LongestRun && _slots[lastSlot].DirtyTo == BlockSize
            && FindQuietly(lastBlock + 1) is >= 0 and var after && _slots[after].IsDirty && _slots[after].DirtyFrom == 0)
        {
            lastSlot = after;
            lastBlock++;
            count++;
        }

        var from = _slots[firstSlot].DirtyFrom;
        var offset = ((long)firstBlock << BlockShift) + from;
        if (count == 1)
        {
            _inner.Write(offset, GetBlock(slot)[from.._slots[slot].DirtyTo]);
            _slots[slot].DirtyFrom = _slots[slot].DirtyTo = 0;
            return;
        }

        Span<byte> run = stackalloc byte[LongestRun * BlockSize];
        var length = 0;
        for (var block = firstBlock; block <= lastBlock; block++)
        {
            var held = block == firstBlock ? firstSlot : block == lastBlock ? lastSlot : FindQuietly(block);
            ref var state = ref _slots[held];
            var bytes = GetBlock(held)[state.DirtyFrom..state.DirtyTo];
            bytes.CopyTo(run[length..]);
            length += bytes.Length;
            state.DirtyFrom = state.DirtyTo = 0;
        }

        _inner.Write(offset, run[..length]);
    }

    private void WriteOutAll()
    {
        for (var slot = 0; slot < _used; slot++)
        {
            if (_blocks[slot] != Empty && _slots[slot].IsDirty)
            {
                WriteOut(slot);
            }
        }
    }

    // What is held of a part of the file that the file has not, written.
    private void WriteOutRange(long offset, int length)
    {
        var first = offset >> BlockShift;
        var last = (offset + Math.Max(length, 1) - 1) >> BlockShift;
        for (var slot = 0; slot < _used; slot++)
        {
            if (_blocks[slot] >= first && _blocks[slot] <= last && _slots[slot].IsDirty)
            {
                WriteOut(slot);
            }
        }
    }

    private void DropRange(long offset, long end)
    {
        var first = offset >> BlockShift;
        var last = (end - 1) >> BlockShift;
        for (var slot = 0; slot < _used; slot++)
        {
            if (_blocks[slot] >= first && _blocks[slot] <= last)
            {
                Drop(slot);
            }
        }
    }

    // What a slot holds of its block: the bytes from one place in it to
    // another, and of those the ones the file has not been given.
    private struct Slot
    {
        public ushort ValidFrom;
        public ushort ValidTo;
        public ushort DirtyFrom;
        public ushort DirtyTo;
        public bool IsReferenced;

        public readonly bool IsDirty => DirtyTo > DirtyFrom;
    }
}
