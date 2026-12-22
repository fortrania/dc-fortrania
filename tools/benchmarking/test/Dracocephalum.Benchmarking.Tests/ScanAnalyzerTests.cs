using Shouldly;

namespace Dracocephalum.Benchmarking.Tests;

public class ScanAnalyzerTests
{
    private const string Scan = "set/double, scan 1, nx8";

    [Fact]
    public void Analyze_WhenACaseIsSlowerThanItsPlaceInTheScanSays_ShouldSayByHowMuch()
    {
        // Arrange: a scan of five cases whose time rises by a hundred a case, but for the third, which takes half as long again.
        var cases = MakeScan(5);
        var measurements = new List<Measurement>();
        for (var round = 1; round <= 3; round++)
        {
            for (var position = 0; position < 5; position++)
            {
                measurements.Add(Measure(cases[position], "reference", round, 1000));
                measurements.Add(Measure(cases[position], "other", round, (100 * (position + 1)) + (position == 2 ? 150 : 0)));
            }
        }

        // Act
        var findings = ScanAnalyzer.Analyze(cases, measurements, "reference");

        // Assert: 450 over the mean of 200 and 400; its neighbours stand
        // lower against it in turn, and only the one below far enough.
        findings.ShouldBe(
        [
            new ScanFinding(Scan, cases[1].Id, "other", 200.0 / ((100 + 450) / 2.0), null),
            new ScanFinding(Scan, cases[2].Id, "other", 1.5, null),
        ]);
    }

    [Fact]
    public void Analyze_ShouldSetATimeAgainstItsNeighboursWithinARound()
    {
        // Arrange: the machine is five times as slow in two rounds of
        // three, for every case of them: nothing stands out of any round,
        // though a time of a slow round beside one of the fast round would,
        // by a third and more.
        var cases = MakeScan(4);
        var measurements = new List<Measurement>();
        for (var position = 0; position < 4; position++)
        {
            measurements.Add(Measure(cases[position], "reference", 1, 100 * (position + 1)));
            measurements.Add(Measure(cases[position], "reference", 2, 500 * (position + 1)));
            measurements.Add(Measure(cases[position], "reference", 3, 500 * (position + 1)));
        }

        // Act
        var findings = ScanAnalyzer.Analyze(cases, measurements, "reference");

        // Assert
        findings.ShouldBeEmpty();
    }

    [Fact]
    public void Analyze_WhenAContendersBitsChangeAlongAScan_ShouldSayFromWhere()
    {
        // Arrange: the reference's bits for two cases, other bits for two, and the reference's again.
        var cases = MakeScan(5);
        var measurements = new List<Measurement>();
        for (var position = 0; position < 5; position++)
        {
            measurements.Add(new Measurement(cases[position].Id, "reference", 1, new CaseOutcome(1000, 1, "data", "bits"), null));
            measurements.Add(new Measurement(cases[position].Id, "other", 1, new CaseOutcome(1000, 1, "data", position is 2 or 3 ? "else" : "bits"), null));
        }

        // Act
        var findings = ScanAnalyzer.Analyze(cases, measurements, "reference");

        // Assert
        findings.Select(finding => (finding.Case, finding.Contender, finding.HasTheReferenceResult)).ShouldBe(
            [(cases[2].Id, "other", false), (cases[4].Id, "other", true)]);
    }

    [Fact]
    public void Analyze_ShouldLeaveOutTheControlAndTheCasesOfNoScan()
    {
        // Arrange: a case written out, and the reference a second time, each of which would stand out.
        var cases = MakeScan(3);
        var alone = new BenchmarkCase("set/double/alone", "set", "double", "uniform", "lehmer", 1, [9, 9]);
        var measurements = new List<Measurement> { Measure(alone, "reference", 1, 5) };
        for (var position = 0; position < 3; position++)
        {
            measurements.Add(Measure(cases[position], "reference", 1, 100));
            measurements.Add(Measure(cases[position], "reference" + BenchmarkRunner.ControlSuffix, 1, position == 1 ? 900 : 100));
        }

        // Act
        var findings = ScanAnalyzer.Analyze([alone, .. cases], measurements, "reference");

        // Assert
        findings.ShouldBeEmpty();
    }

    [Fact]
    public void Analyze_WhenANeighbourIsMissing_ShouldSayNothingOfTheCase()
    {
        // Arrange: the case that stood before the slow one is another scan's, as a case two scans come to is.
        var cases = MakeScan(3).Where(@case => @case.ScanPosition != 0).ToArray();
        Measurement[] measurements = [Measure(cases[0], "reference", 1, 900), Measure(cases[1], "reference", 1, 100)];

        // Act
        var findings = ScanAnalyzer.Analyze(cases, measurements, "reference");

        // Assert
        findings.ShouldBeEmpty();
    }

    private static BenchmarkCase[] MakeScan(int count) =>
        [.. Enumerable.Range(0, count).Select(position => new BenchmarkCase($"set/double/{position + 1}x8", "set", "double", "uniform", "lehmer", position, [position + 1, 8], CaseMeasure.Time, Scan, position))];

    private static Measurement Measure(BenchmarkCase @case, string contender, int round, long nanoseconds) =>
        new(@case.Id, contender, round, new CaseOutcome(nanoseconds, 1, "data", "bits"), null);
}
