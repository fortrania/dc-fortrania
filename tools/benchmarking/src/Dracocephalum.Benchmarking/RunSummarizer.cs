namespace Dracocephalum.Benchmarking;

/// <summary>
/// Makes of a run's measurements what is said of it: for each case and
/// contender the ratio to the reference, taken round by round and then
/// over the rounds.
/// </summary>
internal static class RunSummarizer
{
    /// <summary>
    /// How far above its median of a case a contender's time in a round
    /// is for the round to be set aside: half as long again. Something
    /// else took the machine for that long, a neighbour on the core
    /// say, and it takes more from a contender that moves much memory
    /// than from one that does not, so the round's ratios are of the
    /// machine and not of the contenders.
    /// </summary>
    public const double DisturbedBy = 1.5;

    // The fewest rounds a contender has of a case for a median of them
    // to say which is the odd one.
    private const int FewestRoundsToJudge = 3;

    /// <summary>Summarizes a run.</summary>
    /// <param name="measurements">Every measurement of the run.</param>
    /// <param name="reference">The reference's name.</param>
    /// <returns>A summary for each case and each contender but the reference, in the order they were first taken.</returns>
    public static IReadOnlyList<CaseSummary> Summarize(IReadOnlyList<Measurement> measurements, string reference)
    {
        var summaries = new List<CaseSummary>();
        foreach (var ofCase in measurements.GroupBy(measurement => measurement.Case))
        {
            var disturbed = FindDisturbedRounds(ofCase);
            var ofReference = ofCase
                .Where(measurement => measurement.Contender == reference && measurement.Outcome is not null && !disturbed.Contains(measurement.Round))
                .ToDictionary(measurement => measurement.Round);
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
                    if (!disturbed.Contains(measurement.Round) && ofReference.TryGetValue(measurement.Round, out var beside) && beside.Outcome is { } other)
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
                    ofContender.FirstOrDefault(measurement => measurement.Failure is not null)?.Failure,
                    disturbed.Count));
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

    // The rounds of a case in which some contender took far longer than
    // its median of the case's rounds.
    private static HashSet<int> FindDisturbedRounds(IEnumerable<Measurement> ofCase)
    {
        var disturbed = new HashSet<int>();
        foreach (var ofContender in ofCase.Where(measurement => measurement.Outcome is not null).GroupBy(measurement => measurement.Contender))
        {
            var times = ofContender.Select(measurement => measurement.Outcome?.NanosecondsEach ?? double.NaN).Order().ToList();
            if (times.Count < FewestRoundsToJudge)
            {
                continue;
            }

            var limit = DisturbedBy * GetMedian(times);
            foreach (var measurement in ofContender)
            {
                if (measurement.Outcome is { } outcome && outcome.NanosecondsEach > limit)
                {
                    disturbed.Add(measurement.Round);
                }
            }
        }

        return disturbed;
    }

    // Of values in order: the middle one, or the mean of the middle two.
    private static double GetMedian(List<double> ordered) =>
        ordered.Count % 2 == 1 ? ordered[ordered.Count / 2] : (ordered[(ordered.Count / 2) - 1] + ordered[ordered.Count / 2]) / 2;
}
