namespace Dracocephalum.Benchmarking;

/// <summary>
/// Makes of a run's measurements what is said of it: for each case and
/// contender the ratio to the reference, taken round by round and then
/// over the rounds.
/// </summary>
internal static class RunSummarizer
{
    /// <summary>Summarizes a run.</summary>
    /// <param name="measurements">Every measurement of the run.</param>
    /// <param name="reference">The reference's name.</param>
    /// <returns>A summary for each case and each contender but the reference, in the order they were first taken.</returns>
    public static IReadOnlyList<CaseSummary> Summarize(IReadOnlyList<Measurement> measurements, string reference)
    {
        var summaries = new List<CaseSummary>();
        foreach (var ofCase in measurements.GroupBy(measurement => measurement.Case))
        {
            var ofReference = ofCase.Where(measurement => measurement.Contender == reference && measurement.Outcome is not null).ToDictionary(measurement => measurement.Round);
            foreach (var ofContender in ofCase.Where(measurement => measurement.Contender != reference).GroupBy(measurement => measurement.Contender))
            {
                var ratios = new List<double>();
                var least = double.NaN;
                var hasTheData = true;
                var hasTheResult = true;
                foreach (var measurement in ofContender)
                {
                    if (measurement.Outcome is not { } outcome)
                    {
                        continue;
                    }

                    least = double.IsNaN(least) ? outcome.NanosecondsEach : Math.Min(least, outcome.NanosecondsEach);
                    if (ofReference.TryGetValue(measurement.Round, out var beside) && beside.Outcome is { } other)
                    {
                        ratios.Add(outcome.NanosecondsEach / other.NanosecondsEach);
                        hasTheData &= outcome.InputChecksum == other.InputChecksum;
                        hasTheResult &= outcome.ResultChecksum == other.ResultChecksum;
                    }
                }

                ratios.Sort();
                summaries.Add(new CaseSummary(
                    ofCase.Key,
                    ofContender.Key,
                    ratios.Count,
                    ratios.Count == 0 ? double.NaN : GetMedian(ratios),
                    ratios.Count == 0 ? double.NaN : ratios[0],
                    ratios.Count == 0 ? double.NaN : ratios[^1],
                    least,
                    hasTheData,
                    hasTheResult,
                    ofContender.FirstOrDefault(measurement => measurement.Failure is not null)?.Failure));
            }
        }

        return summaries;
    }

    /// <summary>Says whether a case's ratios have come near enough each other for it to be taken no further.</summary>
    /// <param name="measurements">The measurements so far.</param>
    /// <param name="case">The case's name.</param>
    /// <param name="reference">The reference's name.</param>
    /// <param name="within">The part of its median a contender's ratios may range over.</param>
    /// <returns>Whether every contender that has ratios has them within that range, and at least one has.</returns>
    public static bool IsSettled(IReadOnlyList<Measurement> measurements, string @case, string reference, double within)
    {
        var summaries = Summarize([.. measurements.Where(measurement => measurement.Case == @case)], reference);
        var measured = summaries.Where(summary => summary.Rounds > 0).ToArray();
        return measured.Length > 0 && measured.All(summary => summary.Most - summary.Least <= within * summary.Ratio);
    }

    // Of values in order: the middle one, or the mean of the middle two.
    private static double GetMedian(List<double> ordered) =>
        ordered.Count % 2 == 1 ? ordered[ordered.Count / 2] : (ordered[(ordered.Count / 2) - 1] + ordered[ordered.Count / 2]) / 2;
}
