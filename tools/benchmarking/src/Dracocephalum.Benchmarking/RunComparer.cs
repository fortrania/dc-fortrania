namespace Dracocephalum.Benchmarking;

/// <summary>
/// Holds a run against one that was kept: for each contender in each case
/// both have, what its time over the reference's became, and whether its
/// bits are the same.
/// </summary>
/// <remarks>
/// Times are never held against times: a machine runs twice as fast one
/// hour as another. What is held against each other is a contender's time
/// over the reference's within each run, which the machine's pace is
/// divided out of; so the two runs are to have the same reference.
/// </remarks>
internal static class RunComparer
{
    /// <summary>Compares two runs.</summary>
    /// <param name="earlier">The run that was kept.</param>
    /// <param name="later">The run held against it.</param>
    /// <param name="contenders">The contenders to look at, or <see langword="null"/> for every one both runs have.</param>
    /// <param name="caseFilter">The text a case's name is to hold, or <see langword="null"/> for every case.</param>
    /// <param name="beyond">The part of a time a change is to be at the least to be told.</param>
    /// <returns>The comparison.</returns>
    /// <exception cref="BenchmarkException">The runs are of two suites, or against two references.</exception>
    public static RunComparison Compare(RunRecord earlier, RunRecord later, IReadOnlyList<string>? contenders, string? caseFilter, double beyond)
    {
        if (earlier.Suite != later.Suite)
        {
            throw new BenchmarkException($"The runs are of two suites, {earlier.Suite} and {later.Suite}.");
        }

        if (earlier.Reference != later.Reference)
        {
            throw new BenchmarkException($"The runs are against two references, {earlier.Reference} and {later.Reference}: a time over one says nothing beside a time over the other.");
        }

        var control = earlier.Reference + BenchmarkRunner.ControlSuffix;
        bool IsLookedAt(CaseSummary summary) =>
            summary.Contender != control
            && (contenders is null || contenders.Contains(summary.Contender))
            && (caseFilter is null || summary.Case.Contains(caseFilter, StringComparison.Ordinal));

        var before = RunSummarizer.Summarize(earlier.Measurements, earlier.Reference).Where(IsLookedAt).ToDictionary(summary => (summary.Case, summary.Contender));
        var after = RunSummarizer.Summarize(later.Measurements, later.Reference).Where(IsLookedAt).ToArray();
        var checksumsBefore = ReadChecksums(earlier);
        var checksumsAfter = ReadChecksums(later);

        var changes = new List<CaseChange>();
        foreach (var ofCase in after.GroupBy(summary => summary.Case))
        {
            foreach (var summary in ofCase.OrderBy(summary => summary.Contender, StringComparer.Ordinal))
            {
                var key = (summary.Case, summary.Contender);
                if (!before.TryGetValue(key, out var was))
                {
                    continue;
                }

                // Of other data the two results are of two products, and
                // neither their bits nor their times are held together.
                var hasBoth = checksumsBefore.TryGetValue(key, out var old) & checksumsAfter.TryGetValue(key, out var now);
                var hasOtherData = hasBoth && old.Input != now.Input;
                var hasOtherBits = hasBoth && !hasOtherData && old.Result != now.Result;
                changes.Add(new CaseChange(summary.Case, summary.Contender, was, summary, !hasOtherData && IsApart(was, summary, beyond), hasOtherBits, hasOtherData));
            }
        }

        var casesBefore = before.Keys.Select(key => key.Case).ToHashSet(StringComparer.Ordinal);
        var casesAfter = after.Select(summary => summary.Case).ToHashSet(StringComparer.Ordinal);
        return new RunComparison(earlier, later, beyond, changes, casesBefore.Count(name => !casesAfter.Contains(name)), casesAfter.Count(name => !casesBefore.Contains(name)));
    }

    // Whether two findings tell a change: the rounds of one all below
    // those of the other, or all above, and the middles apart by the
    // part asked for, taken of the smaller so that faster and slower
    // are asked alike.
    private static bool IsApart(CaseSummary before, CaseSummary after, double beyond)
    {
        if (before.Rounds == 0 || after.Rounds == 0)
        {
            return false;
        }

        var isBelow = after.Most < before.Least;
        var isAbove = after.Least > before.Most;
        var change = after.Ratio / before.Ratio;
        return (isBelow && change <= 1 / (1 + beyond)) || (isAbove && change >= 1 + beyond);
    }

    // Each contender's checksums of each case, as its first round that
    // gave any has them.
    private static Dictionary<(string Case, string Contender), (string Input, string Result)> ReadChecksums(RunRecord run)
    {
        var checksums = new Dictionary<(string, string), (string, string)>();
        foreach (var measurement in run.Measurements)
        {
            if (measurement.Outcome is { } outcome)
            {
                checksums.TryAdd((measurement.Case, measurement.Contender), (outcome.InputChecksum, outcome.ResultChecksum));
            }
        }

        return checksums;
    }
}
