using System.Text.RegularExpressions;

namespace Dracocephalum.Benchmarking;

/// <summary>
/// Puts what a machine has into the contenders of a suite. A suite's
/// file names in braces what it cannot say for every machine, a
/// library's path say, <c>{blis}</c>; the value is the local file's of
/// that name, or the environment variable's. A contender that names
/// what this machine has not is left out, and the run says so: whoever
/// has the library takes it, and nobody else is stopped by it.
/// </summary>
internal static partial class ContenderResolver
{
    /// <summary>Gives a suite with every name in braces replaced by its value, and the contenders that name what has none.</summary>
    /// <param name="suite">The suite as its file has it.</param>
    /// <param name="variables">The local file's values, by name.</param>
    /// <param name="readEnvironment">What gives an environment variable's value, or <see langword="null"/> where it is not set.</param>
    /// <returns>The suite without the contenders that cannot be made up, and for each of those what it named that has no value.</returns>
    public static (SuiteOptions Suite, IReadOnlyDictionary<string, string> Missing) Resolve(SuiteOptions suite, IReadOnlyDictionary<string, string> variables, Func<string, string?> readEnvironment)
    {
        var resolved = new Dictionary<string, SuiteOptions.ContenderOptions>(StringComparer.Ordinal);
        var missing = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (name, contender) in suite.Contenders)
        {
            var unknown = new SortedSet<string>(StringComparer.Ordinal);
            string Fill(string text) => NameInBraces().Replace(text, match =>
            {
                var key = match.Groups[1].Value;
                if ((variables.GetValueOrDefault(key) ?? readEnvironment(key)) is { } value)
                {
                    return value;
                }

                unknown.Add(key);
                return match.Value;
            });

            var made = new SuiteOptions.ContenderOptions
            {
                Command = Fill(contender.Command),
                Arguments = [.. contender.Arguments.Select(Fill)],
                Environment = contender.Environment.ToDictionary(pair => pair.Key, pair => Fill(pair.Value), StringComparer.Ordinal),
                Build = contender.Build is { } build
                    ? new SuiteOptions.ContenderOptions.BuildOptions { Command = Fill(build.Command), Arguments = [.. build.Arguments.Select(Fill)] }
                    : null,
                LeavesOut = contender.LeavesOut,
                League = contender.League,
            };
            if (unknown.Count == 0)
            {
                resolved[name] = made;
            }
            else
            {
                missing[name] = string.Join(", ", unknown);
            }
        }

        return (suite.WithContenders(resolved), missing);
    }

    // A name in braces: a letter, then letters, digits, hyphens and underscores.
    [GeneratedRegex(@"\{([A-Za-z][A-Za-z0-9_-]*)\}")]
    private static partial Regex NameInBraces();
}
