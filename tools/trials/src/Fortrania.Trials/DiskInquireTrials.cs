using System.Runtime.CompilerServices;
using System.Text;
using BenchmarkDotNet.Attributes;
using Fortrania.Runtime;

namespace Fortrania.Trials;

/// <summary>
/// What it costs an <c>INQUIRE</c> of a file on the disk by its name to
/// have the operating system say which file the name is, of a file that
/// is there and of a name no file has, each against the same with files
/// known by their names. A program that asks of every file before it
/// opens it pays it each time.
/// </summary>
/// <remarks>
/// A unit is connected to another file throughout, as one nearly always
/// is: a name is held against the files that are open, which is what has
/// the system asked. The files are real ones, in a folder of the system's
/// for temporary files, so the figures are this machine's disk and system
/// as much as the runtime.
/// </remarks>
[SkipLocalsInit]
public unsafe class DiskInquireTrials : IDisposable
{
    private const int Unit = 11;
    private const int RecordLength = 64;

    private static readonly FortranProgramUnit Asker = ProgramUnitTrials.ProgramUnits.READER.Value;

    private string? _folder;
    private byte[] _there = [];
    private byte[] _missing = [];
    private FortranIOContext? _byName;
    private FortranIOContext? _bySystem;

    [GlobalSetup]
    public void Open()
    {
        _folder = Path.Combine(Path.GetTempPath(), "fortrania-trials-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_folder);
        var open = Path.Combine(_folder, "open.bin");
        var there = Path.Combine(_folder, "there.bin");
        File.WriteAllBytes(open, new byte[4 * RecordLength]);
        File.WriteAllBytes(there, new byte[4 * RecordLength]);
        _there = Encoding.UTF8.GetBytes(there);
        _missing = Encoding.UTF8.GetBytes(Path.Combine(_folder, "missing.bin"));
        _byName = Make(new FortranIOOptions { DefaultProvider = nameof(DiskFileProvider), UseSystemFileIdentity = false }, open);
        _bySystem = Make(new FortranIOOptions { DefaultProvider = nameof(DiskFileProvider) }, open);
    }

    [GlobalCleanup]
    public void Dispose()
    {
        _byName?.Dispose();
        _byName = null;
        _bySystem?.Dispose();
        _bySystem = null;
        if (_folder is not null && Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }

        GC.SuppressFinalize(this);
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = TrialConfig.Repeats)]
    public long InquireAboutAFile() => Inquire(_byName!, _there);

    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public long InquireAboutAFileOnceMore() => Inquire(_byName!, _there);

    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public long InquireAboutAFileKnownBySystem() => Inquire(_bySystem!, _there);

    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public long InquireAboutNoFile() => Inquire(_byName!, _missing);

    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public long InquireAboutNoFileKnownBySystem() => Inquire(_bySystem!, _missing);

    private static FortranIOContext Make(FortranIOOptions options, string open)
    {
        var io = new FortranIOContext(new FortranIO(options, FortranHeap.Native, [new DiskFileProvider()]));
        io.Require(io.Open(Asker, Unit, file: Encoding.UTF8.GetBytes(open), status: "OLD"u8, access: "DIRECT"u8, recl: RecordLength));
        return io;
    }

    private static long Inquire(FortranIOContext io, byte[] name)
    {
        long sum = 0;
        for (var repeat = 0; repeat < TrialConfig.Repeats; repeat++)
        {
            int exists;
            sum += io.InquireFile(Asker, name, exist: &exists);
            sum += exists;
        }

        return sum;
    }
}
