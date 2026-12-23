using Shouldly;

namespace Dracocephalum.Benchmarking.Tests;

public class CasesLeftOutTests
{
    [Theory]
    [InlineData("quick/double/3x3x3", true)] // a side of one figure
    [InlineData("quick/double/8x8x8", true)]
    [InlineData("quick/double/24x24x24", false)]
    [InlineData("ladder/single/100x100x100", true)] // single precision, whatever its size
    [InlineData("ladder/double/100x100x100", false)]
    [InlineData("sections/double/3x4x5:2x-1x8", false)] // a name that goes on past the sides is another's
    public void Holds_ShouldBeOfTheCasesAPatternFits(string name, bool expected)
    {
        // Arrange: the smallest cubes, and one precision.
        var leftOut = new CasesLeftOut("library", [@"/\dx\dx\d$", "/single/"]);

        // Act and assert
        leftOut.Holds(name).ShouldBe(expected);
    }

    [Fact]
    public void Holds_WhenNothingIsLeftOut_ShouldBeOfNoCase() =>
        new CasesLeftOut("library", []).Holds("quick/double/3x3x3").ShouldBeFalse();

    [Theory]
    [InlineData("(")]
    [InlineData(@"(\d)\1")]
    public void Constructor_WhenAPatternCannotBeFollowed_ShouldSayWhoseAndWhich(string pattern)
    {
        // Act: one that is no pattern, and one that would go back over what it read.
        var exception = Should.Throw<BenchmarkException>(() => new CasesLeftOut("library", [pattern]));

        // Assert
        exception.Message.ShouldContain("'library'");
        exception.Message.ShouldContain(pattern);
    }
}
