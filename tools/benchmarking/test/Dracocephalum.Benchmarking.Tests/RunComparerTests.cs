using Shouldly;

namespace Dracocephalum.Benchmarking.Tests;

public class RunComparerTests
{
    [Fact]
    public void Compare_ShouldHoldEachContendersTimeOverTheReferencesAgainstItsOwnOfTheOtherRun()
    {
        // Arrange: the later run's machine is three times as slow, for all alike; one contender is unchanged by it and one takes half its share.
        var earlier = MakeRun(
            Rounds("a", "reference", 100, 100, 100), Rounds("a", "same", 50, 52, 51), Rounds("a", "mended", 80, 82, 81));
        var later = MakeRun(
            Rounds("a", "reference", 300, 300, 300), Rounds("a", "same", 150, 156, 153), Rounds("a", "mended", 120, 123, 126));

        // Act
        var comparison = RunComparer.Compare(earlier, later, null, null, 0.1);

        // Assert
        comparison.Changes.Select(change => change.Contender).ShouldBe(["mended", "same"]);
        var mended = comparison.Changes[0];
        mended.Before.Ratio.ShouldBe(0.81);
        mended.After.Ratio.ShouldBe(0.41);
        mended.Change.ShouldBe(0.41 / 0.81, 1e-12);
        mended.IsTold.ShouldBeTrue();
        comparison.Changes[1].Change.ShouldBe(1.0, 1e-12);
        comparison.Changes[1].IsTold.ShouldBeFalse();
        comparison.Changes.ShouldAllBe(change => !change.HasOtherBits && !change.HasOtherData);
        comparison.EarlierOnly.ShouldBe(0);
        comparison.LaterOnly.ShouldBe(0);
    }

    [Theory]
    [InlineData(100, 104, 108, 0.1, false)] // by less than the part asked for, though the rounds lie apart
    [InlineData(98, 130, 160, 0.1, false)] // by more, but the later run's rounds reach the earlier's
    [InlineData(60, 80, 96, 0.1, false)] // faster by more, but the later run's rounds reach the earlier's from below
    [InlineData(120, 125, 130, 0.1, true)] // slower
    [InlineData(70, 72, 74, 0.1, true)] // faster
    [InlineData(120, 125, 130, 0.5, false)] // slower by less than the half asked for
    [InlineData(86, 87, 88, 0.1, true)] // faster by a tenth of the later time and more
    [InlineData(89, 90, 91, 0.1, false)] // and by less: the part is of the smaller of the two, so that faster and slower are asked alike
    [InlineData(92, 92, 92, 0.1, false)]
    public void Compare_ShouldTellAChangeWhereTheRoundsLieApartAndTheMiddlesDifferByThePart(long first, long second, long third, double beyond, bool expected)
    {
        // Arrange: the earlier run's rounds are 95 to 99 of the reference's hundred.
        var earlier = MakeRun(Rounds("a", "reference", 100, 100, 100), Rounds("a", "other", 95, 97, 99));
        var later = MakeRun(Rounds("a", "reference", 100, 100, 100), Rounds("a", "other", first, second, third));

        // Act
        var change = RunComparer.Compare(earlier, later, null, null, beyond).Changes.ShouldHaveSingleItem();

        // Assert
        change.IsTold.ShouldBe(expected);
    }

    [Fact]
    public void Compare_WhenAResultHasOtherBitsOfTheSameData_ShouldSayItWhateverTheTimes()
    {
        // Arrange
        var earlier = MakeRun(Rounds("a", "reference", 100, 100, 100), Rounds("a", "other", 50, 50, 50));
        var later = MakeRun(Rounds("a", "reference", 100, 100, 100), Rounds("a", "other", 50, 50, 50, result: "9.9"));

        // Act
        var change = RunComparer.Compare(earlier, later, null, null, 0.1).Changes.ShouldHaveSingleItem();

        // Assert
        change.HasOtherBits.ShouldBeTrue();
        change.HasOtherData.ShouldBeFalse();
        change.IsTold.ShouldBeFalse();
    }

    [Fact]
    public void Compare_WhenTheDataIsOther_ShouldHoldNeitherBitsNorTimesAgainstEachOther()
    {
        // Arrange: half the time, of other data: another product.
        var earlier = MakeRun(Rounds("a", "reference", 100, 100, 100), Rounds("a", "other", 50, 50, 50));
        var later = MakeRun(Rounds("a", "reference", 100, 100, 100), Rounds("a", "other", 25, 25, 25, input: "7.7", result: "9.9"));

        // Act
        var change = RunComparer.Compare(earlier, later, null, null, 0.1).Changes.ShouldHaveSingleItem();

        // Assert
        change.HasOtherData.ShouldBeTrue();
        change.HasOtherBits.ShouldBeFalse();
        change.IsTold.ShouldBeFalse();
    }

    [Fact]
    public void Compare_ShouldLookAtWhatBothRunsHaveAndCountTheCasesOfOneAlone()
    {
        // Arrange: the reference against itself is of neither; a contender and two cases are of one run alone.
        var earlier = MakeRun(
            Rounds("a", "reference", 100, 100, 100), Rounds("a", "reference#control", 101, 99, 100), Rounds("a", "other", 50, 50, 50), Rounds("a", "gone", 50, 50, 50),
            Rounds("old", "reference", 100, 100, 100), Rounds("old", "other", 50, 50, 50));
        var later = MakeRun(
            Rounds("a", "reference", 100, 100, 100), Rounds("a", "reference#control", 101, 99, 100), Rounds("a", "other", 50, 50, 50), Rounds("a", "new", 50, 50, 50),
            Rounds("b", "reference", 100, 100, 100), Rounds("b", "other", 50, 50, 50),
            Rounds("c", "reference", 100, 100, 100), Rounds("c", "other", 50, 50, 50));

        // Act
        var comparison = RunComparer.Compare(earlier, later, null, null, 0.1);

        // Assert
        var change = comparison.Changes.ShouldHaveSingleItem();
        (change.Case, change.Contender).ShouldBe(("a", "other"));
        comparison.EarlierOnly.ShouldBe(1);
        comparison.LaterOnly.ShouldBe(2);
    }

    [Fact]
    public void Compare_WhenContendersAndCasesAreNamed_ShouldLookAtThoseAlone()
    {
        // Arrange
        var earlier = MakeRun(
            Rounds("x/1", "reference", 100, 100, 100), Rounds("x/1", "one", 50, 50, 50), Rounds("x/1", "two", 50, 50, 50),
            Rounds("y/1", "reference", 100, 100, 100), Rounds("y/1", "one", 50, 50, 50));
        var later = earlier;

        // Act
        var comparison = RunComparer.Compare(earlier, later, ["one"], "x/", 0.1);

        // Assert
        var change = comparison.Changes.ShouldHaveSingleItem();
        (change.Case, change.Contender).ShouldBe(("x/1", "one"));
        comparison.EarlierOnly.ShouldBe(0);
    }

    [Fact]
    public void Compare_WhenTheRunsAreAgainstTwoReferencesOrOfTwoSuites_ShouldRefuse()
    {
        // Arrange
        var run = MakeRun(Rounds("a", "reference", 100, 100, 100), Rounds("a", "other", 50, 50, 50));

        // Act and assert
        Should.Throw<BenchmarkException>(() => RunComparer.Compare(run, run with { Reference = "other" }, null, null, 0.1)).Message.ShouldContain("two references");
        Should.Throw<BenchmarkException>(() => RunComparer.Compare(run, run with { Suite = "another" }, null, null, 0.1)).Message.ShouldContain("two suites");
    }

    internal static RunRecord MakeRun(params Measurement[][] measurements) =>
        new(
            "suite",
            "quick",
            new DateTimeOffset(2026, 1, 2, 3, 4, 0, TimeSpan.Zero),
            new MachineContext("a processor", "X64", 8, "a system"),
            "reference",
            new RunSettings(3, 3, 1_000_000, 0, 0),
            [],
            [.. measurements.SelectMany(each => each)]);

    internal static Measurement[] Rounds(string @case, string contender, long first, long second, long third, string input = "1.1", string result = "2.2") =>
    [
        new(@case, contender, 1, new CaseOutcome(first, 1, input, result), null),
        new(@case, contender, 2, new CaseOutcome(second, 1, input, result), null),
        new(@case, contender, 3, new CaseOutcome(third, 1, input, result), null),
    ];
}
