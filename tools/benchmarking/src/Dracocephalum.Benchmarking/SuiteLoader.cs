using System.Text.Json;

namespace Dracocephalum.Benchmarking;

/// <summary>Reads a suite's file and the files of its sets.</summary>
internal static class SuiteLoader
{
    /// <summary>Reads a suite's file.</summary>
    /// <param name="file">The file.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <returns>The suite.</returns>
    /// <exception cref="BenchmarkException">The file is not there, is no JSON of a suite, or names a reference it has not.</exception>
    public static async Task<SuiteOptions> ReadSuiteAsync(string file, CancellationToken cancellationToken)
    {
        var suite = await ReadAsync<SuiteOptions>(file, "suite", cancellationToken).ConfigureAwait(false);
        return suite.Contenders.ContainsKey(suite.Reference)
            ? suite
            : throw new BenchmarkException($"The suite's reference is '{suite.Reference}', which is none of its contenders: {file}");
    }

    /// <summary>Reads what a suite's local file gives, the file of the suite's name with <c>.local</c> before its ending.</summary>
    /// <param name="suiteFile">The suite's file.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <returns>The local file's values by name; none where there is no such file, which is so on most machines.</returns>
    /// <exception cref="BenchmarkException">The file is there and cannot be followed.</exception>
    public static async Task<IReadOnlyDictionary<string, string>> ReadLocalVariablesAsync(string suiteFile, CancellationToken cancellationToken)
    {
        var file = Path.ChangeExtension(Path.GetFullPath(suiteFile), ".local" + Path.GetExtension(suiteFile));
        return File.Exists(file)
            ? (await ReadAsync<LocalOptions>(file, "suite's local file", cancellationToken).ConfigureAwait(false)).Variables
            : new Dictionary<string, string>();
    }

    /// <summary>Reads the cases of sets, in the order the sets are named.</summary>
    /// <param name="suiteFile">The suite's file, beside which the folder <c>sets</c> is.</param>
    /// <param name="sets">The sets' names.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <returns>Every case.</returns>
    /// <exception cref="BenchmarkException">A set's file is not there or cannot be followed.</exception>
    public static async Task<IReadOnlyList<BenchmarkCase>> ReadCasesAsync(string suiteFile, IEnumerable<string> sets, CancellationToken cancellationToken)
    {
        var folder = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(suiteFile)) ?? string.Empty, "sets");
        var cases = new List<BenchmarkCase>();
        foreach (var name in sets)
        {
            var set = await ReadAsync<SetOptions>(Path.Combine(folder, name + ".json"), "set", cancellationToken).ConfigureAwait(false);
            cases.AddRange(CaseExpander.Expand(name, set));
        }

        // A case that two scans of a set come to is taken once.
        return [.. cases.DistinctBy(@case => @case.Id)];
    }

    private static async Task<T> ReadAsync<T>(string file, string what, CancellationToken cancellationToken)
    {
        if (!File.Exists(file))
        {
            throw new BenchmarkException($"There is no such {what}: {file}");
        }

        try
        {
            var stream = File.OpenRead(file);
            await using (stream.ConfigureAwait(false))
            {
                return await JsonSerializer.DeserializeAsync<T>(stream, BenchmarkJson.Default, cancellationToken).ConfigureAwait(false)
                    ?? throw new BenchmarkException($"The {what}'s file holds nothing: {file}");
            }
        }
        catch (JsonException exception)
        {
            throw new BenchmarkException($"The {what}'s file cannot be followed, {file}: {exception.Message}", exception);
        }
    }
}
