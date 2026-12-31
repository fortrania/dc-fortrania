using Shouldly;

namespace Fortrania.Trials.Tests;

public class DiskOpenCloseTrialsTests
{
    [Fact]
    public void Candidates_WhenTheSystemSaysWhichFileItIsAndTheFileHasABuffer_ShouldOpenAndCloseAsTheBaselineDoes()
    {
        // Arrange
        using var benchmarks = new DiskOpenCloseTrials();
        benchmarks.Open();

        // Act
        var byName = benchmarks.OpenAndClose();
        var once = benchmarks.OpenAndCloseOnceMore();
        var bySystem = benchmarks.OpenAndCloseKnownBySystem();
        var withBuffer = benchmarks.OpenAndCloseKnownBySystemWithBuffer();

        // Assert: no statement fails.
        (byName, once, bySystem, withBuffer).ShouldBe((0, 0, 0, 0));
    }
}
