using Shouldly;

namespace Fortrania.Trials.Tests;

public class HeapTrialsTests
{
    [Fact]
    public void Candidate_WhenItCarvesFromTheHeap_ShouldGiveBlocksAlignedAsTheSystemsAre()
    {
        // Arrange
        var benchmarks = new HeapTrials();

        // Act: each sums what its addresses are past a multiple of 16.
        var system = benchmarks.TakeABlockOfTheSystemsForEachUnit();
        var carved = benchmarks.CarveEachUnitFromTheContextsHeap();

        // Assert
        system.ShouldBe(0);
        carved.ShouldBe(0);
    }
}
