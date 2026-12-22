using DeepEqual.Syntax;
using Shouldly;

namespace Dracocephalum.Benchmarking.Tests;

public class ShimTests
{
    [Fact]
    public void Run_ShouldSayItIsReadyAndAnswerEachCaseUntilToldToQuit()
    {
        // Arrange
        using var input = new StringReader(Lines("case 1 double wide lehmer 7 5000 3 3 4 5", "case 2 single uniform lehmer -8 1 1 9", "quit", "case 3 double wide lehmer 7 5000 0"));
        using var output = new StringWriter();
        var asked = new List<ShimCase>();

        // Act
        var exit = Shim.Run(input, output, ["lehmer", "other"], @case =>
        {
            asked.Add(@case);
            return new ShimResult(200 * asked.Count, 4, "data", "bits");
        });

        // Assert: nothing after the line that ends it is taken.
        exit.ShouldBe(0);
        Split(output).ShouldBe(["ready lehmer other", "result 1 200 4 data bits", "result 2 400 4 data bits"]);
        asked.Count.ShouldBe(2);
        asked[0].ShouldDeepEqual(new ShimCase("double", "wide", "lehmer", 7, 5000, [3, 4, 5]));
        asked[1].ShouldDeepEqual(new ShimCase("single", "uniform", "lehmer", -8, 1, [9]));
    }

    [Fact]
    public void Run_WhenACaseCannotBeTaken_ShouldGiveItsReasonAndGoOn()
    {
        // Arrange
        using var input = new StringReader(Lines("case 1 quad wide lehmer 7 5000 0", "case 2 double wide lehmer 7 5000 0"));
        using var output = new StringWriter();

        // Act
        Shim.Run(input, output, ["lehmer"], @case => @case.Type == "quad" ? throw new ShimException("the type is not one this shim has") : new ShimResult(1, 1, "a", "b"));

        // Assert
        Split(output).ShouldBe(["ready lehmer", "error 1 the type is not one this shim has", "result 2 1 1 a b"]);
    }

    [Theory]
    [InlineData("case 6 double wide splitmix64 7 5000 0", "error 6 the generator is not one this shim has")]
    [InlineData("case 6 double wide lehmer 7 5000 2 3", "error 6 the line is no case")]
    [InlineData("case 6 double wide lehmer seven 5000 0", "error 6 the line is no case")]
    [InlineData("hello", "error 0 the line is no case")]
    public void Run_WhenALineAsksWhatItHasNot_ShouldRefuseItWithoutAskingTheShim(string line, string answer)
    {
        // Arrange
        using var input = new StringReader(Lines(line));
        using var output = new StringWriter();

        // Act
        Shim.Run(input, output, ["lehmer"], _ => throw new InvalidOperationException("The shim was asked."));

        // Assert
        Split(output).ShouldBe(["ready lehmer", answer]);
    }

    [Fact]
    public void Run_WhenAskedForValues_ShouldGiveEachOnALineOfItsOwn()
    {
        // Arrange
        using var input = new StringReader(Lines("values 4 double wide lehmer 7 0 1 9", "case 5 double wide lehmer 7 10 1 9"));
        using var output = new StringWriter();

        // Act
        Shim.Run(input, output, ["lehmer"], _ => new ShimResult(1, 1, "a", "b"), @case => [1.0, -2.5, @case.Parameters[0]]);

        // Assert: the bits of each double, and then the next line is answered as any.
        Split(output).ShouldBe(["ready lehmer", "values 4 3", "3FF0000000000000", "C004000000000000", "4022000000000000", "result 5 1 1 a b"]);
    }

    [Fact]
    public void Run_WhenAskedForValuesItHasNot_ShouldSaySo()
    {
        // Arrange
        using var input = new StringReader(Lines("values 4 double wide lehmer 7 0 1 9"));
        using var output = new StringWriter();

        // Act
        Shim.Run(input, output, ["lehmer"], _ => new ShimResult(1, 1, "a", "b"));

        // Assert
        Split(output).ShouldBe(["ready lehmer", "error 4 this shim gives no values"]);
    }

    [Fact]
    public void TimeFastestBatch_ShouldDoubleTheRepetitionsUntilABatchIsLongEnoughAndThenTakeFourMore()
    {
        // Arrange: nothing takes as long as an hour, so the repetitions
        // double until the test says a batch has been enough.
        var batches = new List<long>();

        // Act
        var (nanoseconds, repetitions) = Shim.TimeFastestBatch(0, turns => batches.Add(turns));

        // Assert: asked for no time at all, the first batch is enough.
        batches.ShouldBe([1, 1, 1, 1, 1]);
        repetitions.ShouldBe(1);
        nanoseconds.ShouldBeGreaterThanOrEqualTo(1);
    }

    [Fact]
    public void TimeFastestBatch_WhenABatchIsTooShort_ShouldTakeTwiceAsMany()
    {
        // Arrange: on a clock the test moves, a repetition takes a
        // millisecond, and the third batch of four takes one more: five
        // batches are to take sixteen together, so a batch of one, of two
        // and then of four are tried.
        var batches = new List<long>();
        long clock = 0;

        // Act
        var (nanoseconds, repetitions) = Shim.TimeFastestBatch(
            16_000_000,
            turns =>
            {
                batches.Add(turns);
                clock += (turns * 1_000_000) + (batches.Count == 5 ? 1_000_000 : 0);
            },
            () => clock);

        // Assert: the fastest batch is given, not the slow one.
        batches.ShouldBe([1, 2, 4, 4, 4, 4, 4]);
        repetitions.ShouldBe(4);
        nanoseconds.ShouldBe(4_000_000);
    }

    private static string Lines(params string[] lines) => string.Join(Environment.NewLine, lines) + Environment.NewLine;

    private static string[] Split(StringWriter output) => output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
}
