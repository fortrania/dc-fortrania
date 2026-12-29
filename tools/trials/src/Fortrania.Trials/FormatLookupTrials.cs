using System.Runtime.CompilerServices;
using BenchmarkDotNet.Attributes;
using Fortrania.Runtime;

namespace Fortrania.Trials;

/// <summary>
/// What finding a statement's format costs it: a line of three short
/// texts written by the format a context finds first among the eight it
/// keeps as read, against the same line by the one it finds last, and by
/// a context that keeps none and reads the format at every statement;
/// and by the format given read already, as translated code gives one
/// written in its source, where nothing is looked for.
/// <c>docs/design/emitted-code.md</c>, <em>A format written in the source
/// is read once for its library</em>, has what was found.
/// </summary>
/// <remarks>
/// The eight formats say one thing and differ in where one blank stands,
/// so that each is as long as the others and the search has to look at
/// what a format says: formats of different lengths are told apart
/// sooner. The line is short, three texts of eight characters, so that
/// the search is a part of the statement worth seeing; before a line of
/// numbers it is less. The file is kept in memory. A run begins by
/// rewinding its unit, once for every 64 lines. The second run by the
/// first format is the control.
/// </remarks>
[SkipLocalsInit]
public unsafe class FormatLookupTrials : IDisposable
{
    private const int Unit = 11;
    private const int Length = 8;

    private static readonly FortranProgramUnit Caller = ProgramUnitTrials.ProgramUnits.READER.Value;

    // One format with a blank in each of the eight places it may stand
    // between two of its parts.
    private static readonly byte[][] Formats =
    [
        "( 1X,A,A,A)"u8.ToArray(),
        "(1X ,A,A,A)"u8.ToArray(),
        "(1X, A,A,A)"u8.ToArray(),
        "(1X,A ,A,A)"u8.ToArray(),
        "(1X,A, A,A)"u8.ToArray(),
        "(1X,A,A ,A)"u8.ToArray(),
        "(1X,A,A, A)"u8.ToArray(),
        "(1X,A,A,A )"u8.ToArray(),
    ];

    private readonly byte[] _text = new byte[Length];
    private FortranIOContext? _keeping;
    private FortranIOContext? _keepingNone;

    // Read from a field and filled where it is empty, as the translator
    // writes it for a format of the source.
    private FortranFormatSpecification? _read;

    /// <summary>Gets how many lines the last run wrote without a fault.</summary>
    public int Written { get; private set; }

    [GlobalSetup]
    public void Open()
    {
        _text.AsSpan().Fill((byte)'x');
        _keeping = Open(FortranIOContext.DefaultFormatCacheSize);
        _keepingNone = Open(0);

        // Read in this order, the formats are kept in it: the first is
        // found at once and the last after the seven before it.
        foreach (var format in Formats)
        {
            WriteLines(_keeping, format);
        }
    }

    [GlobalCleanup]
    public void Dispose()
    {
        _keeping?.Dispose();
        _keeping = null;
        _keepingNone?.Dispose();
        _keepingNone = null;
        GC.SuppressFinalize(this);
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = TrialConfig.Repeats)]
    public int WriteByTheFormatFoundFirst() => WriteLines(_keeping!, Formats[0]);

    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public int WriteByTheFormatFoundFirstOnceMore() => WriteLines(_keeping!, Formats[0]);

    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public int WriteByTheFormatFoundLast() => WriteLines(_keeping!, Formats[^1]);

    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public int WriteByAFormatReadEachTime() => WriteLines(_keepingNone!, Formats[0]);

    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public int WriteByTheFormatGivenRead()
    {
        var io = _keeping!;
        var sum = io.Rewind(Caller, Unit);
        fixed (byte* text = _text)
        {
            for (var repeat = 0; repeat < TrialConfig.Repeats; repeat++)
            {
                text[0] = (byte)('0' + (repeat & 7));
                var writer2 = io.BeginFormattedWrite(Caller, Unit, _read ??= FortranFormatSpecification.Parse(Formats[0]));
                writer2.Write(text, Length);
                writer2.Write(text, Length);
                writer2.Write(text, Length);
                sum += writer2.End();
            }
        }

        Written = sum == 0 ? TrialConfig.Repeats : 0;
        return sum;
    }

    private static FortranIOContext Open(int formatCacheSize)
    {
        var io = new FortranIOContext(new FortranIO(new FortranIOOptions { DefaultProvider = nameof(MemoryFileProvider) }, FortranHeap.Native, [new MemoryFileProvider(FortranHeap.Native)]))
        {
            FormatCacheSize = formatCacheSize,
        };
        io.Require(io.Open(Caller, Unit, file: "lines"u8));
        return io;
    }

    private int WriteLines(FortranIOContext io, ReadOnlySpan<byte> format)
    {
        var sum = io.Rewind(Caller, Unit);
        fixed (byte* text = _text)
        {
            for (var repeat = 0; repeat < TrialConfig.Repeats; repeat++)
            {
                text[0] = (byte)('0' + (repeat & 7));
                var writer1 = io.BeginFormattedWrite(Caller, Unit, format);
                writer1.Write(text, Length);
                writer1.Write(text, Length);
                writer1.Write(text, Length);
                sum += writer1.End();
            }
        }

        Written = sum == 0 ? TrialConfig.Repeats : 0;
        return sum;
    }
}
