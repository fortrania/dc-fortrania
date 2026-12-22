namespace Dracocephalum.Benchmarking;

/// <summary>
/// Reads along a scan: where a contender's time stands out from its
/// times of the cases either side, and where its result stops having
/// the reference's bits, or has them again.
/// </summary>
/// <remarks>
/// A time is set against its neighbours within one round, where the
/// three were taken moments apart, and the median is taken over the
/// rounds. A machine's speed moves over a run by more than what is
/// looked for, so a contender's fastest time of one case says little
/// beside its fastest of the next; within a round it does. It is the
/// contender's own time that is read, the reference's as any other, so
/// what stands out is that contender's and not the reference's showing
/// through a ratio.
/// </remarks>
internal static class ScanAnalyzer
{
    /// <summary>How far a time is from its neighbours' mean for the case to be said to stand out: a quarter more, or a fifth less.</summary>
    public const double StandsOutFrom = 1.25;

    /// <summary>Reads along every scan of a run.</summary>
    /// <param name="cases">The cases, those of a scan in its order.</param>
    /// <param name="measurements">Every measurement of the run.</param>
    /// <param name="reference">The reference's name.</param>
    /// <returns>The findings, scan by scan, then contender by contender, in the scan's order.</returns>
    public static IReadOnlyList<ScanFinding> Analyze(IReadOnlyList<BenchmarkCase> cases, IReadOnlyList<Measurement> measurements, string reference)
    {
        var control = reference + BenchmarkRunner.ControlSuffix;
        var times = measurements
            .Where(measurement => measurement.Outcome is not null && measurement.Contender != control)
            .ToLookup(measurement => (measurement.Case, measurement.Contender));
        var contenders = measurements.Select(measurement => measurement.Contender).Where(name => name != control).Distinct().Order(StringComparer.Ordinal).ToArray();
        var summaries = RunSummarizer.Summarize(measurements, reference).ToDictionary(summary => (summary.Case, summary.Contender));
        var findings = new List<ScanFinding>();
        foreach (var scan in cases.Where(@case => @case.Scan is not null).GroupBy(@case => @case.Scan ?? string.Empty))
        {
            var byPosition = scan.ToDictionary(@case => @case.ScanPosition);
            foreach (var contender in contenders)
            {
                foreach (var @case in scan.OrderBy(@case => @case.ScanPosition))
                {
                    if (byPosition.TryGetValue(@case.ScanPosition - 1, out var before)
                        && byPosition.TryGetValue(@case.ScanPosition + 1, out var after)
                        && GetAgainstNeighbours(times[(@case.Id, contender)], times[(before.Id, contender)], times[(after.Id, contender)]) is { } against
                        && (against >= StandsOutFrom || against <= 1 / StandsOutFrom))
                    {
                        findings.Add(new ScanFinding(scan.Key, @case.Id, contender, against, null));
                    }
                }

                if (contender == reference)
                {
                    continue;
                }

                bool? last = null;
                foreach (var @case in scan.OrderBy(@case => @case.ScanPosition))
                {
                    if (!summaries.TryGetValue((@case.Id, contender), out var summary) || summary.Rounds == 0)
                    {
                        continue;
                    }

                    if (last is { } was && was != summary.HasTheReferenceResult)
                    {
                        findings.Add(new ScanFinding(scan.Key, @case.Id, contender, double.NaN, summary.HasTheReferenceResult));
                    }

                    last = summary.HasTheReferenceResult;
                }
            }
        }

        return findings;
    }

    // A case's time over the mean of its neighbours', round by round, and
    // of those the median; nothing where no round has all three.
    private static double? GetAgainstNeighbours(IEnumerable<Measurement> ofCase, IEnumerable<Measurement> ofBefore, IEnumerable<Measurement> ofAfter)
    {
        var before = ofBefore.ToDictionary(measurement => measurement.Round);
        var after = ofAfter.ToDictionary(measurement => measurement.Round);
        var ratios = new List<double>();
        foreach (var measurement in ofCase)
        {
            if (measurement.Outcome is { } outcome
                && before.TryGetValue(measurement.Round, out var earlier)
                && after.TryGetValue(measurement.Round, out var later)
                && earlier.Outcome is { } first
                && later.Outcome is { } second)
            {
                ratios.Add(outcome.NanosecondsEach / ((first.NanosecondsEach + second.NanosecondsEach) / 2));
            }
        }

        if (ratios.Count == 0)
        {
            return null;
        }

        ratios.Sort();
        return ratios.Count % 2 == 1 ? ratios[ratios.Count / 2] : (ratios[(ratios.Count / 2) - 1] + ratios[ratios.Count / 2]) / 2;
    }
}
