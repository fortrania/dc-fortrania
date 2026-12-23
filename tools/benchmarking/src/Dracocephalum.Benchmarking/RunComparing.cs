using System.Text.Json;

namespace Dracocephalum.Benchmarking;

/// <summary>Carries out the command that holds a run against one that was kept.</summary>
internal static class RunComparing
{
    /// <summary>Reads the two runs, compares them and writes what that came to.</summary>
    /// <param name="options">What the command line said.</param>
    /// <param name="output">Where the comparison is written.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <returns>A task that ends when the comparison is written.</returns>
    /// <exception cref="BenchmarkException">A file is not there or is no run, or the two cannot be held against each other.</exception>
    public static async Task RunAsync(CompareOptions options, TextWriter output, CancellationToken cancellationToken)
    {
        var earlier = await ReadRunAsync(options.EarlierFile, cancellationToken).ConfigureAwait(false);
        var later = await ReadRunAsync(options.LaterFile, cancellationToken).ConfigureAwait(false);
        ComparisonWriter.Write(output, RunComparer.Compare(earlier, later, options.Contenders, options.CaseFilter, options.Beyond));
    }

    private static async Task<RunRecord> ReadRunAsync(string file, CancellationToken cancellationToken)
    {
        if (!File.Exists(file))
        {
            throw new BenchmarkException($"There is no run at {file}.");
        }

        try
        {
            var stream = File.OpenRead(file);
            await using (stream.ConfigureAwait(false))
            {
                var run = await JsonSerializer.DeserializeAsync<RunRecord>(stream, BenchmarkJson.Default, cancellationToken).ConfigureAwait(false);
                return run is { Suite: not null, Reference: not null, Measurements: not null, Machine: not null }
                    ? run
                    : throw new BenchmarkException($"{file} is not a run: it names no suite, no reference or no measurements.");
            }
        }
        catch (JsonException exception)
        {
            throw new BenchmarkException($"{file} is not a run: {exception.Message}");
        }
    }
}
