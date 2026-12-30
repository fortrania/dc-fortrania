namespace Fortrania.Runtime.Tests;

/// <summary>
/// A file in memory that counts the reads and writes made of it and keeps
/// where each write was, for tests of what stands in front of a file.
/// </summary>
internal sealed class CountingFile : FortranFile
{
    private byte[] _bytes = [];
    private long _length;

    public int Reads { get; private set; }

    public List<(long Offset, int Length)> Writes { get; } = [];

    public bool IsDisposed { get; private set; }

    public override long Length => _length;

    public override bool CanWrite => true;

    public byte[] ToArray() => _bytes.AsSpan(0, (int)_length).ToArray();

    public override int Read(long offset, Span<byte> buffer)
    {
        Reads++;
        var count = (int)Math.Clamp(_length - offset, 0, buffer.Length);
        _bytes.AsSpan((int)Math.Min(offset, _length), count).CopyTo(buffer);
        return count;
    }

    public override void Write(long offset, ReadOnlySpan<byte> buffer)
    {
        Writes.Add((offset, buffer.Length));
        Grow(offset + buffer.Length);
        buffer.CopyTo(_bytes.AsSpan((int)offset));
    }

    public override void Truncate(long length)
    {
        if (length < _length)
        {
            _bytes.AsSpan((int)length, (int)(_length - length)).Clear();
            _length = length;
        }
        else
        {
            Grow(length);
        }
    }

    protected override void Dispose(bool disposing) => IsDisposed = true;

    // Longer, with zeros in what is new, as a file on disk is.
    private void Grow(long length)
    {
        if (length > _bytes.Length)
        {
            Array.Resize(ref _bytes, (int)Math.Max(length, _bytes.Length * 2L));
        }

        _length = Math.Max(_length, length);
    }
}
