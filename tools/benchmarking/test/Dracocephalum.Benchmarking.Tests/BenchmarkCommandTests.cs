using System.Text.Json;
using Shouldly;

namespace Dracocephalum.Benchmarking.Tests;

public class BenchmarkCommandTests
{
    [Fact]
    public void TryReadRunOptions_WhenOnlyTheSuiteIsGiven_ShouldLeaveTheRestToTheSuite()
    {
        // Arrange
        var root = Path.Combine(Path.GetTempPath(), "benchmarking");

        // Act
        var options = BenchmarkCommand.TryReadRunOptions(["run", "suite.json"], root, out var mistake);

        // Assert
        mistake.ShouldBeEmpty();
        options.ShouldNotBeNull();
        options.SuiteFile.ShouldBe(Path.Combine(root, "suite.json"));
        options.Preset.ShouldBeNull();
        options.Sets.ShouldBeNull();
        options.Reference.ShouldBeNull();
        options.Contenders.ShouldBeNull();
        options.CaseFilter.ShouldBeNull();
        options.Rounds.ShouldBeNull();
        options.MinimumMilliseconds.ShouldBeNull();
        options.SettleWithin.ShouldBeNull();
        options.Results.ShouldBeNull();
        options.OrderSeed.ShouldBeNull();
        options.Core.ShouldBeNull();
        options.TimeLimitSeconds.ShouldBeNull();
        options.CaseTimeoutSeconds.ShouldBeNull();
        options.ShouldBuild.ShouldBeTrue();
    }

    [Fact]
    public void TryReadRunOptions_WhenEverythingIsGiven_ShouldTakeEach()
    {
        // Arrange
        var root = Path.Combine(Path.GetTempPath(), "benchmarking");

        // Act
        var options = BenchmarkCommand.TryReadRunOptions(
            [
                "run", "suite.json", "--preset", "full", "--sets", "quick, ladder", "--reference", "other", "--contenders", "one,two", "--cases", "double/8x",
                "--rounds", "4", "--minimum-milliseconds", "30", "--settle-within", "0.02", "--results", "kept", "--order-seed", "9",
                "--build", "never", "--core", "5", "--time-limit", "90", "--case-timeout", "20",
            ],
            root,
            out var mistake);

        // Assert
        mistake.ShouldBeEmpty();
        options.ShouldNotBeNull();
        options.Preset.ShouldBe("full");
        options.Sets.ShouldBe(["quick", "ladder"]);
        options.Reference.ShouldBe("other");
        options.Contenders.ShouldBe(["one", "two"]);
        options.CaseFilter.ShouldBe("double/8x");
        options.Rounds.ShouldBe(4);
        options.MinimumMilliseconds.ShouldBe(30);
        options.SettleWithin.ShouldBe(0.02);
        options.Results.ShouldBe(Path.Combine(root, "kept"));
        options.OrderSeed.ShouldBe(9);
        options.Core.ShouldBe(5);
        options.TimeLimitSeconds.ShouldBe(90);
        options.CaseTimeoutSeconds.ShouldBe(20);
        options.ShouldBuild.ShouldBeFalse();
    }

    [Fact]
    public void TryReadRunOptions_WhenAnyCore_ShouldAskForNone()
    {
        // Act
        var options = BenchmarkCommand.TryReadRunOptions(["run", "suite.json", "--core", "any"], Path.GetTempPath(), out _);

        // Assert
        options.ShouldNotBeNull().Core.ShouldBe(-1);
    }

    [Theory]
    [InlineData("run")]
    [InlineData("run", "--preset", "quick")]
    [InlineData("run", "suite.json", "--unknown", "1")]
    [InlineData("run", "suite.json", "--rounds")]
    [InlineData("run", "suite.json", "--rounds", "0")]
    [InlineData("run", "suite.json", "--rounds", "many")]
    [InlineData("run", "suite.json", "--minimum-milliseconds", "0")]
    [InlineData("run", "suite.json", "--settle-within", "1")]
    [InlineData("run", "suite.json", "--settle-within", "-0.1")]
    [InlineData("run", "suite.json", "--build", "sometimes")]
    [InlineData("run", "suite.json", "--core", "-2")]
    [InlineData("run", "suite.json", "--time-limit", "0")]
    [InlineData("run", "suite.json", "--case-timeout", "soon")]
    public void TryReadRunOptions_WhenTheLineCannotBeFollowed_ShouldSayWhy(params string[] arguments)
    {
        // Act
        var options = BenchmarkCommand.TryReadRunOptions(arguments, Path.GetTempPath(), out var mistake);

        // Assert
        options.ShouldBeNull();
        mistake.ShouldNotBeEmpty();
    }

    [Fact]
    public async Task RunAsync_WhenTheCommandIsNone_ShouldSayItIsMisused()
    {
        // Arrange
        using var output = new StringWriter();
        using var error = new StringWriter();

        // Act
        var exit = await BenchmarkCommand.RunAsync(["measure"], output, error, Path.GetTempPath(), TimeProvider.System, TestContext.Current.CancellationToken);

        // Assert
        exit.ShouldBe(BenchmarkCommand.Misused);
        error.ToString().ShouldContain("'measure' is not a command");
    }

    [Fact]
    public void TryReadCompareOptions_ShouldTakeTheTwoRunsAndWhatIsSaidOfThem()
    {
        // Arrange
        var root = Path.Combine(Path.GetTempPath(), "benchmarking");

        // Act
        var plain = BenchmarkCommand.TryReadCompareOptions(["compare", "kept.json", "now.json"], root, out _);
        var full = BenchmarkCommand.TryReadCompareOptions(["compare", "kept.json", "now.json", "--contenders", "one, two", "--cases", "double/", "--beyond", "0.25"], root, out var mistake);

        // Assert
        plain.ShouldNotBeNull();
        plain.EarlierFile.ShouldBe(Path.Combine(root, "kept.json"));
        plain.LaterFile.ShouldBe(Path.Combine(root, "now.json"));
        plain.Contenders.ShouldBeNull();
        plain.CaseFilter.ShouldBeNull();
        plain.Beyond.ShouldBe(0.1);
        mistake.ShouldBeEmpty();
        full.ShouldNotBeNull();
        full.Contenders.ShouldBe(["one", "two"]);
        full.CaseFilter.ShouldBe("double/");
        full.Beyond.ShouldBe(0.25);
    }

    [Theory]
    [InlineData("compare")]
    [InlineData("compare", "kept.json")]
    [InlineData("compare", "kept.json", "--beyond")]
    [InlineData("compare", "kept.json", "now.json", "--rounds", "3")]
    [InlineData("compare", "kept.json", "now.json", "--beyond")]
    [InlineData("compare", "kept.json", "now.json", "--beyond", "a tenth")]
    [InlineData("compare", "kept.json", "now.json", "--beyond", "-0.1")]
    public void TryReadCompareOptions_WhenTheLineCannotBeFollowed_ShouldSayWhy(params string[] arguments)
    {
        // Act
        var options = BenchmarkCommand.TryReadCompareOptions(arguments, Path.GetTempPath(), out var mistake);

        // Assert
        options.ShouldBeNull();
        mistake.ShouldNotBeEmpty();
    }

    [Fact]
    public async Task RunAsync_WhenTwoRunsAreCompared_ShouldReadThemAsARunWritesThemAndSayWhatChanged()
    {
        // Arrange: two runs written as a run writes its own, in a folder of the test's.
        var folder = Directory.CreateTempSubdirectory("benchmarking-compare");
        try
        {
            var earlier = RunComparerTests.MakeRun(RunComparerTests.Rounds("a", "reference", 100, 100, 100), RunComparerTests.Rounds("a", "mended", 80, 82, 81));
            var later = RunComparerTests.MakeRun(RunComparerTests.Rounds("a", "reference", 100, 100, 100), RunComparerTests.Rounds("a", "mended", 40, 41, 42));
            await File.WriteAllTextAsync(Path.Combine(folder.FullName, "kept.json"), JsonSerializer.Serialize(earlier, BenchmarkJson.Indented), TestContext.Current.CancellationToken);
            await File.WriteAllTextAsync(Path.Combine(folder.FullName, "now.json"), JsonSerializer.Serialize(later, BenchmarkJson.Indented), TestContext.Current.CancellationToken);
            await File.WriteAllTextAsync(Path.Combine(folder.FullName, "other.json"), "{ \"suite\": \"x\" }", TestContext.Current.CancellationToken);
            await File.WriteAllTextAsync(Path.Combine(folder.FullName, "broken.json"), "{ not json", TestContext.Current.CancellationToken);
            using var output = new StringWriter();
            using var error = new StringWriter();

            // Act
            var exit = await BenchmarkCommand.RunAsync(["compare", "kept.json", "now.json"], output, error, folder.FullName, TimeProvider.System, TestContext.Current.CancellationToken);
            var ofNone = await BenchmarkCommand.RunAsync(["compare", "kept.json", "missing.json"], output, error, folder.FullName, TimeProvider.System, TestContext.Current.CancellationToken);
            var ofOther = await BenchmarkCommand.RunAsync(["compare", "kept.json", "other.json"], output, error, folder.FullName, TimeProvider.System, TestContext.Current.CancellationToken);
            var ofBroken = await BenchmarkCommand.RunAsync(["compare", "broken.json", "now.json"], output, error, folder.FullName, TimeProvider.System, TestContext.Current.CancellationToken);

            // Assert
            exit.ShouldBe(BenchmarkCommand.Completed);
            output.ToString().ShouldContain("0.81 to   0.41    0.51");
            ofNone.ShouldBe(BenchmarkCommand.Failed);
            ofOther.ShouldBe(BenchmarkCommand.Failed);
            ofBroken.ShouldBe(BenchmarkCommand.Failed);
            error.ToString().ShouldContain("There is no run at");
            error.ToString().ShouldContain("other.json is not a run");
            error.ToString().ShouldContain("broken.json is not a run");
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}
