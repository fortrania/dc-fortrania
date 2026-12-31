using System.Runtime.CompilerServices;
using System.Text;
using BenchmarkDotNet.Attributes;
using Fortrania.Runtime;

namespace Fortrania.Trials;

/// <summary>
/// What it costs an <c>OPEN</c> and a <c>CLOSE</c> of a file on the disk
/// to have the operating system say which file it is, and to have the
/// file's buffer, each against the same with the file known by its name
/// and given no buffer. A program that opens a file for every piece of
/// work it does pays it each time.
/// </summary>
/// <remarks>
/// The file is a real one, in a folder of the system's for temporary
/// files, so the figures are this machine's disk and system as much as
/// the runtime.
/// </remarks>
[SkipLocalsInit]
public unsafe class DiskOpenCloseTrials : IDisposable
{
    private const int Unit = 11;
    private const int RecordLength = 64;

    private static readonly FortranProgramUnit Opener = ProgramUnitTrials.ProgramUnits.READER.Value;

    private string? _folder;
    private byte[] _name = [];
    private FortranIOContext? _byName;
    private FortranIOContext? _bySystem;
    private FortranIOContext? _asUnlessSet;

    [GlobalSetup]
    public void Open()
    {
        _folder = Path.Combine(Path.GetTempPath(), "fortrania-trials-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_folder);
        var path = Path.Combine(_folder, "kernel.bin");
        File.WriteAllBytes(path, new byte[4 * RecordLength]);
        _name = Encoding.UTF8.GetBytes(path);
        _byName = Make(new FortranIOOptions { DefaultProvider = nameof(DiskFileProvider), UseSystemFileIdentity = false, BufferSize = 0 });
        _bySystem = Make(new FortranIOOptions { DefaultProvider = nameof(DiskFileProvider), BufferSize = 0 });
        _asUnlessSet = Make(new FortranIOOptions { DefaultProvider = nameof(DiskFileProvider) });
    }

    [GlobalCleanup]
    public void Dispose()
    {
        _byName?.Dispose();
        _byName = null;
        _bySystem?.Dispose();
        _bySystem = null;
        _asUnlessSet?.Dispose();
        _asUnlessSet = null;
        if (_folder is not null && Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }

        GC.SuppressFinalize(this);
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = TrialConfig.Repeats)]
    public long OpenAndClose() => OpenAndClose(_byName!);

    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public long OpenAndCloseOnceMore() => OpenAndClose(_byName!);

    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public long OpenAndCloseKnownBySystem() => OpenAndClose(_bySystem!);

    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public long OpenAndCloseKnownBySystemWithBuffer() => OpenAndClose(_asUnlessSet!);

    private static FortranIOContext Make(FortranIOOptions options) =>
        new(new FortranIO(options, FortranHeap.Native, [new DiskFileProvider()]));

    private long OpenAndClose(FortranIOContext io)
    {
        long sum = 0;
        for (var repeat = 0; repeat < TrialConfig.Repeats; repeat++)
        {
            sum += io.Open(Opener, Unit, file: _name, status: "OLD"u8, access: "DIRECT"u8, recl: RecordLength);
            sum += io.Close(Opener, Unit);
        }

        return sum;
    }
}
