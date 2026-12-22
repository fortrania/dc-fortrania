using Shouldly;

namespace Dracocephalum.Benchmarking.Tests;

public class StepDistanceTests
{
    [Fact]
    public void GetSteps_OfDoubles_ShouldCountTheValuesBetween()
    {
        // Arrange
        var next = BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(1.0) + 3);

        // Act & Assert
        StepDistance.GetSteps(1.0, 1.0).ShouldBe(0);
        StepDistance.GetSteps(next, 1.0).ShouldBe(3);
        StepDistance.GetSteps(1.0, next).ShouldBe(3);
        StepDistance.GetSteps(-next, -1.0).ShouldBe(3);
    }

    [Fact]
    public void GetSteps_AcrossNought_ShouldCountThroughIt()
    {
        // Act & Assert: the smallest value above nought, nought, and the smallest below.
        StepDistance.GetSteps(double.Epsilon, -double.Epsilon).ShouldBe(2);
        StepDistance.GetSteps(0.0, -0.0).ShouldBe(0);
        StepDistance.GetSteps(float.Epsilon, -float.Epsilon).ShouldBe(2);
    }

    [Fact]
    public void GetSteps_OfSingles_ShouldCountInSingles()
    {
        // Arrange
        var next = BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits(1.0f) + 1);

        // Act & Assert
        StepDistance.GetSteps(next, 1.0f).ShouldBe(1);
        StepDistance.GetSteps(-1.0f, -next).ShouldBe(1);
    }

    [Fact]
    public void GetSteps_OfTheFarthestApart_ShouldNotOverflow()
    {
        // Act & Assert
        StepDistance.GetSteps(double.MaxValue, -double.MaxValue).ShouldNotBeNull().ShouldBeGreaterThan(1.8e19);
    }

    [Fact]
    public void GetSteps_WhenOneIsNoNumberOrInfinite_ShouldGiveNoDistanceUnlessTheyAreTheSame()
    {
        // Act & Assert
        StepDistance.GetSteps(double.NaN, 1.0).ShouldBeNull();
        StepDistance.GetSteps(1.0, double.PositiveInfinity).ShouldBeNull();
        StepDistance.GetSteps(double.PositiveInfinity, double.PositiveInfinity).ShouldBe(0);
        StepDistance.GetSteps(float.NaN, 1.0f).ShouldBeNull();
        StepDistance.GetSteps(float.NegativeInfinity, float.NegativeInfinity).ShouldBe(0);
    }
}
