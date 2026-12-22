using System.Globalization;

namespace Dracocephalum.Benchmarking;

/// <summary>
/// The lines the driver and a shim speak: one word and what follows it,
/// parted by spaces, so that a shim in any language reads and writes
/// them with what the language has.
/// </summary>
/// <remarks>
/// A shim says <c>ready</c> and the generators it has when it has
/// started. The driver then writes a case on a line, and the shim
/// answers with a <c>result</c> or an <c>error</c>; and <c>quit</c> ends
/// it.
/// </remarks>
internal static class ShimProtocol
{
    /// <summary>The line that ends a shim.</summary>
    public const string Quit = "quit";

    private const string Ready = "ready";
    private const string Case = "case";
    private const string Result = "result";
    private const string Error = "error";

    /// <summary>Writes the line that asks a shim for a case.</summary>
    /// <param name="number">The number the answer is to carry, so that an answer to another line is known for one.</param>
    /// <param name="case">The case.</param>
    /// <param name="minimumNanoseconds">How long the shim is to keep repeating it, at the least.</param>
    /// <returns>The line, without its end.</returns>
    public static string FormatCase(int number, BenchmarkCase @case, long minimumNanoseconds) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"{Case} {number} {@case.Type} {@case.Kind} {@case.Generator} {@case.Seed} {minimumNanoseconds} {@case.Parameters.Count} {string.Join(' ', @case.Parameters)}");

    /// <summary>Reads the line a shim says when it has started.</summary>
    /// <param name="line">The line.</param>
    /// <returns>The generators the shim has.</returns>
    /// <exception cref="BenchmarkException">The line is not a shim's first.</exception>
    public static IReadOnlyList<string> ParseReady(string line)
    {
        var words = Split(line);
        return words.Length >= 1 && words[0] == Ready
            ? words[1..]
            : throw new BenchmarkException($"A shim's first line is '{Ready}' and the generators it has, and this one's is: {line}");
    }

    /// <summary>Reads a shim's answer to a case.</summary>
    /// <param name="line">The line.</param>
    /// <param name="number">The number the case was asked under.</param>
    /// <param name="failure">What the shim said went wrong, where it said so.</param>
    /// <returns>The outcome, or <see langword="null"/> where the shim gave an error.</returns>
    /// <exception cref="BenchmarkException">The line is no answer to that case.</exception>
    public static CaseOutcome? ParseAnswer(string line, int number, out string? failure)
    {
        var words = Split(line);
        var expected = number.ToString(CultureInfo.InvariantCulture);
        if (words.Length >= 2 && words[0] == Error && words[1] == expected)
        {
            failure = words.Length > 2 ? string.Join(' ', words[2..]) : "The shim gave an error and no reason.";
            return null;
        }

        failure = null;
        if (words.Length == 6
            && words[0] == Result
            && words[1] == expected
            && long.TryParse(words[2], NumberStyles.None, CultureInfo.InvariantCulture, out var nanoseconds)
            && long.TryParse(words[3], NumberStyles.None, CultureInfo.InvariantCulture, out var repetitions)
            && nanoseconds > 0
            && repetitions > 0)
        {
            return new CaseOutcome(nanoseconds, repetitions, words[4], words[5]);
        }

        throw new BenchmarkException($"A shim answers the case {number} with '{Result} {number}', nanoseconds, repetitions and two checksums, or with '{Error} {number}' and a reason; this one said: {line}");
    }

    /// <summary>Writes the line a shim says when it has started.</summary>
    /// <param name="generators">The generators the shim has.</param>
    /// <returns>The line, without its end.</returns>
    public static string FormatReady(IReadOnlyList<string> generators) =>
        generators.Count == 0 ? Ready : $"{Ready} {string.Join(' ', generators)}";

    /// <summary>Reads the line that asks a shim for a case.</summary>
    /// <param name="line">The line.</param>
    /// <param name="number">The number the answer is to carry: the line's, or none where it has none.</param>
    /// <returns>The case, or <see langword="null"/> where the line asks none.</returns>
    public static ShimCase? TryParseCase(string line, out int number)
    {
        var words = Split(line);
        number = words.Length > 1 && int.TryParse(words[1], NumberStyles.None, CultureInfo.InvariantCulture, out var given) ? given : 0;
        if (words.Length < 8
            || words[0] != Case
            || !long.TryParse(words[5], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var seed)
            || !long.TryParse(words[6], NumberStyles.None, CultureInfo.InvariantCulture, out var minimum)
            || !int.TryParse(words[7], NumberStyles.None, CultureInfo.InvariantCulture, out var count)
            || words.Length != 8 + count)
        {
            return null;
        }

        var parameters = new long[count];
        for (var index = 0; index < count; index++)
        {
            if (!long.TryParse(words[8 + index], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out parameters[index]))
            {
                return null;
            }
        }

        return new ShimCase(words[2], words[3], words[4], seed, minimum, parameters);
    }

    /// <summary>Writes a shim's answer to a case it took.</summary>
    /// <param name="number">The number the case was asked under.</param>
    /// <param name="result">What the shim gives of it.</param>
    /// <returns>The line, without its end.</returns>
    public static string FormatResult(int number, ShimResult result) =>
        string.Create(CultureInfo.InvariantCulture, $"{Result} {number} {result.Nanoseconds} {result.Repetitions} {result.InputChecksum} {result.ResultChecksum}");

    /// <summary>Writes a shim's answer to a case it could not take.</summary>
    /// <param name="number">The number the case was asked under.</param>
    /// <param name="reason">Why, in a line.</param>
    /// <returns>The line, without its end.</returns>
    public static string FormatError(int number, string reason) =>
        string.Create(CultureInfo.InvariantCulture, $"{Error} {number} {reason.ReplaceLineEndings(" ")}");

    private static string[] Split(string line) =>
 line.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
