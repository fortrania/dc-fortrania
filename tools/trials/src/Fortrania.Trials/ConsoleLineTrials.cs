using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using BenchmarkDotNet.Attributes;
using Fortrania.Runtime;

namespace Fortrania.Trials;

/// <summary>
/// What a line written to the screen costs, unit 6 with a writer of the
/// host's behind it, beside the same line written to a file in memory. The
/// file is the measure that stays: how the runtime reaches the screen has
/// changed and may again, and each way is this ratio taken with that
/// runtime.
/// </summary>
/// <remarks>
/// The writer counts the characters it is given and keeps none, so what is
/// measured is the runtime's way to it and not a console. A run of lines
/// to the file begins by rewinding it, so that it does not grow.
/// </remarks>
[SkipLocalsInit]
public unsafe class ConsoleLineTrials : IDisposable
{
    private const int File = 11;
    private const int Screen = 6;
    private const int LineLength = 40;

    private static readonly FortranProgramUnit Caller = ProgramUnitTrials.ProgramUnits.READER.Value;

    private readonly CountingWriter _writer = new();
    private FortranIOContext? _io;
    private byte* _line;

    /// <summary>Gets the number of characters the screen's writer has been given.</summary>
    public long Written => _writer.Count;

    [GlobalSetup]
    public void Open()
    {
        _line = (byte*)NativeMemory.AlignedAlloc(LineLength, 64);
        new Span<byte>(_line, LineLength).Fill((byte)'x');
        _io = new FortranIOContext(new FortranIO(new FortranIOOptions { DefaultProvider = nameof(MemoryFileProvider) }, FortranHeap.Native, [new MemoryFileProvider(FortranHeap.Native)])) { Output = _writer, NewLine = "\n" };
        _io.Require(_io.Open(Caller, File, file: "lines"u8));
    }

    [GlobalCleanup]
    public void Dispose()
    {
        _io?.Dispose();
        _io = null;
        _writer.Dispose();
        NativeMemory.AlignedFree(_line);
        _line = null;
        GC.SuppressFinalize(this);
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = TrialConfig.Repeats)]
    public int WriteLinesToFile()
    {
        var io = _io!;
        var sum = io.Rewind(Caller, File);
        for (var repeat = 0; repeat < TrialConfig.Repeats; repeat++)
        {
            var writer1 = io.BeginFormattedWrite(Caller, File, "(A)"u8);
            writer1.Write(_line, LineLength);
            sum += writer1.End();
        }

        return sum;
    }

    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    public int WriteLinesToScreen()
    {
        var io = _io!;
        var sum = 0;
        for (var repeat = 0; repeat < TrialConfig.Repeats; repeat++)
        {
            var writer2 = io.BeginFormattedWrite(Caller, Screen, "(A)"u8);
            writer2.Write(_line, LineLength);
            sum += writer2.End();
        }

        return sum;
    }

    // Counts what it is given, in every form the runtime may give it.
    private sealed class CountingWriter : TextWriter
    {
        public long Count { get; private set; }

        public override Encoding Encoding => Encoding.UTF8;

        public override void Write(char value) => Count++;

        public override void Write(string? value) => Count += value?.Length ?? 0;

        public override void Write(char[] buffer, int index, int count) => Count += count;

        public override void Write(ReadOnlySpan<char> buffer) => Count += buffer.Length;
    }
}
