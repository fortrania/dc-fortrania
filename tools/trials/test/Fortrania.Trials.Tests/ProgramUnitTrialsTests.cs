using Shouldly;

namespace Fortrania.Trials.Tests;

public class ProgramUnitTrialsTests
{
    [Fact]
    public void Candidates_WhenTheyNoteTheProgramUnitOnceMore_ShouldReadWhatTheBaselineReads()
    {
        // Arrange
        using var benchmarks = new ProgramUnitTrials();
        benchmarks.Open();

        // Act
        var read = benchmarks.ReadRecord();
        var stored = benchmarks.ReadRecordAndStoreOnceMore();
        var storedBy = benchmarks.Noted;
        var passed = benchmarks.ReadRecordAndPassOnceMore();
        var numbered = benchmarks.ReadRecordAndStoreUnitAndRecordOnceMore();

        // Assert: every record is filled with its own number, and each
        // of the eight is read eight times.
        read.ShouldBe(8 * (1 + 2 + 3 + 4 + 5 + 6 + 7 + 8));
        stored.ShouldBe(read);
        passed.ShouldBe(read);
        numbered.ShouldBe(read);
        benchmarks.NotedRecord.ShouldBe(8);
        storedBy.ShouldBeSameAs(ProgramUnitTrials.ProgramUnits.READER.Value);
    }
}
