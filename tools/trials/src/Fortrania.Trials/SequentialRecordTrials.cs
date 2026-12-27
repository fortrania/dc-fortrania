using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using BenchmarkDotNet.Attributes;
using Fortrania.Runtime;

namespace Fortrania.Trials;

/// <summary>
/// What an unformatted record costs in sequence, with its length before
/// and after it, against the same record by number, which has neither: a
/// run of records read, and a run written, each record two items.
/// </summary>
/// <remarks>
/// The files are kept in memory, so the figures are the runtime's and no
/// disk's. A run in sequence begins by rewinding its unit, once for every
/// 64 records. The second read by number is the control: it is the
/// baseline's own code, and what it differs by is what where the compiled
/// code lies is worth here.
/// </remarks>
[SkipLocalsInit]
public unsafe class SequentialRecordTrials : IDisposable
{
    private const int ByNumber = 11;
    private const int InSequence = 12;
    private const int RecordLength = 64;
    private const int FirstItem = 8;

    private static readonly FortranProgramUnit Caller = ProgramUnitTrials.ProgramUnits.READER.Value;

    private FortranIOContext? _io;
    private byte* _record;

    [GlobalSetup]
    public void Open()
    {
        _record = (byte*)NativeMemory.AlignedAlloc(RecordLength, 64);
        new Span<byte>(_record, RecordLength).Fill((byte)'x');
        _io = new FortranIOContext(new FortranIO(new FortranIOOptions { DefaultProvider = nameof(MemoryFileProvider) }, FortranHeap.Native, [new MemoryFileProvider(FortranHeap.Native)]));
        _io.Require(_io.Open(Caller, ByNumber, file: "numbered"u8, access: "DIRECT"u8, recl: RecordLength));
        _io.Require(_io.Open(Caller, InSequence, file: "sequence"u8, form: "UNFORMATTED"u8));
        WriteRecordsByNumber();
        WriteRecordsInSequence();
    }

    [GlobalCleanup]
    public void Dispose()
    {
        _io?.Dispose();
        _io = null;
        NativeMemory.AlignedFree(_record);
        _record = null;
        GC.SuppressFinalize(this);
    }

    [BenchmarkCategory("Read")]
    [Benchmark(Baseline = true, OperationsPerInvoke = TrialConfig.Repeats)]
    public int ReadRecordsByNumber() => ReadByNumber();

    [BenchmarkCategory("Read")]
    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public int ReadRecordsByNumberOnceMore() => ReadByNumber();

    [BenchmarkCategory("Read")]
    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public int ReadRecordsInSequence()
    {
        var io = _io!;
        var sum = io.Rewind(Caller, InSequence);
        for (var repeat = 0; repeat < TrialConfig.Repeats; repeat++)
        {
            var reader1 = io.BeginUnformattedRead(Caller, InSequence);
            reader1.Read(_record, FirstItem, 8);
            reader1.Read(_record + FirstItem, RecordLength - FirstItem, 1);
            sum += reader1.End() + _record[0];
        }

        return sum;
    }

    [BenchmarkCategory("Write")]
    [Benchmark(Baseline = true, OperationsPerInvoke = TrialConfig.Repeats)]
    public int WriteRecordsByNumber()
    {
        var io = _io!;
        var sum = 0;
        for (var repeat = 0; repeat < TrialConfig.Repeats; repeat++)
        {
            _record[0] = (byte)(repeat & 7);
            var writer2 = io.BeginUnformattedWrite(Caller, ByNumber, repeat + 1);
            writer2.Write(_record, FirstItem, 8);
            writer2.Write(_record + FirstItem, RecordLength - FirstItem, 1);
            sum += writer2.End();
        }

        return sum;
    }

    [BenchmarkCategory("Write")]
    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public int WriteRecordsInSequence()
    {
        var io = _io!;
        var sum = io.Rewind(Caller, InSequence);
        for (var repeat = 0; repeat < TrialConfig.Repeats; repeat++)
        {
            _record[0] = (byte)(repeat & 7);
            var writer3 = io.BeginUnformattedWrite(Caller, InSequence);
            writer3.Write(_record, FirstItem, 8);
            writer3.Write(_record + FirstItem, RecordLength - FirstItem, 1);
            sum += writer3.End();
        }

        return sum;
    }

    private int ReadByNumber()
    {
        var io = _io!;
        var sum = 0;
        for (var repeat = 0; repeat < TrialConfig.Repeats; repeat++)
        {
            var reader4 = io.BeginUnformattedRead(Caller, ByNumber, repeat + 1);
            reader4.Read(_record, FirstItem, 8);
            reader4.Read(_record + FirstItem, RecordLength - FirstItem, 1);
            sum += reader4.End() + _record[0];
        }

        return sum;
    }
}
