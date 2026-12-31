// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.ExceptionServices;
using System.Threading;

namespace Fortrania.Runtime;

/// <content>
/// The buffers of the disk's files: one for each file that is given one,
/// which every unit on that file reads and writes through, of whichever
/// context, so that each sees at once what another wrote.
/// </content>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
sealed unsafe partial class FortranIO
{
    // The files that have a buffer, by provider and identity and not by
    // rule: two rules that take one file give its units one buffer, of the
    // size the rule of the first to open it said. Read and changed under
    // the lock.
    private readonly Lock _buffersLock = new();
    private readonly Dictionary<FileKey, SharedBuffer> _buffers = [];

    // How many units were let go of by the collector and never closed,
    // since they were last looked for: their contexts were dropped and not
    // disposed. A unit's finalizer counts and does nothing else; what the
    // unit had is given up by whoever next opens or closes a file here.
    private int _abandoned;

    /// <summary>
    /// Writes to where each file is what is held of it here that has not
    /// reached it: the buffers of the disk's files, and what was written to
    /// a file held in memory, of every context that has a file through
    /// this <see cref="FortranIO"/>.
    /// </summary>
    /// <remarks>
    /// It is for a host that wants its files whole at a moment of its
    /// choosing, for another program to read, say. It waits for each
    /// file's turn, so it is not for every statement: a context's own
    /// <see cref="FortranIOContext.Flush()"/> writes that context's files.
    /// </remarks>
    public void Flush()
    {
        SharedBuffer[] buffers;
        lock (_buffersLock)
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            ReleaseAbandoned();
            buffers = [.. _buffers.Values];
        }

        foreach (var buffer in buffers)
        {
            buffer.Flush();
        }

        lock (_sharedLock)
        {
            foreach (var file in _live)
            {
                file.Flush();
            }
        }
    }

    // Whether a file is read and written through a buffer of this
    // FortranIO's: one of the disk's that is given a buffer and has
    // nothing else held of it. A scratch file is no other unit's, and has
    // its provider's buffer to itself.
    private static bool HasSharedBuffer(IFortranFileProvider provider, in FortranFileRequest request) =>
        request.Treatment.BufferSize > 0
        && request.Treatment.MemoryMode == FortranFileMemoryMode.None
        && provider is IFortranFileHandleProvider
        && request.Status != FortranFileStatus.Scratch
        && request.Name.Length > 0;

    // A unit of the one buffer of a file, which every unit on that file
    // has. The first to open the file opens it as its OPEN says; one that
    // comes to a file already held finds it there, and does to what is
    // held what its OPEN says of a file that is there. A file that was
    // opened first, to be asked which file it is, is the one behind a new
    // buffer, and is disposed where the file has a buffer already.
    private BufferedUnit OpenBuffered(Connection connection, bool writes, FortranFile? early = null)
    {
        var provider = connection.Provider;
        ref readonly var request = ref connection.Request;
        var key = new FileKey(provider, connection.Identity);
        var plain = request with { Treatment = request.Treatment with { BufferSize = 0 } };
        lock (_buffersLock)
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            ReleaseAbandoned();
            if (!_buffers.TryGetValue(key, out var buffer))
            {
                var file = early is null ? provider.Open(in plain) : Replaced(early, in request);
                buffer = new SharedBuffer(this, key, new BlockBufferedFile(file, request.Treatment.BufferSize), file.CanWrite);
                _buffers[key] = buffer;
            }
            else
            {
                buffer.Reopen(provider, in plain, writes);
                early?.Dispose();
            }

            buffer.Users++;
            return new BufferedUnit(buffer, writes && buffer.CanWrite) { ByteOrder = request.Treatment.ByteOrder };
        }
    }

    // A unit is closed: what is held of its file goes to where the file
    // is, and with the last unit the buffer and the file behind it go.
    private void Release(SharedBuffer buffer)
    {
        lock (_buffersLock)
        {
            ReleaseAbandoned();
            Disconnect(buffer);
        }
    }

    // Under the lock. The file is written whatever else happens, and is
    // let go with its last unit whether or not the writing threw.
    private void Disconnect(SharedBuffer buffer)
    {
        if (--buffer.Users > 0)
        {
            buffer.Flush();
            return;
        }

        if (_buffers.TryGetValue(buffer.Key, out var current) && ReferenceEquals(current, buffer))
        {
            _buffers.Remove(buffer.Key);
        }

        buffer.Dispose();
    }

    // A file that is deleted is no longer the one its name stands for: a
    // unit that still has it keeps what it has, and the next to open the
    // name finds no buffer.
    private void ForgetBuffer(Connection connection, in FortranFileRequest request)
    {
        if (!HasSharedBuffer(connection.Provider, in request))
        {
            return;
        }

        var key = new FileKey(connection.Provider, connection.Identity);
        lock (_buffersLock)
        {
            _buffers.Remove(key);
        }
    }

    // Under the lock. Gives up what units the collector let go of had, on
    // the thread of whoever is here and not on the collector's, which has
    // nobody to tell of a file that cannot be written.
    private void ReleaseAbandoned()
    {
        if (Volatile.Read(ref _abandoned) == 0)
        {
            return;
        }

        Interlocked.Exchange(ref _abandoned, 0);
        List<SharedBuffer>? left = null;
        foreach (var buffer in _buffers.Values)
        {
            if (buffer.TakeAbandoned() > 0)
            {
                (left ??= []).Add(buffer);
            }
        }

        if (left is null)
        {
            return;
        }

        ExceptionDispatchInfo? thrown = null;
        foreach (var buffer in left)
        {
            try
            {
                // One unit of it is counted off here; the rest were by
                // TakeAbandoned.
                Disconnect(buffer);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                thrown ??= ExceptionDispatchInfo.Capture(exception);
            }
        }

        thrown?.Throw();
    }

    // Under the lock of the files held, at the end: every buffer written
    // and let go.
    private SharedBuffer[] TakeBuffers()
    {
        lock (_buffersLock)
        {
            SharedBuffer[] buffers = [.. _buffers.Values];
            _buffers.Clear();
            return buffers;
        }
    }

    // One file's buffer and the file behind it, which all the units on
    // the file read and write through, one at a time.
    private sealed class SharedBuffer(FortranIO io, FileKey key, BlockBufferedFile blocks, bool canWrite) : IDisposable
    {
        private readonly Lock _gate = new();
        private int _abandoned;

        public FortranIO IO => io;

        public FileKey Key => key;

        public bool CanWrite { get; private set; } = canWrite;

        public bool CanCallBack => blocks.CanCallBack;

        // How many units have it, counted under the FortranIO's lock.
        public int Users { get; set; }

        public long Length
        {
            get
            {
                lock (_gate)
                {
                    return blocks.Length;
                }
            }
        }

        // What an OPEN of a file that is held already does to it: a file
        // that was to be new is there, one to be replaced is emptied, and
        // one that was only read so far is opened again to be written
        // where this unit writes.
        public void Reopen(IFortranFileProvider provider, in FortranFileRequest request, bool writes)
        {
            if (request.Status == FortranFileStatus.New)
            {
                throw new IOException($"The file {request.Name} is there already, and was to be opened as new.");
            }

            lock (_gate)
            {
                if (writes && !CanWrite)
                {
                    var file = provider.Open(request with { Status = FortranFileStatus.Old });
                    blocks.Rebase(file);
                    CanWrite = file.CanWrite;
                }

                if (request.Status == FortranFileStatus.Replace)
                {
                    blocks.Truncate(0);
                }
            }
        }

        public int Read(long offset, Span<byte> buffer)
        {
            lock (_gate)
            {
                return blocks.Read(offset, buffer);
            }
        }

        public void Write(long offset, ReadOnlySpan<byte> buffer)
        {
            lock (_gate)
            {
                blocks.Write(offset, buffer);
            }
        }

        public void Truncate(long length)
        {
            lock (_gate)
            {
                blocks.Truncate(length);
            }
        }

        public void Flush()
        {
            lock (_gate)
            {
                blocks.Flush();
            }
        }

        // Called by the collector's thread, for a unit nobody closed.
        public void Abandon()
        {
            Interlocked.Increment(ref _abandoned);
            Interlocked.Increment(ref io._abandoned);
        }

        // Under the FortranIO's lock: how many units of it the collector
        // let go of, all but one of them counted off here, so that the one
        // left is counted off as a unit that is closed is.
        public int TakeAbandoned()
        {
            var abandoned = Interlocked.Exchange(ref _abandoned, 0);
            if (abandoned > 1)
            {
                Users -= abandoned - 1;
            }

            return abandoned;
        }

        public void Dispose()
        {
            lock (_gate)
            {
                blocks.Dispose();
            }
        }
    }

    // One connection to a file that is read and written through a buffer.
    private sealed class BufferedUnit(SharedBuffer shared, bool canWrite) : FortranFile
    {
        private int _isReleased;

        // A unit nobody closed, whose context was dropped: it is counted,
        // and what it had is given up by whoever is next at the FortranIO.
        ~BufferedUnit()
        {
            if (Interlocked.Exchange(ref _isReleased, 1) == 0)
            {
                shared.Abandon();
            }
        }

        public override long Length => shared.Length;

        public override bool CanWrite => canWrite;

        public override bool HasOtherConnections => shared.Users > 1;

        internal override bool CanCallBack => shared.CanCallBack;

        public override int Read(long offset, Span<byte> buffer) => shared.Read(offset, buffer);

        public override void Write(long offset, ReadOnlySpan<byte> buffer)
        {
            if (!canWrite)
            {
                throw new UnauthorizedAccessException("The file is one of those only read.");
            }

            shared.Write(offset, buffer);
        }

        public override void Truncate(long length)
        {
            if (!canWrite)
            {
                throw new UnauthorizedAccessException("The file is one of those only read.");
            }

            shared.Truncate(length);
        }

        public override void Flush() => shared.Flush();

        protected override void Dispose(bool disposing)
        {
            if (disposing && Interlocked.Exchange(ref _isReleased, 1) == 0)
            {
                shared.IO.Release(shared);
            }
        }
    }
}
