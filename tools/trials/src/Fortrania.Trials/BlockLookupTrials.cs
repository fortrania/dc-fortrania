using System.Runtime.CompilerServices;
using BenchmarkDotNet.Attributes;
using Fortrania.Runtime;

namespace Fortrania.Trials;

/// <summary>
/// What it costs a file with a buffer to find the block a read asks for,
/// by how many blocks it holds: up to some number it looks through their
/// numbers, which lie side by side, and past it it finds them by a
/// table. Each read here asks for another block than the one before, so
/// that none is found where the last one was, and every block is held:
/// nothing is read from the file behind.
/// </summary>
/// <remarks>
/// It says where the number is to stand: where looking through the
/// largest number of blocks still looked through costs more than the
/// table does for the next size, the number is too large.
/// </remarks>
[SkipLocalsInit]
public class BlockLookupTrials : IDisposable
{
    private const int Block = 1024;

    private readonly Dictionary<int, BlockBufferedFile> _files = [];

    [GlobalSetup]
    public void Open()
    {
        Span<byte> filled = stackalloc byte[Block];
        filled.Fill(1);
        foreach (var blocks in (int[])[16, 32, 64, 128, 1024])
        {
            var file = new BlockBufferedFile(FortranFile.Null, blocks * Block);
            for (var block = 0; block < blocks; block++)
            {
                file.Write(block * Block, filled);
            }

            _files[blocks] = file;
        }
    }

    [GlobalCleanup]
    public void Dispose()
    {
        foreach (var file in _files.Values)
        {
            file.Dispose();
        }

        _files.Clear();
        GC.SuppressFinalize(this);
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = TrialConfig.Repeats)]
    public int ReadAmong16Blocks() => Read(16);

    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public int ReadAmong16BlocksOnceMore() => Read(16);

    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public int ReadAmong32Blocks() => Read(32);

    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public int ReadAmong64Blocks() => Read(64);

    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public int ReadAmong128Blocks() => Read(128);

    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public int ReadAmong1024Blocks() => Read(1024);

    private int Read(int blocks)
    {
        var file = _files[blocks];
        Span<byte> read = stackalloc byte[8];
        var sum = 0;
        for (var repeat = 0; repeat < TrialConfig.Repeats; repeat++)
        {
            // A step that has no part in common with the number of
            // blocks, so every block is come to and none twice in a row.
            sum += file.Read((long)((repeat * 7) % blocks) * Block, read) + read[0];
        }

        return sum;
    }
}
