using System.Runtime.CompilerServices;
using BenchmarkDotNet.Attributes;
using Fortrania.Runtime;

namespace Fortrania.Trials;

/// <summary>
/// What a number costs to write as text: a line of four numbers by each
/// of the descriptors programs use most, and by a list, against a line
/// of text as long, which is what writing a record costs with nothing to
/// work out. The ratio is how many times a line of numbers costs a line
/// of text, and is the figure to hold a change to the editing of numbers
/// against. <c>docs/design/input-output.md</c> has what was found.
/// </summary>
/// <remarks>
/// The file is kept in memory, so the figures are the runtime's and no
/// disk's. The numbers are of many sizes, so that no one count of digits
/// is measured, and change from line to line. A run begins by rewinding
/// its unit, once for every 64 lines. The second line of text is the
/// control. The absolute run, <c>--absolute</c>, says what a line
/// allocates, which the paired one does not.
/// </remarks>
[SkipLocalsInit]
public unsafe class NumberTextTrials : IDisposable
{
    private const int Unit = 11;
    private const int Length = 48;

    private static readonly FortranProgramUnit Caller = ProgramUnitTrials.ProgramUnits.READER.Value;

    private readonly double[] _numbers = new double[TrialConfig.Repeats + 4];
    private readonly int[] _whole = new int[TrialConfig.Repeats + 4];
    private readonly byte[] _text = new byte[Length];
    private FortranIOContext? _io;

    /// <summary>Gets how many lines the last run wrote without a fault.</summary>
    public int Written { get; private set; }

    [GlobalSetup]
    public void Open()
    {
        // Sizes from a millionth to a hundred thousand, of either sign,
        // none of them a round number.
        var state = 12345UL;
        for (var index = 0; index < _numbers.Length; index++)
        {
            state = (state * 6364136223846793005UL) + 1442695040888963407UL;
            var unit = (state >> 11) * (1.0 / (1UL << 53));
            _numbers[index] = (unit - 0.5) * Math.Pow(10, (index % 12) - 6);
            _whole[index] = (int)(state >> 40) - (1 << 23);
        }

        _text.AsSpan().Fill((byte)'x');
        _io = new FortranIOContext(new FortranIO(new FortranIOOptions { DefaultProvider = nameof(MemoryFileProvider) }, FortranHeap.Native, [new MemoryFileProvider(FortranHeap.Native)]));
        _io.Require(_io.Open(Caller, Unit, file: "numbers"u8));
        WriteText();
    }

    [GlobalCleanup]
    public void Dispose()
    {
        _io?.Dispose();
        _io = null;
        GC.SuppressFinalize(this);
    }

    [BenchmarkCategory("Write")]
    [Benchmark(Baseline = true, OperationsPerInvoke = TrialConfig.Repeats)]
    public int WriteText() => WriteLines("(A)"u8, isText: true, isWhole: false);

    [BenchmarkCategory("Write")]
    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public int WriteTextOnceMore() => WriteLines("(A)"u8, isText: true, isWhole: false);

    [BenchmarkCategory("Write")]
    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public int WriteFixed() => WriteLines("(4F12.4)"u8, isText: false, isWhole: false);

    [BenchmarkCategory("Write")]
    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public int WriteWithAnExponent() => WriteLines("(4E12.4)"u8, isText: false, isWhole: false);

    [BenchmarkCategory("Write")]
    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public int WriteScientific() => WriteLines("(4ES12.4)"u8, isText: false, isWhole: false);

    [BenchmarkCategory("Write")]
    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public int WriteGeneral() => WriteLines("(4G12.5)"u8, isText: false, isWhole: false);

    [BenchmarkCategory("Write")]
    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public int WriteWholeNumbers() => WriteLines("(4I12)"u8, isText: false, isWhole: true);

    [BenchmarkCategory("Write")]
    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public int WriteByAList()
    {
        var io = _io!;
        var sum = io.Rewind(Caller, Unit);
        for (var repeat = 0; repeat < TrialConfig.Repeats; repeat++)
        {
            var writer1 = io.BeginListWrite(Caller, Unit);
            writer1.Write(_numbers[repeat]);
            writer1.Write(_numbers[repeat + 1]);
            sum += writer1.End();
        }

        Written = sum == 0 ? TrialConfig.Repeats : 0;
        return sum;
    }

    private int WriteLines(ReadOnlySpan<byte> format, bool isText, bool isWhole)
    {
        var io = _io!;
        var sum = io.Rewind(Caller, Unit);
        for (var repeat = 0; repeat < TrialConfig.Repeats; repeat++)
        {
            var writer2 = io.BeginFormattedWrite(Caller, Unit, format);
            if (isText)
            {
                fixed (byte* text = _text)
                {
                    text[0] = (byte)('0' + (repeat & 7));
                    writer2.Write(text, Length);
                }
            }
            else if (isWhole)
            {
                writer2.Write(_whole[repeat]);
                writer2.Write(_whole[repeat + 1]);
                writer2.Write(_whole[repeat + 2]);
                writer2.Write(_whole[repeat + 3]);
            }
            else
            {
                writer2.Write(_numbers[repeat]);
                writer2.Write(_numbers[repeat + 1]);
                writer2.Write(_numbers[repeat + 2]);
                writer2.Write(_numbers[repeat + 3]);
            }

            sum += writer2.End();
        }

        Written = sum == 0 ? TrialConfig.Repeats : 0;
        return sum;
    }
}
