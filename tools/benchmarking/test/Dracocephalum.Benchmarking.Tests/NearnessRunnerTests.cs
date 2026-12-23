using FakeItEasy;
using Shouldly;

namespace Dracocephalum.Benchmarking.Tests;

public class NearnessRunnerTests
{
    private static readonly BenchmarkCase OfDoubles = new("set/double/1", "set", "double", "wide", "lehmer", 1, [1], CaseMeasure.Nearness);
    private static readonly BenchmarkCase OfSingles = new("set/single/1", "set", "single", "wide", "lehmer", 1, [1], CaseMeasure.Nearness);

    [Fact]
    public void Measure_OfDoubles_ShouldCountStepsOfDoubles()
    {
        // Arrange: the very value, one a step off, one three steps off.
        double[] exact = [1.0, 2.0, -4.0];
        double[] values = [1.0, Step(2.0, 1), Step(-4.0, 3)];

        // Act
        var measurement = NearnessRunner.Measure(OfDoubles, "one", values, exact);

        // Assert
        measurement.ShouldBe(new NearnessMeasurement("set/double/1", "one", 3, 1, 0, 3, 4.0 / 3, null));
    }

    [Fact]
    public void Measure_OfSingles_ShouldCountStepsOfSingles()
    {
        // Arrange: a step of a single is 536,870,912 of a double's.
        double[] exact = [1.0];
        double[] values = [BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits(1.0f) + 2)];

        // Act
        var measurement = NearnessRunner.Measure(OfSingles, "one", values, exact);

        // Assert
        measurement.MostSteps.ShouldBe(2);
        measurement.Exact.ShouldBe(0);
    }

    [Fact]
    public void Measure_WhenAValueIsNoNumber_ShouldCountItWrongAndLeaveItOutOfTheDistances()
    {
        // Arrange
        double[] exact = [1.0, 2.0, double.PositiveInfinity];
        double[] values = [double.NaN, Step(2.0, 2), double.PositiveInfinity];

        // Act
        var measurement = NearnessRunner.Measure(OfDoubles, "one", values, exact);

        // Assert: the infinity that is the referee's is the very value.
        measurement.Wrong.ShouldBe(1);
        measurement.Exact.ShouldBe(1);
        measurement.MostSteps.ShouldBe(2);
        measurement.MeanSteps.ShouldBe(1);
    }

    [Fact]
    public void Measure_WhenTheResultIsOfAnotherLength_ShouldSayItIsOfSomethingElse()
    {
        // Act
        var measurement = NearnessRunner.Measure(OfDoubles, "one", [1.0], [1.0, 2.0]);

        // Assert
        measurement.Failure.ShouldNotBeNull().ShouldContain("1 values where the referee gave 2");
    }

    [Fact]
    public async Task RunAsync_ShouldSetEachContenderThatHasTheGeneratorAgainstTheReferee()
    {
        // Arrange
        var sessions = new Dictionary<string, IContenderSession>
        {
            ["near"] = MakeSession("lehmer", [Step(1.0, 1)]),
            ["exact-too"] = MakeSession("lehmer", [1.0]),
            ["without"] = MakeSession("splitmix64", null),
        };

        // Act
        var measurements = await NearnessRunner.RunAsync([OfDoubles], sessions, MakeSession("lehmer", [1.0]), TestContext.Current.CancellationToken);

        // Assert
        measurements.Select(measurement => (measurement.Contender, measurement.MostSteps)).ShouldBe([("exact-too", 0), ("near", 1)]);
    }

    [Fact]
    public async Task RunAsync_WhenAContenderGivesNoValues_ShouldSayItAndGoOn()
    {
        // Arrange
        var failing = A.Fake<IContenderSession>(options => options.Strict());
        A.CallTo(() => failing.Generators).Returns(["lehmer"]);
        A.CallTo(() => failing.LeavesOut(A<BenchmarkCase>._)).Returns(false);
        A.CallTo(() => failing.GetValuesAsync(A<BenchmarkCase>._, A<CancellationToken>._)).Throws(new BenchmarkException("this shim gives no values"));
        var sessions = new Dictionary<string, IContenderSession> { ["failing"] = failing, ["near"] = MakeSession("lehmer", [1.0]) };

        // Act
        var measurements = await NearnessRunner.RunAsync([OfDoubles], sessions, MakeSession("lehmer", [1.0]), TestContext.Current.CancellationToken);

        // Assert
        measurements.Single(measurement => measurement.Contender == "failing").Failure.ShouldBe("this shim gives no values");
        measurements.Single(measurement => measurement.Contender == "near").Exact.ShouldBe(1);
    }

    [Fact]
    public async Task RunAsync_WhenTheRefereeGivesNothing_ShouldSayNothingSaysHowNearAnyIs()
    {
        // Arrange: contenders that are never to be asked.
        var referee = A.Fake<IContenderSession>(options => options.Strict());
        A.CallTo(() => referee.GetValuesAsync(A<BenchmarkCase>._, A<CancellationToken>._)).Throws(new BenchmarkException("it fell over"));
        var sessions = new Dictionary<string, IContenderSession> { ["one"] = A.Fake<IContenderSession>(options => options.Strict()) };

        // Act
        var measurements = await NearnessRunner.RunAsync([OfDoubles], sessions, referee, TestContext.Current.CancellationToken);

        // Assert
        measurements.ShouldHaveSingleItem().Failure.ShouldNotBeNull().ShouldContain("The referee gave nothing: it fell over");
    }

    private static double Step(double value, int steps) => BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(value) + steps);

    [Fact]
    public async Task RunAsync_WhenTheSuiteLeavesAContenderOutOfACase_ShouldNotAskItForItsValues()
    {
        // Arrange: a strict fake with the generator, left out, and never to be asked for values.
        var leftOut = A.Fake<IContenderSession>(options => options.Strict());
        A.CallTo(() => leftOut.Generators).Returns(["lehmer"]);
        A.CallTo(() => leftOut.LeavesOut(A<BenchmarkCase>._)).Returns(true);
        var sessions = new Dictionary<string, IContenderSession> { ["near"] = MakeSession("lehmer", [Step(1.0, 1)]), ["left-out"] = leftOut };

        // Act
        var measurements = await NearnessRunner.RunAsync([OfDoubles], sessions, MakeSession("lehmer", [1.0]), TestContext.Current.CancellationToken);

        // Assert: nothing of it, and no failure.
        measurements.Select(measurement => measurement.Contender).ShouldBe(["near"]);
    }

    // A contender with one generator that gives the same values of every case, or is never to be asked for any.
    private static IContenderSession MakeSession(string generator, double[]? values)
    {
        var session = A.Fake<IContenderSession>(options => options.Strict());
        A.CallTo(() => session.Generators).Returns([generator]);
        A.CallTo(() => session.LeavesOut(A<BenchmarkCase>._)).Returns(false);
        if (values is not null)
        {
            A.CallTo(() => session.GetValuesAsync(A<BenchmarkCase>._, A<CancellationToken>._)).Returns(values);
        }

        return session;
    }
}
