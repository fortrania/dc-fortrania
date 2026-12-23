using FakeItEasy;
using Microsoft.Extensions.Time.Testing;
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
        var (measurements, hasRunOutOfTime) = await BenchmarkRunner.RunAsync(
            [First, Second],
            sessions,
            "reference",
            new RunSettings(3, 3, 1_000, 0, 5),
            (round, open) => rounds.Add((round, open)),
            TimeProvider.System,
            TestContext.Current.CancellationToken);

        // Assert: two cases by two contenders by three rounds, each once.
        measurements.Count.ShouldBe(12);
        hasRunOutOfTime.ShouldBeFalse();
        measurements.Select(measurement => (measurement.Case, measurement.Contender, measurement.Round)).Distinct().Count().ShouldBe(12);
        measurements.ShouldAllBe(measurement => measurement.Outcome != null && measurement.Failure == null);
        rounds.ShouldBe([(1, 2), (2, 2), (3, 2)]);
        A.CallTo(() => sessions["other"].RunAsync(First, 1_000, A<CancellationToken>._)).MustHaveHappened(3, Times.Exactly);
    }

    [Fact]
    public async Task RunAsync_WhenTheSuiteLeavesAContenderOutOfACase_ShouldGiveItTheOthersAlone()
    {
        // Arrange: a contender that is left out of the first case and takes the second.
        var partial = A.Fake<IContenderSession>(options => options.Strict());
        A.CallTo(() => partial.Generators).Returns(["lehmer"]);
        A.CallTo(() => partial.LeavesOut(A<BenchmarkCase>._)).ReturnsLazily((BenchmarkCase @case) => @case.Id == First.Id);
        A.CallTo(() => partial.RunAsync(A<BenchmarkCase>.That.Matches(@case => @case.Id == Second.Id), A<long>._, A<CancellationToken>._)).Returns(new CaseOutcome(50, 1, "data", "bits"));
        var sessions = new Dictionary<string, IContenderSession> { ["reference"] = MakeSession(100), ["partial"] = partial };

        // Act
        var (measurements, _) = await BenchmarkRunner.RunAsync([First, Second], sessions, "reference", new RunSettings(2, 2, 1_000, 0, 5), null, TimeProvider.System, TestContext.Current.CancellationToken);

        // Assert: no time of the case and no failure of it, and the reference's of both.
        measurements.Where(measurement => measurement.Contender == "partial").Select(measurement => (measurement.Case, measurement.Round, measurement.Failure))
            .ShouldBe([(Second.Id, 1, null), (Second.Id, 2, null)]);
        measurements.Count(measurement => measurement.Contender == "reference").ShouldBe(4);
    }

    [Fact]
    public async Task RunAsync_WhenAContenderHasNotACasesGenerator_ShouldLeaveItOutOfTheCase()
    {
        // Arrange: a strict fake that is never to be asked.
        var without = A.Fake<IContenderSession>(options => options.Strict());
        A.CallTo(() => without.Generators).Returns(["splitmix64"]);
        var sessions = new Dictionary<string, IContenderSession> { ["reference"] = MakeSession(100), ["without"] = without };

        // Act
        var (measurements, hasRunOutOfTime) = await BenchmarkRunner.RunAsync([First], sessions, "reference", new RunSettings(2, 2, 1_000, 0, 5), null, TimeProvider.System, TestContext.Current.CancellationToken);

        // Assert
        measurements.Select(measurement => measurement.Contender).Distinct().ShouldBe(["reference"]);
        hasRunOutOfTime.ShouldBeFalse();
    }

    [Fact]
    public async Task RunAsync_WhenAContenderFailsACase_ShouldSayItAndGoOn()
    {
        // Arrange
        var failing = A.Fake<IContenderSession>(options => options.Strict());
        A.CallTo(() => failing.Generators).Returns(["lehmer"]);
        A.CallTo(() => failing.LeavesOut(A<BenchmarkCase>._)).Returns(false);
        A.CallTo(() => failing.RunAsync(A<BenchmarkCase>._, A<long>._, A<CancellationToken>._)).Throws(new BenchmarkException("it fell over"));
        var sessions = new Dictionary<string, IContenderSession> { ["reference"] = MakeSession(100), ["failing"] = failing };

        // Act
        var (measurements, hasRunOutOfTime) = await BenchmarkRunner.RunAsync([First, Second], sessions, "reference", new RunSettings(1, 1, 1_000, 0, 5), null, TimeProvider.System, TestContext.Current.CancellationToken);

        // Assert: the reference's times stand, of both cases.
        measurements.Count(measurement => measurement.Contender == "reference" && measurement.Outcome is not null).ShouldBe(2);
        measurements.Where(measurement => measurement.Contender == "failing").ShouldAllBe(measurement => measurement.Outcome == null && measurement.Failure == "it fell over");
        hasRunOutOfTime.ShouldBeFalse();
    }

    [Fact]
    public async Task RunAsync_WhenACaseHasSettled_ShouldTakeItNoFurther()
    {
        // Arrange: every time the same, so every ratio is one from the first round.
        var sessions = new Dictionary<string, IContenderSession> { ["reference"] = MakeSession(100), ["other"] = MakeSession(100) };
        var rounds = new List<(int Round, int Open)>();

        // Act: nine rounds at the most, two before a case may settle.
        var (measurements, hasRunOutOfTime) = await BenchmarkRunner.RunAsync(
            [First],
            sessions,
            "reference",
            new RunSettings(9, 2, 1_000, 0.05, 5),
            (round, open) => rounds.Add((round, open)),
            TimeProvider.System,
            TestContext.Current.CancellationToken);

        // Assert
        rounds.ShouldBe([(1, 1), (2, 0)]);
        measurements.Count.ShouldBe(4);
        hasRunOutOfTime.ShouldBeFalse();
    }

    [Fact]
    public async Task RunAsync_WhenItsTimeRunsOut_ShouldStartNoFurtherCaseAndKeepWhatItHas()
    {
        // Arrange: each contender takes a second of a clock the test
        // moves, and the run may take three: the first case's two
        // contenders, and the second's, since the limit is asked before
        // a case and never within one.
        var clock = new FakeTimeProvider();
        var sessions = new Dictionary<string, IContenderSession> { ["reference"] = MakeSession(100, clock), ["other"] = MakeSession(100, clock) };

        // Act
        var (measurements, hasRunOutOfTime) = await BenchmarkRunner.RunAsync(
            [First, Second],
            sessions,
            "reference",
            new RunSettings(5, 5, 1_000, 0, 5, TimeSpan.FromSeconds(3)),
            null,
            clock,
            TestContext.Current.CancellationToken);

        // Assert: both cases whole in the first round, and nothing of a second.
        hasRunOutOfTime.ShouldBeTrue();
        measurements.Select(measurement => (measurement.Case, measurement.Contender, measurement.Round)).ShouldBe(
            [(First.Id, "other", 1), (First.Id, "reference", 1), (Second.Id, "other", 1), (Second.Id, "reference", 1)],
            ignoreOrder: true);
    }

    [Fact]
    public async Task RunAsync_WhenStopped_ShouldThrow()
    {
        // Arrange
        var sessions = new Dictionary<string, IContenderSession> { ["reference"] = MakeSession(100) };
        using var stopping = new CancellationTokenSource();
        await stopping.CancelAsync();

        // Act & Assert
        await Should.ThrowAsync<OperationCanceledException>(() => BenchmarkRunner.RunAsync([First], sessions, "reference", new RunSettings(1, 1, 1_000, 0, 5), null, TimeProvider.System, stopping.Token));
    }

    // A contender that takes every case in so many nanoseconds, and a
    // second of the clock it is given.
    private static IContenderSession MakeSession(long nanoseconds, FakeTimeProvider? clock = null)
    {
        var session = A.Fake<IContenderSession>(options => options.Strict());
        A.CallTo(() => session.Generators).Returns(["lehmer"]);
        A.CallTo(() => session.LeavesOut(A<BenchmarkCase>._)).Returns(false);
        A.CallTo(() => session.RunAsync(A<BenchmarkCase>._, A<long>._, A<CancellationToken>._))
            .Invokes(() => clock?.Advance(TimeSpan.FromSeconds(1)))
            .Returns(new CaseOutcome(nanoseconds, 1, "data", "bits"));
        return session;
    }
}
