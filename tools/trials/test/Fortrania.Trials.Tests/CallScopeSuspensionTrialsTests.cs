using Shouldly;

namespace Fortrania.Trials.Tests;

public class CallScopeSuspensionTrialsTests
{
    [Fact]
    public void Suspended_WhenSetBesideACopyOpenedForEveryCall_ShouldGiveTheSameBitsAndLeaveTheContextAsItWas()
    {
        // Arrange
        using var benchmarks = new CallScopeSuspensionTrials();
        benchmarks.Make();

        // Act: each pair twice, so that a count left wrong by the first
        // would show in the second.
        double[] before = [benchmarks.CopyOpenedForNoBuffers(), benchmarks.CopyOpenedForABuffer(), benchmarks.HostCalled(), benchmarks.ByNameAskingTheRegion()];
        double[] now = [benchmarks.SuspendedForNoBuffers(), benchmarks.SuspendedForABuffer(), benchmarks.HostCalledSuspended(), benchmarks.ByNameAskingTheContext()];
        double[] again = [benchmarks.SuspendedForNoBuffers(), benchmarks.SuspendedForABuffer(), benchmarks.HostCalledSuspended(), benchmarks.ByNameAskingTheContext()];

        // Assert
        now.Select(BitConverter.DoubleToInt64Bits).ShouldBe(before.Select(BitConverter.DoubleToInt64Bits));
        again.Select(BitConverter.DoubleToInt64Bits).ShouldBe(before.Select(BitConverter.DoubleToInt64Bits));
        before[0].ShouldBe(TrialConfig.Repeats * 0.75);
    }
}
