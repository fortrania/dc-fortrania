using DeepEqual.Syntax;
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

    [Fact]
    public void TryParseCase_OfTheLineTheDriverWrites_ShouldGiveTheCaseBack()
    {
        // Arrange
        var @case = new BenchmarkCase("quick/double/3x4x5", "quick", "double", "wide", "lehmer", -7, [3, 4, 5]);

        // Act
        var asked = ShimProtocol.TryParseCase(ShimProtocol.FormatCase(12, @case, 5_000_000), out var number);

        // Assert
        number.ShouldBe(12);
        asked.ShouldNotBeNull().ShouldDeepEqual(new ShimCase("double", "wide", "lehmer", -7, 5_000_000, [3, 4, 5]));
    }

    [Fact]
    public void ParseAnswer_OfTheLinesAShimWrites_ShouldGiveThemBack()
    {
        // Act
        var outcome = ShimProtocol.ParseAnswer(ShimProtocol.FormatResult(3, new ShimResult(2000, 8, "11.22", "33.44")), 3, out _);
        var refused = ShimProtocol.ParseAnswer(ShimProtocol.FormatError(3, "it fell" + Environment.NewLine + "over"), 3, out var failure);

        // Assert: a reason is one line, whatever it was given as.
        outcome.ShouldBe(new CaseOutcome(2000, 8, "11.22", "33.44"));
        refused.ShouldBeNull();
        failure.ShouldBe("it fell over");
    }

    [Fact]
    public void ParseValuesHeader_OfTheLinesAShimWrites_ShouldGiveThemBack()
    {
        // Arrange
        var @case = new BenchmarkCase("accuracy/double/3x4x5", "accuracy", "double", "wide", "lehmer", 7, [3, 4, 5], CaseMeasure.Nearness);

        // Act
        var request = ShimProtocol.FormatValuesRequest(9, @case);
        var asked = ShimProtocol.TryParseCase(request, out var number);
        var count = ShimProtocol.ParseValuesHeader(ShimProtocol.FormatValuesHeader(9, 12), 9, out var failure);
        var refused = ShimProtocol.ParseValuesHeader(ShimProtocol.FormatError(9, "this shim gives no values"), 9, out var reason);

        // Assert
        request.ShouldBe("values 9 double wide lehmer 7 0 3 3 4 5");
        ShimProtocol.IsValuesRequest(request).ShouldBeTrue();
        ShimProtocol.IsValuesRequest(ShimProtocol.FormatCase(9, @case, 1)).ShouldBeFalse();
        number.ShouldBe(9);
        asked.ShouldNotBeNull().Parameters.ShouldBe([3, 4, 5]);
        count.ShouldBe(12);
        failure.ShouldBeNull();
        refused.ShouldBeNull();
        reason.ShouldBe("this shim gives no values");
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(-0.0)]
    [InlineData(double.NaN)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(4.9406564584124654E-324)]
    public void ParseValue_OfTheLineAShimWrites_ShouldGiveTheVeryBitsBack(double value)
    {
        // Act
        var read = ShimProtocol.ParseValue(ShimProtocol.FormatValue(value));

        // Assert
        BitConverter.DoubleToInt64Bits(read).ShouldBe(BitConverter.DoubleToInt64Bits(value));
    }

    [Theory]
    [InlineData("3FF")]
    [InlineData("3FF000000000000G")]
    [InlineData("1.0")]
    public void ParseValue_WhenTheLineIsNoSuchNumber_ShouldThrow(string line)
    {
        // Act & Assert
        Should.Throw<BenchmarkException>(() => ShimProtocol.ParseValue(line));
    }

    [Theory]
    [InlineData("values 8 12")]
    [InlineData("values 9 many")]
    [InlineData("result 9 1 1 a b")]
    public void ParseValuesHeader_WhenNoAnswerToTheRequest_ShouldThrow(string line)
    {
        // Act & Assert
        Should.Throw<BenchmarkException>(() => ShimProtocol.ParseValuesHeader(line, 9, out _));
    }

    [Fact]
    public void ParseReady_OfTheLineAShimWrites_ShouldGiveItsGeneratorsBack()
    {
        // Act & Assert
        ShimProtocol.ParseReady(ShimProtocol.FormatReady(["lehmer", "splitmix64"])).ShouldBe(["lehmer", "splitmix64"]);
        ShimProtocol.ParseReady(ShimProtocol.FormatReady([])).ShouldBeEmpty();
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
