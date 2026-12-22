using Shouldly;

namespace Dracocephalum.Benchmarking.Tests;

public class RunSummarizerTests
{
    [Fact]
    public void Summarize_ShouldTakeEachRatioWithinItsRoundAndThenTheMedian()
    {
        // Arrange: the machine is two fifths slower in the second round, for both, so the ratio of the round stands.
        Measurement[] measurements =
        [
            Measure("a", "reference", 1, 100),
            Measure("a", "other", 1, 150),
            Measure("a", "reference", 2, 140),
            Measure("a", "other", 2, 182),
            Measure("a", "reference", 3, 100),
            Measure("a", "other", 3, 120),
        ];

        // Act
        var summary = RunSummarizer.Summarize(measurements, "reference").ShouldHaveSingleItem();

        // Assert
        summary.Contender.ShouldBe("other");
        summary.Rounds.ShouldBe(3);
        summary.Ratio.ShouldBe(1.3);
        summary.Least.ShouldBe(1.2);
        summary.Most.ShouldBe(1.5);
        summary.NanosecondsEach.ShouldBe(120);
        summary.DisturbedRounds.ShouldBe(0);
        summary.HasTheReferenceData.ShouldBeTrue();
        summary.HasTheReferenceResult.ShouldBeTrue();
        summary.Failure.ShouldBeNull();
    }

    [Fact]
    public void Summarize_WhenAContenderTookFarLongerInOneRound_ShouldSetTheRoundAside()
    {
        // Arrange: in the third round the other contender takes three
        // times its time of the rest and the reference does not, as
        // something that takes more from the one than from the other
        // does; the round's ratio is of the machine.
        Measurement[] measurements =
        [
            Measure("a", "reference", 1, 100),
            Measure("a", "other", 1, 120),
            Measure("a", "reference", 2, 100),
            Measure("a", "other", 2, 130),
            Measure("a", "reference", 3, 100),
            Measure("a", "other", 3, 390),
            Measure("a", "reference", 4, 100),
            Measure("a", "other", 4, 125),
        ];

        // Act
        var summary = RunSummarizer.Summarize(measurements, "reference").ShouldHaveSingleItem();

        // Assert
        summary.DisturbedRounds.ShouldBe(1);
        summary.Rounds.ShouldBe(3);
        summary.Most.ShouldBe(1.3);
        summary.Ratio.ShouldBe(1.25);
    }

    [Fact]
    public void Summarize_WhenTheReferenceTookFarLongerInOneRound_ShouldSetTheRoundAsideForEveryContender()
    {
        // Arrange
        Measurement[] measurements =
        [
            Measure("a", "reference", 1, 100),
            Measure("a", "other", 1, 120),
            Measure("a", "third", 1, 200),
            Measure("a", "reference", 2, 300),
            Measure("a", "other", 2, 120),
            Measure("a", "third", 2, 200),
            Measure("a", "reference", 3, 100),
            Measure("a", "other", 3, 120),
            Measure("a", "third", 3, 200),
        ];

        // Act
        var summaries = RunSummarizer.Summarize(measurements, "reference");

        // Assert
        summaries.ShouldAllBe(summary => summary.DisturbedRounds == 1 && summary.Rounds == 2 && summary.Least == summary.Most);
    }

    [Fact]
    public void Summarize_WhenThereAreTooFewRoundsToSayWhichIsOdd_ShouldSetNoneAside()
    {
        // Arrange: two rounds, one four times the other: nothing says which of them the machine disturbed.
        Measurement[] measurements =
        [
            Measure("a", "reference", 1, 100),
            Measure("a", "other", 1, 100),
            Measure("a", "reference", 2, 100),
            Measure("a", "other", 2, 400),
        ];

        // Act
        var summary = RunSummarizer.Summarize(measurements, "reference").ShouldHaveSingleItem();

        // Assert
        summary.DisturbedRounds.ShouldBe(0);
        summary.Rounds.ShouldBe(2);
    }

    [Fact]
    public void Summarize_WhenTheRoundsAreEven_ShouldGiveTheMeanOfTheMiddleTwo()
    {
        // Arrange
        Measurement[] measurements =
        [
            Measure("a", "reference", 1, 100),
            Measure("a", "other", 1, 100),
            Measure("a", "reference", 2, 100),
            Measure("a", "other", 2, 300),
        ];

        // Act
        var summary = RunSummarizer.Summarize(measurements, "reference").ShouldHaveSingleItem();

        // Assert
        summary.Ratio.ShouldBe(2.0);
    }

    [Fact]
    public void Summarize_WhenChecksumsDiffer_ShouldSayWhichDid()
    {
        // Arrange: the same data and other bits in the result; then other data.
        Measurement[] measurements =
        [
            new("a", "reference", 1, new CaseOutcome(100, 1, "data", "bits"), null),
            new("a", "rounded", 1, new CaseOutcome(100, 1, "data", "other"), null),
            new("a", "fed", 1, new CaseOutcome(100, 1, "else", "bits"), null),
        ];

        // Act
        var summaries = RunSummarizer.Summarize(measurements, "reference");

        // Assert
        summaries.Single(summary => summary.Contender == "rounded").HasTheReferenceResult.ShouldBeFalse();
        summaries.Single(summary => summary.Contender == "rounded").HasTheReferenceData.ShouldBeTrue();
        summaries.Single(summary => summary.Contender == "fed").HasTheReferenceData.ShouldBeFalse();
    }

    [Fact]
    public void Summarize_WhenAContenderFailed_ShouldCountTheRoundsItDidNot()
    {
        // Arrange
        Measurement[] measurements =
        [
            Measure("a", "reference", 1, 100),
            new("a", "other", 1, null, "it fell over"),
            Measure("a", "reference", 2, 100),
            Measure("a", "other", 2, 130),
        ];

        // Act
        var summary = RunSummarizer.Summarize(measurements, "reference").ShouldHaveSingleItem();

        // Assert
        summary.Rounds.ShouldBe(1);
        summary.Ratio.ShouldBe(1.3);
        summary.Failure.ShouldBe("it fell over");
    }

    [Fact]
    public void Summarize_WhenAContenderNeverRan_ShouldGiveNoRatio()
    {
        // Arrange
        Measurement[] measurements = [Measure("a", "reference", 1, 100), new("a", "other", 1, null, "it never started")];

        // Act
        var summary = RunSummarizer.Summarize(measurements, "reference").ShouldHaveSingleItem();

        // Assert
        summary.Rounds.ShouldBe(0);
        summary.Ratio.ShouldBe(double.NaN);
        summary.NanosecondsEach.ShouldBe(double.NaN);
    }

    [Theory]
    [InlineData(104, true)]
    [InlineData(120, false)]
    public void IsSettled_ShouldHoldWhereTheRatiosRangeWithinThePartGiven(long last, bool expected)
    {
        // Arrange: ratios of 1.00, 1.02 and the last, to range within a twentieth of their median.
        Measurement[] measurements =
        [
            Measure("a", "reference", 1, 100),
            Measure("a", "other", 1, 100),
            Measure("a", "reference", 2, 100),
            Measure("a", "other", 2, 102),
            Measure("a", "reference", 3, 100),
            Measure("a", "other", 3, last),
            Measure("b", "reference", 1, 100),
            Measure("b", "other", 1, 900),
        ];

        // Act
        var isSettled = RunSummarizer.IsSettled(measurements, "a", "reference", 0.05);

        // Assert
        isSettled.ShouldBe(expected);
    }

    [Fact]
    public void IsSettled_WhenNothingWasMeasuredAgainstTheReference_ShouldNotHold()
    {
        // Arrange
        Measurement[] measurements = [Measure("a", "reference", 1, 100)];

        // Act & Assert
        RunSummarizer.IsSettled(measurements, "a", "reference", 0.5).ShouldBeFalse();
    }

    private static Measurement Measure(string @case, string contender, int round, long nanoseconds) =>
        new(@case, contender, round, new CaseOutcome(nanoseconds, 1, "data", "bits"), null);
}
