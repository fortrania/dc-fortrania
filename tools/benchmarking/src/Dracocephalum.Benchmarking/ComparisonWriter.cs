using System.Globalization;

namespace Dracocephalum.Benchmarking;

/// <summary>Writes what two runs held against each other came to, for reading.</summary>
internal static class ComparisonWriter
{
    // How many changes of a kind are listed before the rest are counted.
    private const int MostListed = 40;

    /// <summary>Writes a comparison.</summary>
    /// <param name="output">Where it is written.</param>
    /// <param name="comparison">The comparison.</param>
    public static void Write(TextWriter output, RunComparison comparison)
    {
        var earlier = comparison.Earlier;
        var later = comparison.Later;
        output.WriteLine($"{later.Suite}: the later run's times over the earlier's, each a contender's time over that of {later.Reference} in the same case of its own run.");
        WriteRun(output, "earlier", earlier);
        WriteRun(output, "later", later);
        if (earlier.Machine.Processor != later.Machine.Processor || earlier.Machine.System != later.Machine.System)
        {
            output.WriteLine("  The two were taken on other machines: what follows is of the machines as much as of the contenders.");
        }
        else if (earlier.MeasuredOn?.Processor != later.MeasuredOn?.Processor)
        {
            output.WriteLine("  The two kept their contenders to other processors.");
        }

        output.WriteLine();
        var measured = comparison.Changes.Where(change => change.Before.Rounds > 0 && change.After.Rounds > 0 && !change.HasOtherData).ToArray();
        if (measured.Length == 0)
        {
            output.WriteLine("  The two have no contender's time of the same case and the same data.");
            WriteOdd(output, comparison);
            return;
        }

        var contenders = measured.Select(change => change.Contender).Distinct().Order(StringComparer.Ordinal).ToArray();
        var width = Math.Max(9, contenders.Max(name => name.Length));
        output.WriteLine($"{"contender".PadRight(width)}  {"cases",6}  {"faster",6}  {"slower",6}  {"the middle change",17}  {"other bits",10}");
        foreach (var contender in contenders)
        {
            var ofContender = measured.Where(change => change.Contender == contender).ToArray();
            var changes = ofContender.Select(change => change.Change).Order().ToArray();
            var middle = changes.Length % 2 == 1 ? changes[changes.Length / 2] : (changes[(changes.Length / 2) - 1] + changes[changes.Length / 2]) / 2;
            output.WriteLine(string.Create(
                CultureInfo.InvariantCulture,
                $"{contender.PadRight(width)}  {ofContender.Length,6}  {ofContender.Count(change => change.IsTold && change.Change < 1),6}  {ofContender.Count(change => change.IsTold && change.Change > 1),6}  {middle,17:F2}  {ofContender.Count(change => change.HasOtherBits),10}"));
        }

        output.WriteLine();
        var told = measured.Where(change => change.IsTold).ToArray();
        var part = comparison.Beyond.ToString("0.##", CultureInfo.InvariantCulture);
        if (told.Length == 0)
        {
            output.WriteLine($"  Nothing changed by {part} of its time and more with the two runs' rounds apart.");
        }
        else
        {
            // A case every contender of which moved the same way: what
            // they share is the reference, whose time is under each.
            var together = measured
                .GroupBy(change => change.Case)
                .Where(ofCase => ofCase.Count() > 1 && (ofCase.All(change => change.IsTold && change.Change < 1) || ofCase.All(change => change.IsTold && change.Change > 1)))
                .Select(ofCase => ofCase.Key)
                .ToHashSet(StringComparer.Ordinal);
            WriteChanges(output, $"Faster by {part} and more, the two runs' rounds apart", [.. told.Where(change => change.Change < 1).OrderBy(change => change.Change)], width, together);
            WriteChanges(output, $"Slower by {part} and more, the two runs' rounds apart", [.. told.Where(change => change.Change > 1).OrderByDescending(change => change.Change)], width, together);
            if (together.Count > 0)
            {
                output.WriteLine($"  * every contender of the case moved the same way: it may be {later.Reference}'s time that changed, which is under each.");
                output.WriteLine();
            }
        }

        WriteOtherBits(output, measured);
        WriteOdd(output, comparison);
    }

    // A run in a line: how it was taken, when and on what, and what it
    // can tell apart by its reference against itself.
    private static void WriteRun(TextWriter output, string name, RunRecord run)
    {
        var control = run.Reference + BenchmarkRunner.ControlSuffix;
        var ofControl = RunSummarizer.Summarize(run.Measurements, run.Reference).Where(summary => summary.Contender == control && summary.Rounds > 0).ToArray();
        var itself = ofControl.Length == 0
            ? string.Empty
            : string.Create(CultureInfo.InvariantCulture, $"; {run.Reference} against itself {ofControl.Min(summary => summary.Ratio):F2} to {ofControl.Max(summary => summary.Ratio):F2}");
        output.WriteLine($"  {(name + ":").PadRight(8)} preset {run.Preset}, {run.Started.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)}, {run.Machine.Processor}{itself}");
    }

    private static void WriteChanges(TextWriter output, string heading, IReadOnlyList<CaseChange> changes, int width, HashSet<string> together)
    {
        if (changes.Count == 0)
        {
            return;
        }

        output.WriteLine($"{heading}:");
        var caseWidth = changes.Take(MostListed).Max(change => change.Case.Length);
        foreach (var change in changes.Take(MostListed))
        {
            output.WriteLine(string.Create(
                CultureInfo.InvariantCulture,
                $"  {change.Contender.PadRight(width)}  {change.Case.PadRight(caseWidth)}  {change.Before.Ratio,6:F2} to {change.After.Ratio,6:F2}  {change.Change,6:F2}{(together.Contains(change.Case) ? " *" : string.Empty)}"));
        }

        if (changes.Count > MostListed)
        {
            output.WriteLine($"  and {changes.Count - MostListed} more.");
        }

        output.WriteLine();
    }

    // The contenders whose results have other bits than they had: what a
    // change that was to change no bit is held to.
    private static void WriteOtherBits(TextWriter output, IReadOnlyList<CaseChange> measured)
    {
        var withOtherBits = measured.Where(change => change.HasOtherBits).GroupBy(change => change.Contender).OrderBy(ofContender => ofContender.Key, StringComparer.Ordinal).ToArray();
        if (withOtherBits.Length == 0)
        {
            output.WriteLine("  Every contender gave the bits it gave before, in every case.");
            return;
        }

        output.WriteLine("Other bits than in the earlier run, of the same data:");
        foreach (var ofContender in withOtherBits)
        {
            var cases = ofContender.Select(change => change.Case).ToArray();
            var more = cases.Length > 3 ? $", and {cases.Length - 3} more" : string.Empty;
            output.WriteLine($"  {ofContender.Key}: {cases.Length} case{(cases.Length == 1 ? string.Empty : "s")}: {string.Join(", ", cases.Take(3))}{more}");
        }
    }

    // What the two runs do not share, so that a comparison of a few
    // cases is not read as one of all.
    private static void WriteOdd(TextWriter output, RunComparison comparison)
    {
        var otherData = comparison.Changes.Count(change => change.HasOtherData);
        if (otherData > 0)
        {
            output.WriteLine($"  {otherData} time{(otherData == 1 ? " is" : "s are")} of other data in the later run, and held against nothing.");
        }

        if (comparison.EarlierOnly > 0 || comparison.LaterOnly > 0)
        {
            output.WriteLine($"  Cases of one run alone: {comparison.EarlierOnly} of the earlier, {comparison.LaterOnly} of the later.");
        }
    }
}
