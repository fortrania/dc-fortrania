using Shouldly;

namespace Fortrania.Trials.Tests;

public class RecordRewriteTrialsTests
{
    [Fact]
    public void Candidates_WhenTheFileHasABuffer_ShouldRewriteItsRecordsAsTheBaselineDoes()
    {
        // Arrange
        using var benchmarks = new RecordRewriteTrials();
        benchmarks.Open();

        // Act
        var plain = benchmarks.RewriteRecords();
        var once = benchmarks.RewriteRecordsOnceMore();
        var buffered = benchmarks.RewriteRecordsWithBuffer();

        // Assert: no statement fails.
        plain.ShouldBe(0);
        once.ShouldBe(0);
        buffered.ShouldBe(0);
    }
}
