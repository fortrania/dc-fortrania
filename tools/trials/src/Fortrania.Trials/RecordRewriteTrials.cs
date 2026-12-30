using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using BenchmarkDotNet.Attributes;
using Fortrania.Runtime;

namespace Fortrania.Trials;

/// <summary>
/// What a buffer is worth to a file a program fills as the reference
/// sources' files are filled: the last record read, changed and written
/// back some thirteen times before the next is begun, with a record at
/// the start of the file read and written whenever one is. A
/// <c>FortranIO</c> with <c>BufferSize</c> set, against the same with
/// none, which reads and writes every record with a call to the system.
/// </summary>
/// <remarks>
/// The files are real ones, in a folder of the system's for temporary
/// files, so the figures are this machine's disk as much as the runtime.
/// The record being filled moves through 64 records and begins again, so
/// that the file does not grow with the length of a run.
/// </remarks>
[SkipLocalsInit]
public unsafe class RecordRewriteTrials : IDisposable
{
    private const int Unit = 12;
    private const int RecordLength = 1024;
    private const int Filled = 64;
    private const int WritesOfARecord = 13;
    private const int Buffer = 16 * 1024;

    private static readonly FortranProgramUnit Caller = ProgramUnitTrials.ProgramUnits.READER.Value;

    private string? _folder;
    private FortranIOContext? _plain;
    private FortranIOContext? _buffered;
    private byte* _record;

    [GlobalSetup]
    public void Open()
    {
        _folder = Path.Combine(Path.GetTempPath(), "fortrania-trials-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_folder);
        _record = (byte*)NativeMemory.AlignedAlloc(RecordLength, 64);
        new Span<byte>(_record, RecordLength).Fill((byte)'x');
        _plain = Open(new FortranIOOptions { DefaultProvider = nameof(DiskFileProvider) }, "plain");
        _buffered = Open(new FortranIOOptions { DefaultProvider = nameof(DiskFileProvider), BufferSize = Buffer }, "buffered");
    }

    [GlobalCleanup]
    public void Dispose()
    {
        _plain?.Dispose();
        _plain = null;
        _buffered?.Dispose();
        _buffered = null;
        NativeMemory.AlignedFree(_record);
        _record = null;
        if (_folder is not null && Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }

        GC.SuppressFinalize(this);
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = TrialConfig.Repeats)]
    public int RewriteRecords() => RewriteRecords(_plain!);

    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public int RewriteRecordsOnceMore() => RewriteRecords(_plain!);

    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public int RewriteRecordsWithBuffer() => RewriteRecords(_buffered!);

    private FortranIOContext Open(FortranIOOptions options, string name)
    {
        var io = new FortranIOContext(new FortranIO(options, FortranHeap.Native, [new DiskFileProvider()]));
        io.Require(io.Open(Caller, Unit, file: Encoding.UTF8.GetBytes(Path.Combine(_folder!, name + ".bin")), access: "DIRECT"u8, recl: RecordLength));
        for (var record = 1; record <= Filled + 2; record++)
        {
            io.Require(Write(io, record));
        }

        io.Flush();
        return io;
    }

    private int RewriteRecords(FortranIOContext io)
    {
        var sum = 0;
        for (var repeat = 0; repeat < TrialConfig.Repeats; repeat++)
        {
            // The record being filled, and the one at the start of the
            // file that says how far the filling has come.
            var record = 3 + ((repeat / WritesOfARecord) % Filled);
            if (repeat % WritesOfARecord == 0)
            {
                sum += Read(io, 1) + Write(io, 1);
            }

            sum += Read(io, record);
            _record[repeat & (RecordLength - 1)]++;
            sum += Write(io, record);
        }

        return sum;
    }

    private int Read(FortranIOContext io, int record)
    {
        var reader1 = io.BeginUnformattedRead(Caller, Unit, record);
        reader1.Read(_record, RecordLength, 1);
        return reader1.End();
    }

    private int Write(FortranIOContext io, int record)
    {
        var writer2 = io.BeginUnformattedWrite(Caller, Unit, record);
        writer2.Write(_record, RecordLength, 1);
        return writer2.End();
    }
}
