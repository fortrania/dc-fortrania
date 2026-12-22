using FakeItEasy;
using Shouldly;

namespace Dracocephalum.Benchmarking.Tests;

public class BenchmarkRunnerTests
{
    private static readonly BenchmarkCase First = new("set/double/1", "set", "double", "uniform", "lehmer", 1, [1]);
    private static readonly BenchmarkCase Second = new("set/double/2", "set", "double", "uniform", "lehmer", 2, [2]);

    [Fact]
    public async Task RunAsync_ShouldHaveEveryContenderTakeEachCaseOnceARound()
    {
        // Arrange
        var sessions = new Dictionary<string, IContenderSession>
        {
            ["reference"] = MakeSession(100),
            ["other"] = MakeSession(150),
        };
        var rounds = new List<(int Round, int Open)>();

        // Act
        var measurements = await BenchmarkRunner.RunAsync(
            [First, Second],
            sessions,
            "reference",
            new RunSettings(3, 3, 1_000, 0, 5),
            (round, open) => rounds.Add((round, open)),
            TestContext.Current.CancellationToken);

        // Assert: two cases by two contenders by three rounds, each once.
        measurements.Count.ShouldBe(12);
        measurements.Select(measurement => (measurement.Case, measurement.Contender, measurement.Round)).Distinct().Count().ShouldBe(12);
        measurements.ShouldAllBe(measurement => measurement.Outcome != null && measurement.Failure == null);
        rounds.ShouldBe([(1, 2), (2, 2), (3, 2)]);
        A.CallTo(() => sessions["other"].RunAsync(First, 1_000, A<CancellationToken>._)).MustHaveHappened(3, Times.Exactly);
    }

    [Fact]
    public async Task RunAsync_WhenAContenderHasNotACasesGenerator_ShouldLeaveItOutOfTheCase()
    {
        // Arrange: a strict fake that is never to be asked.
        var without = A.Fake<IContenderSession>(options => options.Strict());
        A.CallTo(() => without.Generators).Returns(["splitmix64"]);
        var sessions = new Dictionary<string, IContenderSession> { ["reference"] = MakeSession(100), ["without"] = without };

        // Act
        var measurements = await BenchmarkRunner.RunAsync([First], sessions, "reference", new RunSettings(2, 2, 1_000, 0, 5), null, TestContext.Current.CancellationToken);

        // Assert
        measurements.Select(measurement => measurement.Contender).Distinct().ShouldBe(["reference"]);
    }

    [Fact]
    public async Task RunAsync_WhenAContenderFailsACase_ShouldSayItAndGoOn()
    {
        // Arrange
        var failing = A.Fake<IContenderSession>(options => options.Strict());
        A.CallTo(() => failing.Generators).Returns(["lehmer"]);
        A.CallTo(() => failing.RunAsync(A<BenchmarkCase>._, A<long>._, A<CancellationToken>._)).Throws(new BenchmarkException("it fell over"));
        var sessions = new Dictionary<string, IContenderSession> { ["reference"] = MakeSession(100), ["failing"] = failing };

        // Act
        var measurements = await BenchmarkRunner.RunAsync([First, Second], sessions, "reference", new RunSettings(1, 1, 1_000, 0, 5), null, TestContext.Current.CancellationToken);

        // Assert: the reference's times stand, of both cases.
        measurements.Count(measurement => measurement.Contender == "reference" && measurement.Outcome is not null).ShouldBe(2);
        measurements.Where(measurement => measurement.Contender == "failing").ShouldAllBe(measurement => measurement.Outcome == null && measurement.Failure == "it fell over");
    }

    [Fact]
    public async Task RunAsync_WhenACaseHasSettled_ShouldTakeItNoFurther()
    {
        // Arrange: every time the same, so every ratio is one from the first round.
        var sessions = new Dictionary<string, IContenderSession> { ["reference"] = MakeSession(100), ["other"] = MakeSession(100) };
        var rounds = new List<(int Round, int Open)>();

        // Act: nine rounds at the most, two before a case may settle.
        var measurements = await BenchmarkRunner.RunAsync(
            [First],
            sessions,
            "reference",
            new RunSettings(9, 2, 1_000, 0.05, 5),
            (round, open) => rounds.Add((round, open)),
            TestContext.Current.CancellationToken);

        // Assert
        rounds.ShouldBe([(1, 1), (2, 0)]);
        measurements.Count.ShouldBe(4);
    }

    [Fact]
    public async Task RunAsync_WhenStopped_ShouldThrow()
    {
        // Arrange
        var sessions = new Dictionary<string, IContenderSession> { ["reference"] = MakeSession(100) };
        using var stopping = new CancellationTokenSource();
        await stopping.CancelAsync();

        // Act & Assert
        await Should.ThrowAsync<OperationCanceledException>(() => BenchmarkRunner.RunAsync([First], sessions, "reference", new RunSettings(1, 1, 1_000, 0, 5), null, stopping.Token));
    }

    // A contender that takes every case in so many nanoseconds.
    private static IContenderSession MakeSession(long nanoseconds)
    {
        var session = A.Fake<IContenderSession>(options => options.Strict());
        A.CallTo(() => session.Generators).Returns(["lehmer"]);
        A.CallTo(() => session.RunAsync(A<BenchmarkCase>._, A<long>._, A<CancellationToken>._)).Returns(new CaseOutcome(nanoseconds, 1, "data", "bits"));
        return session;
    }
}
