using Shouldly;

namespace Fortrania.Trials.Tests;

public class BlockLookupTrialsTests
{
    [Fact]
    public void Candidates_WhenMoreBlocksAreHeld_ShouldReadWhatTheBaselineDoes()
    {
        // Arrange
        using var benchmarks = new BlockLookupTrials();
        benchmarks.Open();

        // Act
        var among16 = benchmarks.ReadAmong16Blocks();

        // Assert: eight bytes each time, the first of them a one.
        among16.ShouldBe(64 * 9);
        benchmarks.ReadAmong16BlocksOnceMore().ShouldBe(among16);
        benchmarks.ReadAmong32Blocks().ShouldBe(among16);
        benchmarks.ReadAmong64Blocks().ShouldBe(among16);
        benchmarks.ReadAmong128Blocks().ShouldBe(among16);
        benchmarks.ReadAmong1024Blocks().ShouldBe(among16);
    }
}
