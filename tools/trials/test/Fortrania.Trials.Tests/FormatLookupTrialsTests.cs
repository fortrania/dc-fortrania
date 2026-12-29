using Shouldly;

namespace Fortrania.Trials.Tests;

public class FormatLookupTrialsTests
{
    [Fact]
    public void WriteLines_WhenEachWayIsRun_ShouldWriteEveryLineWithoutAFault()
    {
        // Arrange
        using var sut = new FormatLookupTrials();
        sut.Open();

        // Act
        int[] sums =
        [
            sut.WriteByTheFormatFoundFirst(),
            sut.WriteByTheFormatFoundFirstOnceMore(),
            sut.WriteByTheFormatFoundLast(),
            sut.WriteByAFormatReadEachTime(),
            sut.WriteByTheFormatGivenRead(),
        ];

        // Assert
        sums.ShouldAllBe(sum => sum == 0);
        sut.Written.ShouldBe(TrialConfig.Repeats);
    }
}
