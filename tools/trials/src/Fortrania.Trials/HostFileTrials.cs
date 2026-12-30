using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using BenchmarkDotNet.Attributes;
using Fortrania.Runtime;

namespace Fortrania.Trials;

/// <summary>
/// What suspending the call scope around a host's file costs a statement:
/// a line written, and a record written and read by its number, on a
/// file of a host's that the context calls with its call scope suspended,
/// against the same file called as the runtime's own are, with nothing
/// around the call. <c>docs/design/runtime.md</c> has why a host's file
/// is called so.
/// </summary>
/// <remarks>
/// The two files are of one class, which keeps its bytes in an array and
/// says by a setting whether it may call back; the runtime's own files
/// say that they do not, and nobody else can. Each has a context of its
/// own, since only a context has a call scope to suspend. Records of 64
/// bytes are read here and there over a file of 64 KB and written in
/// sequence from its start; a line is 48 characters, and its unit is
/// rewound once for every 64. The second run of the file with nothing
/// around its calls is the control.
/// </remarks>
[SkipLocalsInit]
public unsafe class HostFileTrials : IDisposable
{
    private const int LineUnit = 11;
    private const int RecordUnit = 12;
    private const int LineLength = 48;
    private const int RecordLength = 64;
    private const int RecordCount = 1024;
    private const string RecordFile = "records";

    private static readonly FortranProgramUnit Caller = ProgramUnitTrials.ProgramUnits.READER.Value;

    private FortranIO? _plainIO;
    private FortranIO? _suspendingIO;
    private FortranContext? _plain;
    private FortranContext? _suspending;
    private byte* _record;

    [GlobalSetup]
    public void Open()
    {
        _record = (byte*)NativeMemory.AlignedAlloc(RecordLength, 64);
        new Span<byte>(_record, RecordLength).Fill((byte)'x');
        (_plainIO, _plain) = Open(canCallBack: false);
        (_suspendingIO, _suspending) = Open(canCallBack: true);
    }

    [GlobalCleanup]
    public void Dispose()
    {
        _plain?.Dispose();
        _suspending?.Dispose();
        _plainIO?.Dispose();
        _suspendingIO?.Dispose();
        (_plain, _suspending, _plainIO, _suspendingIO) = (null, null, null, null);
        NativeMemory.AlignedFree(_record);
        _record = null;
        GC.SuppressFinalize(this);
    }

    [BenchmarkCategory("WriteLine")]
    [Benchmark(Baseline = true, OperationsPerInvoke = TrialConfig.Repeats)]
    public int WriteLines() => WriteLines(_plain!.IO);

    [BenchmarkCategory("WriteLine")]
    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public int WriteLinesOnceMore() => WriteLines(_plain!.IO);

    [BenchmarkCategory("WriteLine")]
    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public int WriteLinesSuspendingTheCallScope() => WriteLines(_suspending!.IO);

    [BenchmarkCategory("WriteRecord")]
    [Benchmark(Baseline = true, OperationsPerInvoke = TrialConfig.Repeats)]
    public int WriteRecords() => WriteRecords(_plain!.IO);

    [BenchmarkCategory("WriteRecord")]
    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public int WriteRecordsOnceMore() => WriteRecords(_plain!.IO);

    [BenchmarkCategory("WriteRecord")]
    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public int WriteRecordsSuspendingTheCallScope() => WriteRecords(_suspending!.IO);

    [BenchmarkCategory("ReadRecord")]
    [Benchmark(Baseline = true, OperationsPerInvoke = TrialConfig.Repeats)]
    public int ReadRecords() => ReadRecords(_plain!.IO);

    [BenchmarkCategory("ReadRecord")]
    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public int ReadRecordsOnceMore() => ReadRecords(_plain!.IO);

    [BenchmarkCategory("ReadRecord")]
    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public int ReadRecordsSuspendingTheCallScope() => ReadRecords(_suspending!.IO);

    private static (FortranIO IO, FortranContext Context) Open(bool canCallBack)
    {
        var shared = new FortranIO(new FortranIOOptions { DefaultProvider = nameof(HostProvider) }, FortranHeap.Native, [new HostProvider(canCallBack)]);
        var context = new FortranContext(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, shared);
        context.IO.Require(context.IO.Open(Caller, LineUnit, file: "lines"u8));
        context.IO.Require(context.IO.Open(Caller, RecordUnit, file: "records"u8, access: "DIRECT"u8, recl: RecordLength));
        return (shared, context);
    }

    private int WriteLines(FortranIOContext io)
    {
        var sum = io.Rewind(Caller, LineUnit);
        for (var repeat = 0; repeat < TrialConfig.Repeats; repeat++)
        {
            _record[0] = (byte)('0' + (repeat & 7));
            var writer1 = io.BeginFormattedWrite(Caller, LineUnit, "(A)"u8);
            writer1.Write(_record, LineLength);
            sum += writer1.End();
        }

        return sum;
    }

    // Each record is written with the first byte it had, which is what the
    // reads look at.
    private int WriteRecords(FortranIOContext io)
    {
        var sum = 0;
        for (var repeat = 0; repeat < TrialConfig.Repeats; repeat++)
        {
            _record[0] = (byte)(repeat & 7);
            var writer2 = io.BeginUnformattedWrite(Caller, RecordUnit, (repeat & (RecordCount - 1)) + 1);
            writer2.Write(_record, RecordLength, 1);
            sum += writer2.End();
        }

        return sum;
    }

    private int ReadRecords(FortranIOContext io)
    {
        var sum = 0;
        for (var repeat = 0; repeat < TrialConfig.Repeats; repeat++)
        {
            var reader3 = io.BeginUnformattedRead(Caller, RecordUnit, 1 + ((repeat * 17) & (RecordCount - 1)));
            reader3.Read(_record, RecordLength, 1);
            sum += reader3.End() + _record[0];
        }

        return sum;
    }

    // A host's provider with one kind of file, which is there whatever
    // its name is.
    private sealed class HostProvider(bool canCallBack) : IFortranFileProvider
    {
        public bool Exists(in FortranFileRequest request) => true;

        public FortranFileIdentity Identify(in FortranFileRequest request) => new(request.Name);

        public FortranFile Open(in FortranFileRequest request) =>
            new HostFile(canCallBack, request.Name == RecordFile ? RecordLength * RecordCount : 0);

        public void Delete(in FortranFileRequest request)
        {
        }
    }

    // A file as a host would write one, its bytes in an array, the file
    // of records as long as it is to be from the start with the first
    // byte of each record as the writes leave it.
    private sealed class HostFile : FortranFile
    {
        private readonly bool _canCallBack;
        private byte[] _bytes;
        private long _length;

        public HostFile(bool canCallBack, int length)
        {
            _canCallBack = canCallBack;
            _bytes = new byte[Math.Max(length, 4096)];
            _length = length;
            for (var record = 0; record < length / RecordLength; record++)
            {
                _bytes[record * RecordLength] = (byte)(record & 7);
            }
        }

        public override long Length => _length;

        public override bool CanWrite => true;

        internal override bool CanCallBack => _canCallBack;

        public override int Read(long offset, Span<byte> buffer)
        {
            var count = (int)Math.Clamp(_length - offset, 0, buffer.Length);
            _bytes.AsSpan((int)offset, count).CopyTo(buffer);
            return count;
        }

        public override void Write(long offset, ReadOnlySpan<byte> buffer)
        {
            var end = offset + buffer.Length;
            if (end > _bytes.Length)
            {
                Array.Resize(ref _bytes, (int)Math.Max(end, _bytes.Length * 2L));
            }

            buffer.CopyTo(_bytes.AsSpan((int)offset));
            _length = Math.Max(_length, end);
        }

        public override void Truncate(long length) => _length = Math.Min(_length, length);

        protected override void Dispose(bool disposing)
        {
        }
    }
}
