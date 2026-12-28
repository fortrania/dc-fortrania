using Shouldly;

namespace Fortrania.Trials.Tests;

public class CallOutTrialsTests
{
    [Fact]
    public void Counted_WhenSetBesideACopyOpenedForEveryCall_ShouldGiveTheSameBitsAndLeaveTheContextAsItWas()
    {
        // Arrange
        using var benchmarks = new CallOutTrials();
        benchmarks.Make();

        // Act: each pair twice, so that a count left wrong by the first
        // would show in the second.
        double[] before = [benchmarks.CopyOpenedForNoBuffers(), benchmarks.CopyOpenedForABuffer(), benchmarks.HostCalled(), benchmarks.ByNameAskingTheRegion()];
        double[] now = [benchmarks.CountedForNoBuffers(), benchmarks.CountedForABuffer(), benchmarks.HostCalledCounted(), benchmarks.ByNameAskingTheContext()];
        double[] again = [benchmarks.CountedForNoBuffers(), benchmarks.CountedForABuffer(), benchmarks.HostCalledCounted(), benchmarks.ByNameAskingTheContext()];

        // Assert
        now.Select(BitConverter.DoubleToInt64Bits).ShouldBe(before.Select(BitConverter.DoubleToInt64Bits));
        again.Select(BitConverter.DoubleToInt64Bits).ShouldBe(before.Select(BitConverter.DoubleToInt64Bits));
        before[0].ShouldBe(TrialConfig.Repeats * 0.75);
    }
}
