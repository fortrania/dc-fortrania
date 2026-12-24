using Shouldly;

namespace Fortrania.Trials.Tests;

public class DirectTextTrialsTests
{
    [Fact]
    public void Candidates_WhenTextGoesByRecordNumber_ShouldWriteAndReadWhatTheBaselinesDo()
    {
        // Arrange
        using var benchmarks = new DirectTextTrials();
        benchmarks.Open();

        // Act
        var written = benchmarks.WriteLinesInSequence();
        var writtenOnceMore = benchmarks.WriteLinesInSequenceOnceMore();
        var writtenByNumber = benchmarks.WriteRecordsByNumber();
        var read = benchmarks.ReadLinesInSequence();
        var readByNumber = benchmarks.ReadRecordsByNumber();

        // Assert: no statement fails, and every record begins with the
        // last three bits of its number as a digit, each of the eight
        // values eight times.
        written.ShouldBe(0);
        writtenOnceMore.ShouldBe(0);
        writtenByNumber.ShouldBe(0);
        read.ShouldBe(8 * (0 + 1 + 2 + 3 + 4 + 5 + 6 + 7));
        readByNumber.ShouldBe(read);
    }
}
