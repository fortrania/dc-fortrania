using Shouldly;

namespace Dracocephalum.Benchmarking.Tests;

public class ComparisonWriterTests
{
    [Fact]
    public void Write_ShouldSayEachRunWhatChangedAndWhoseBitsAreOther()
    {
        // Arrange: one contender mended in one case and worse in another, with other bits in a third, and mended in a
        // fourth that it alone takes, where nothing says the reference moved; one unchanged.
        var earlier = RunComparerTests.MakeRun(
            RunComparerTests.Rounds("a", "reference", 100, 100, 100), RunComparerTests.Rounds("a", "reference#control", 98, 100, 104),
            RunComparerTests.Rounds("a", "mended", 80, 82, 81), RunComparerTests.Rounds("a", "same", 50, 52, 51),
            RunComparerTests.Rounds("b", "reference", 100, 100, 100), RunComparerTests.Rounds("b", "mended", 40, 41, 42), RunComparerTests.Rounds("b", "same", 50, 52, 51),
            RunComparerTests.Rounds("c", "reference", 100, 100, 100), RunComparerTests.Rounds("c", "mended", 40, 41, 42),
            RunComparerTests.Rounds("d", "reference", 100, 100, 100), RunComparerTests.Rounds("d", "mended", 80, 82, 81));
        var later = RunComparerTests.MakeRun(
            RunComparerTests.Rounds("a", "reference", 100, 100, 100), RunComparerTests.Rounds("a", "reference#control", 97, 100, 101),
            RunComparerTests.Rounds("a", "mended", 40, 41, 42), RunComparerTests.Rounds("a", "same", 50, 52, 51),
            RunComparerTests.Rounds("b", "reference", 100, 100, 100), RunComparerTests.Rounds("b", "mended", 60, 61, 62), RunComparerTests.Rounds("b", "same", 50, 52, 51),
            RunComparerTests.Rounds("c", "reference", 100, 100, 100), RunComparerTests.Rounds("c", "mended", 40, 41, 42, result: "9.9"),
            RunComparerTests.Rounds("d", "reference", 100, 100, 100), RunComparerTests.Rounds("d", "mended", 40, 41, 42));
        var output = new StringWriter();

        // Act
        ComparisonWriter.Write(output, RunComparer.Compare(earlier, later, null, null, 0.1));

        // Assert
        var text = output.ToString();
        text.ShouldContain("each a contender's time over that of reference");
        text.ShouldContain("earlier: preset quick, 2026-01-02 03:04, a processor; reference against itself 1.00 to 1.00");
        text.ShouldNotContain("other machines");
        var lines = text.Split('\n').Select(line => line.TrimEnd()).ToArray();
        lines.ShouldContain("mended          4       2       1               0.75           1");
        lines.ShouldContain("same            2       0       0               1.00           0");
        lines.ShouldContain("Faster by 0.1 and more, the two runs' rounds apart:");
        lines.ShouldContain("  mended     a    0.81 to   0.41    0.51");
        lines.ShouldContain("  mended     d    0.81 to   0.41    0.51");
        lines.ShouldContain("Slower by 0.1 and more, the two runs' rounds apart:");
        lines.ShouldContain("  mended     b    0.41 to   0.61    1.49");
        lines.ShouldContain("Other bits than in the earlier run, of the same data:");
        lines.ShouldContain("  mended: 1 case: c");
        text.ShouldNotContain(" *");
    }

    [Fact]
    public void Write_WhenEveryContenderOfACaseMovedTheSameWay_ShouldSayItMayBeTheReference()
    {
        // Arrange: the reference takes twice its time in the later run, and nobody else changed.
        var earlier = RunComparerTests.MakeRun(
            RunComparerTests.Rounds("a", "reference", 100, 100, 100), RunComparerTests.Rounds("a", "one", 50, 52, 51), RunComparerTests.Rounds("a", "two", 80, 82, 81));
        var later = RunComparerTests.MakeRun(
            RunComparerTests.Rounds("a", "reference", 200, 200, 200), RunComparerTests.Rounds("a", "one", 50, 52, 51), RunComparerTests.Rounds("a", "two", 80, 82, 81));
        var output = new StringWriter();

        // Act
        ComparisonWriter.Write(output, RunComparer.Compare(earlier, later, null, null, 0.1));

        // Assert
        var text = output.ToString();
        text.ShouldContain("0.51 to   0.26    0.50 *");
        text.ShouldContain("* every contender of the case moved the same way: it may be reference's time that changed");
        text.ShouldContain("Every contender gave the bits it gave before, in every case.");
    }

    [Fact]
    public void Write_WhenNothingChangedOrNothingIsShared_ShouldSaySo()
    {
        // Arrange
        var run = RunComparerTests.MakeRun(RunComparerTests.Rounds("a", "reference", 100, 100, 100), RunComparerTests.Rounds("a", "one", 50, 52, 51));
        var elsewhere = RunComparerTests.MakeRun(RunComparerTests.Rounds("b", "reference", 100, 100, 100), RunComparerTests.Rounds("b", "one", 50, 52, 51))
            with { Machine = new MachineContext("another processor", "X64", 8, "a system") };
        var same = new StringWriter();
        var apart = new StringWriter();

        // Act
        ComparisonWriter.Write(same, RunComparer.Compare(run, run, null, null, 0.25));
        ComparisonWriter.Write(apart, RunComparer.Compare(run, elsewhere, null, null, 0.1));

        // Assert
        same.ToString().ShouldContain("Nothing changed by 0.25 of its time and more with the two runs' rounds apart.");
        apart.ToString().ShouldContain("The two were taken on other machines");
        apart.ToString().ShouldContain("The two have no contender's time of the same case and the same data.");
        apart.ToString().ShouldContain("Cases of one run alone: 1 of the earlier, 1 of the later.");
    }
}
