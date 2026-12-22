using System.Globalization;

namespace Dracocephalum.Benchmarking;

/// <summary>Makes a set's cases of its file: those written out, then each scan's, a case for every type.</summary>
internal static class CaseExpander
{
    /// <summary>Gives the cases of a set, in the order its file has them.</summary>
    /// <param name="name">The set's name.</param>
    /// <param name="set">The set's file.</param>
    /// <returns>The cases, each with a seed of its own.</returns>
    /// <exception cref="BenchmarkException">A scan has no step forwards, a parameter that is no number, or nothing that follows its range.</exception>
    public static IReadOnlyList<BenchmarkCase> Expand(string name, SetOptions set)
    {
        var parameters = new List<(IReadOnlyList<long> Values, int Scan, int Position)>(set.Cases.Select(each => (each, 0, 0)));
        var number = 0;
        foreach (var scan in set.Scans)
        {
            number++;
            if (scan.Step <= 0)
            {
                throw new BenchmarkException($"A scan of the set '{name}' has the step {scan.Step}; a step is more than none.");
            }

            if (!scan.Parameters.Contains(SetOptions.ScanOptions.Follows))
            {
                throw new BenchmarkException($"A scan of the set '{name}' has no parameter that is '{SetOptions.ScanOptions.Follows}', so every case of it would be the same.");
            }

            var position = 0;
            for (var value = scan.From; value <= scan.To; value += scan.Step)
            {
                parameters.Add(([.. scan.Parameters.Select(parameter => ReadParameter(name, parameter, value))], number, position++));
            }
        }

        var cases = new List<BenchmarkCase>(parameters.Count * set.Types.Count);
        var seed = set.Seed;
        foreach (var (each, scan, position) in parameters)
        {
            foreach (var type in set.Types)
            {
                var id = string.Create(CultureInfo.InvariantCulture, $"{name}/{type}/{string.Join('x', each)}");
                var of = scan == 0 ? null : string.Create(CultureInfo.InvariantCulture, $"{name}/{type}, scan {scan}, {string.Join('x', set.Scans[scan - 1].Parameters)}");
                cases.Add(new BenchmarkCase(id, name, type, set.Kind, set.Generator, seed, each, set.Measure, of, position));
            }

            // The types of one case share its seed, so that they work on
            // the same values as far as each type holds them.
            seed++;
        }

        return cases;
    }

    private static long ReadParameter(string set, string parameter, long value)
    {
        if (parameter == SetOptions.ScanOptions.Follows)
        {
            return value;
        }

        return long.TryParse(parameter, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var given)
            ? given
            : throw new BenchmarkException($"A scan of the set '{set}' has the parameter '{parameter}', which is neither a number nor '{SetOptions.ScanOptions.Follows}'.");
    }
}
