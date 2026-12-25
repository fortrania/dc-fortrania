using Shouldly;

namespace Fortrania.Trials.Tests;

public class NumberTextTrialsTests
{
    [Fact]
    public void WriteLines_WhenEachWayIsRun_ShouldWriteEveryLineWithoutAFault()
    {
        // Arrange
        using var sut = new NumberTextTrials();
        sut.Open();

        // Act & Assert: each way writes its lines, and none fails.
        sut.WriteText().ShouldBe(0);
        sut.WriteFixed().ShouldBe(0);
        sut.WriteWithAnExponent().ShouldBe(0);
        sut.WriteScientific().ShouldBe(0);
        sut.WriteGeneral().ShouldBe(0);
        sut.WriteWholeNumbers().ShouldBe(0);
        sut.WriteByAList().ShouldBe(0);
        sut.Written.ShouldBe(TrialConfig.Repeats);
    }
}
