using Shouldly;

namespace Dracocephalum.Benchmarking.Tests;

public class ShimProtocolTests
{
    [Fact]
    public void FormatCase_ShouldGiveEveryWordAShimReads()
    {
        // Arrange
        var @case = new BenchmarkCase("quick/double/3x4x5", "quick", "double", "wide", "lehmer", 7, [3, 4, 5]);

        // Act
        var line = ShimProtocol.FormatCase(12, @case, 5_000_000);

        // Assert
        line.ShouldBe("case 12 double wide lehmer 7 5000000 3 3 4 5");
    }

    [Fact]
    public void ParseReady_WhenAShimNamesItsGenerators_ShouldGiveThem()
    {
        // Act
        var generators = ShimProtocol.ParseReady("ready lehmer splitmix64");

        // Assert
        generators.ShouldBe(["lehmer", "splitmix64"]);
    }

    [Fact]
    public void ParseReady_WhenTheLineIsNoShimsFirst_ShouldThrow()
    {
        // Act & Assert
        Should.Throw<BenchmarkException>(() => ShimProtocol.ParseReady("hello"));
    }

    [Fact]
    public void ParseAnswer_WhenAResult_ShouldGiveTheOutcome()
    {
        // Act
        var outcome = ShimProtocol.ParseAnswer("result 3 2000 8 11.22 33.44", 3, out var failure);

        // Assert
        outcome.ShouldBe(new CaseOutcome(2000, 8, "11.22", "33.44"));
        outcome.ShouldNotBeNull().NanosecondsEach.ShouldBe(250);
        failure.ShouldBeNull();
    }

    [Fact]
    public void ParseAnswer_WhenAnError_ShouldGiveItsReason()
    {
        // Act
        var outcome = ShimProtocol.ParseAnswer("error 3 the type is not one this shim has", 3, out var failure);

        // Assert
        outcome.ShouldBeNull();
        failure.ShouldBe("the type is not one this shim has");
    }

    [Theory]
    [InlineData("result 4 2000 8 11.22 33.44")]
    [InlineData("result 3 0 8 11.22 33.44")]
    [InlineData("result 3 2000 0 11.22 33.44")]
    [InlineData("result 3 2000 8 11.22")]
    [InlineData("result 3 soon 8 11.22 33.44")]
    [InlineData("ready lehmer")]
    [InlineData("")]
    public void ParseAnswer_WhenNoAnswerToTheCase_ShouldThrow(string line)
    {
        // Act & Assert
        Should.Throw<BenchmarkException>(() => ShimProtocol.ParseAnswer(line, 3, out _));
    }
}
