using System.Diagnostics;

namespace Dracocephalum.Benchmarking;

/// <summary>
/// What a shim written in C# is made of, so that one is the making of
/// its data and the thing it times and nothing more: the lines it
/// speaks with the driver, and how it times.
/// </summary>
public static class Shim
{
    /// <summary>How many batches of repetitions a case is timed in.</summary>
    public const int Batches = 5;

    /// <summary>Takes cases from the driver until it is told to quit or its input ends.</summary>
    /// <param name="input">Where the driver's lines come from, the console's input.</param>
    /// <param name="output">Where the answers go, the console's output.</param>
    /// <param name="generators">The generators the shim has; a case of another is refused before <paramref name="take"/> is asked.</param>
    /// <param name="take">What takes a case and gives its result, or throws a <see cref="ShimException"/> where it cannot.</param>
    /// <returns>Zero, for the process to end with.</returns>
    public static int Run(TextReader input, TextWriter output, IReadOnlyList<string> generators, Func<ShimCase, ShimResult> take)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(generators);
        ArgumentNullException.ThrowIfNull(take);

        // Every line is sent at once: the driver waits on each.
        output.WriteLine(ShimProtocol.FormatReady(generators));
        output.Flush();
        while (input.ReadLine() is { } line && line != ShimProtocol.Quit)
        {
            output.WriteLine(Answer(line, generators, take));
            output.Flush();
        }

        return 0;
    }

    /// <summary>
    /// Times something by repeating it: twice as many repetitions each
    /// time, until a batch of them takes a fifth of what was asked; then
    /// four batches more, and the fastest of the five is what is given.
    /// A batch the system took time from is slower, never faster.
    /// </summary>
    /// <param name="minimumNanoseconds">How long the batches are to take together, at the least.</param>
    /// <param name="repeat">What does the thing so many times.</param>
    /// <returns>The nanoseconds of the fastest batch, one at the least, and how many repetitions a batch was.</returns>
    public static (long Nanoseconds, long Repetitions) TimeFastestBatch(long minimumNanoseconds, Action<long> repeat) =>
        TimeFastestBatch(minimumNanoseconds, repeat, static () => (long)Stopwatch.GetElapsedTime(0).TotalNanoseconds);

    /// <summary>Times something by repeating it, on a clock that is given: what a test moves a clock of its own for.</summary>
    /// <param name="minimumNanoseconds">How long the batches are to take together, at the least.</param>
    /// <param name="repeat">What does the thing so many times.</param>
    /// <param name="readNanoseconds">The clock: nanoseconds since any moment, never less than it gave before.</param>
    /// <returns>The nanoseconds of the fastest batch, one at the least, and how many repetitions a batch was.</returns>
    internal static (long Nanoseconds, long Repetitions) TimeFastestBatch(long minimumNanoseconds, Action<long> repeat, Func<long> readNanoseconds)
    {
        ArgumentNullException.ThrowIfNull(repeat);
        long repetitions = 1;
        long best;
        while (true)
        {
            best = TimeBatch(repeat, repetitions, readNanoseconds);
            if (best * Batches >= minimumNanoseconds)
            {
                break;
            }

            repetitions *= 2;
        }

        for (var batch = 1; batch < Batches; batch++)
        {
            best = Math.Min(best, TimeBatch(repeat, repetitions, readNanoseconds));
        }

        return (Math.Max(best, 1), repetitions);
    }

    private static long TimeBatch(Action<long> repeat, long repetitions, Func<long> readNanoseconds)
    {
        var started = readNanoseconds();
        repeat(repetitions);
        return readNanoseconds() - started;
    }

    // The answer to a line: a result, or an error and why.
    private static string Answer(string line, IReadOnlyList<string> generators, Func<ShimCase, ShimResult> take)
    {
        if (ShimProtocol.TryParseCase(line, out var number) is not { } asked)
        {
            return ShimProtocol.FormatError(number, "the line is no case");
        }

        if (!generators.Contains(asked.Generator, StringComparer.Ordinal))
        {
            return ShimProtocol.FormatError(number, "the generator is not one this shim has");
        }

        try
        {
            return ShimProtocol.FormatResult(number, take(asked));
        }
        catch (ShimException exception)
        {
            return ShimProtocol.FormatError(number, exception.Message);
        }
    }
}
