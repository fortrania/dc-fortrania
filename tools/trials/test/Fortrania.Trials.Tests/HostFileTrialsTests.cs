using Shouldly;

namespace Fortrania.Trials.Tests;

public class HostFileTrialsTests
{
    [Fact]
    public void Candidates_WhenTheCallScopeIsSuspendedAroundTheFile_ShouldReadAndWriteWhatTheBaselinesDo()
    {
        // Arrange
        using var sut = new HostFileTrials();
        sut.Open();

        // Act
        int[] written =
        [
            sut.WriteLines(),
            sut.WriteLinesOnceMore(),
            sut.WriteLinesSuspendingTheCallScope(),
            sut.WriteRecords(),
            sut.WriteRecordsOnceMore(),
            sut.WriteRecordsSuspendingTheCallScope(),
        ];
        int[] read =
        [
            sut.ReadRecords(),
            sut.ReadRecordsOnceMore(),
            sut.ReadRecordsSuspendingTheCallScope(),
        ];

        // Assert: no statement fails, and both files read alike.
        written.ShouldAllBe(sum => sum == 0);
        read.ShouldAllBe(sum => sum == read[0]);
        read[0].ShouldBeGreaterThan(0);
    }
}
