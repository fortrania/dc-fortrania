using Shouldly;

namespace Dracocephalum.Benchmarking.Tests;

public class CaseExpanderTests
{
    [Fact]
    public void Expand_WhenCasesAreWrittenOut_ShouldGiveOneForEachType()
    {
        // Arrange
        var set = new SetOptions { Generator = "lehmer", Kind = "uniform", Types = ["double", "single"], Seed = 10, Cases = [[3, 3, 3], [4, 5, 6]] };

        // Act
        var cases = CaseExpander.Expand("quick", set);

        // Assert: the types of one case share its seed, and the next case takes the next.
        cases.Select(@case => @case.Id).ShouldBe(["quick/double/3x3x3", "quick/single/3x3x3", "quick/double/4x5x6", "quick/single/4x5x6"]);
        cases.Select(@case => @case.Seed).ShouldBe([10, 10, 11, 11]);
        cases[2].ShouldBeEquivalentTo(new BenchmarkCase("quick/double/4x5x6", "quick", "double", "uniform", "lehmer", 11, [4, 5, 6]));
    }

    [Fact]
    public void Expand_WhenAScan_ShouldGiveACaseForEveryValueOfItsRange()
    {
        // Arrange: the first and the last parameter follow the range, and the second is given.
        var set = new SetOptions
        {
            Generator = "lehmer",
            Kind = "uniform",
            Scans = [new SetOptions.ScanOptions { Parameters = ["n", "8", "n"], From = 2, To = 9, Step = 3 }],
        };

        // Act
        var cases = CaseExpander.Expand("ladder", set);

        // Assert: 2, 5 and 8; the range's end is taken only where a step lands on it.
        cases.Select(@case => @case.Id).ShouldBe(["ladder/double/2x8x2", "ladder/double/5x8x5", "ladder/double/8x8x8"]);

        // Each knows its scan and where in it it stands, for what is read along a scan.
        cases.Select(@case => @case.Scan).Distinct().ShouldBe(["ladder/double, scan 1, nx8xn"]);
        cases.Select(@case => @case.ScanPosition).ShouldBe([0, 1, 2]);
    }

    [Fact]
    public void Expand_WhenCasesAndScans_ShouldGiveTheCasesFirst()
    {
        // Arrange
        var set = new SetOptions
        {
            Generator = "lehmer",
            Kind = "uniform",
            Cases = [[1, 1, 1]],
            Scans = [new SetOptions.ScanOptions { Parameters = ["n", "2"], From = 5, To = 5 }],
        };

        // Act
        var cases = CaseExpander.Expand("odd", set);

        // Assert
        cases.Select(@case => @case.Id).ShouldBe(["odd/double/1x1x1", "odd/double/5x2"]);
        cases.Select(@case => @case.Scan).ShouldBe([null, "odd/double, scan 1, nx2"]);
    }

    [Theory]
    [InlineData("n", 0)]
    [InlineData("n", -1)]
    [InlineData("8", 1)]
    [InlineData("many", 1)]
    public void Expand_WhenAScanCannotBeFollowed_ShouldThrow(string parameter, long step)
    {
        // Arrange: no step forwards; nothing that follows the range; a parameter that is no number.
        var set = new SetOptions
        {
            Generator = "lehmer",
            Kind = "uniform",
            Scans = [new SetOptions.ScanOptions { Parameters = [parameter, parameter == "many" ? "n" : "4"], From = 1, To = 4, Step = step }],
        };

        // Act & Assert
        Should.Throw<BenchmarkException>(() => CaseExpander.Expand("ladder", set));
    }
}
