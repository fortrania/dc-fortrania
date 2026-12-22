using Dracocephalum.Benchmarking.Shims.Matmul;
using Shouldly;

namespace Dracocephalum.Benchmarking.Tests;

/// <summary>
/// The kernel's shim of the suite <c>matmul</c> answers as the driver
/// reads, and works on the data the Fortran shim beside it works on: the
/// checksums here are what that one printed, built by the reference
/// compiler, of the same lines.
/// </summary>
public class KernelShimTests
{
    [Theory]
    [InlineData("case 1 double uniform lehmer 1 1 3 3 3 3", "1026820273.1812149003")]
    [InlineData("case 1 single wide lehmer 7 1 3 64 64 64", "1945832836.62101900")]
    public void Run_OfACase_ShouldWorkOnTheDataTheFortranShimDoes(string line, string checksumOfData)
    {
        // Arrange
        using var input = new StringReader(line + Environment.NewLine + "quit" + Environment.NewLine);
        using var output = new StringWriter();

        // Act
        KernelShim.Run(input, output);

        // Assert: it says it is ready, and gives a result the driver reads.
        var lines = output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        lines.Length.ShouldBe(2);
        ShimProtocol.ParseReady(lines[0]).ShouldBe(["lehmer"]);
        var outcome = ShimProtocol.ParseAnswer(lines[1], 1, out var failure).ShouldNotBeNull();
        failure.ShouldBeNull();
        outcome.InputChecksum.ShouldBe(checksumOfData);
    }

    [Fact]
    public void Run_OfTheSameCaseTwice_ShouldGiveTheSameResult()
    {
        // Arrange
        const string Line = "case {0} double wide lehmer 5 1 3 17 5 9";
        using var input = new StringReader(string.Format(System.Globalization.CultureInfo.InvariantCulture, Line, 1) + Environment.NewLine + string.Format(System.Globalization.CultureInfo.InvariantCulture, Line, 2) + Environment.NewLine);
        using var output = new StringWriter();

        // Act
        KernelShim.Run(input, output);

        // Assert
        var lines = output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        var first = ShimProtocol.ParseAnswer(lines[1], 1, out _).ShouldNotBeNull();
        var second = ShimProtocol.ParseAnswer(lines[2], 2, out _).ShouldNotBeNull();
        second.ResultChecksum.ShouldBe(first.ResultChecksum);
        second.InputChecksum.ShouldBe(first.InputChecksum);
    }

    [Fact]
    public void Run_WhenAskedForValues_ShouldGiveTheProduct()
    {
        // Arrange: one product of two values, which no order of adding changes.
        var generator = new LehmerGenerator(77);
        var left = generator.Draw(isWide: true);
        var right = generator.Draw(isWide: true);
        using var input = new StringReader("values 1 double wide lehmer 77 0 3 1 1 1" + Environment.NewLine);
        using var output = new StringWriter();

        // Act
        KernelShim.Run(input, output);

        // Assert
        var lines = output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        ShimProtocol.ParseValuesHeader(lines[1], 1, out _).ShouldBe(1);
        ShimProtocol.ParseValue(lines[2]).ShouldBe(left * right);
    }

    [Theory]
    [InlineData("3 3 2 4")]
    [InlineData("6 3 2 4 1 1 5")]
    [InlineData("6 3 2 4 2 3 5")]
    [InlineData("6 3 2 4 -1 -2 0")]
    [InlineData("6 3 2 4 -3 1 1")]
    public void Run_OfSections_ShouldWorkOnTheSameValuesAndGiveTheSameProductAsOfWholeArrays(string sizes)
    {
        // Arrange: the checksum of the data and the first value are what
        // the Fortran shim printed of these lines, built by the reference
        // compiler, whichever way the matrices lie in their arrays.
        using var input = new StringReader($"case 1 double uniform lehmer 5 1 {sizes}{Environment.NewLine}values 2 double uniform lehmer 5 0 {sizes}{Environment.NewLine}");
        using var output = new StringWriter();

        // Act
        KernelShim.Run(input, output);

        // Assert
        var lines = output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        var outcome = ShimProtocol.ParseAnswer(lines[1], 1, out _).ShouldNotBeNull();
        outcome.InputChecksum.ShouldBe("590736632.1673695888");
        outcome.ResultChecksum.ShouldBe("1714913003.1107239999");
        ShimProtocol.ParseValuesHeader(lines[2], 2, out _).ShouldBe(6);
        lines[3].ShouldBe("BFC1D81AB9D56228");
        lines[8].ShouldBe("3FD636AC29939A00");
    }

    [Theory]
    [InlineData("6 3 2 4 0 1 0")]
    [InlineData("6 3 2 4 1 0 0")]
    [InlineData("6 3 2 4 1 1 -1")]
    [InlineData("4 3 2 4 1")]
    public void Run_OfSectionsThatLieNoWay_ShouldAnswerWithAnError(string sizes)
    {
        // Arrange
        using var input = new StringReader($"case 1 double uniform lehmer 5 1 {sizes}{Environment.NewLine}");
        using var output = new StringWriter();

        // Act
        KernelShim.Run(input, output);

        // Assert
        var lines = output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        ShimProtocol.ParseAnswer(lines[1], 1, out var failure).ShouldBeNull();
        failure.ShouldNotBeNull();
    }

    [Theory]
    [InlineData("case 4 double uniform other 1 1 3 3 3 3", "generator")]
    [InlineData("case 4 double odd lehmer 1 1 3 3 3 3", "kind of data")]
    [InlineData("case 4 quad uniform lehmer 1 1 3 3 3 3", "type")]
    [InlineData("case 4 double uniform lehmer 1 1 2 3 3", "not of three sizes")]
    public void Run_OfALineItCannotTake_ShouldAnswerWithAnErrorAndGoOn(string line, string reason)
    {
        // Arrange
        using var input = new StringReader(line + Environment.NewLine + "case 5 double uniform lehmer 1 1 3 2 2 2" + Environment.NewLine);
        using var output = new StringWriter();

        // Act
        KernelShim.Run(input, output);

        // Assert
        var lines = output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        ShimProtocol.ParseAnswer(lines[1], 4, out var failure).ShouldBeNull();
        failure.ShouldNotBeNull().ShouldContain(reason);
        ShimProtocol.ParseAnswer(lines[2], 5, out _).ShouldNotBeNull();
    }
}
