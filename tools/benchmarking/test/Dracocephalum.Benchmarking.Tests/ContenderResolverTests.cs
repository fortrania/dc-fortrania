using Shouldly;

namespace Dracocephalum.Benchmarking.Tests;

public class ContenderResolverTests
{
    [Fact]
    public void Resolve_ShouldPutTheMachinesValuesWhereverAContenderNamesThem()
    {
        // Arrange: a name in the command of the build, in an argument and in the environment.
        var suite = MakeSuite(new SuiteOptions.ContenderOptions
        {
            Command = "shims/{flavour}/shim",
            Arguments = ["--with", "{library}"],
            Environment = new Dictionary<string, string> { ["THREADS"] = "{threads}" },
            Build = new SuiteOptions.ContenderOptions.BuildOptions { Command = "{compiler}", Arguments = ["-o", "shim", "{library}"] },
            League = "fastest",
            LeavesOut = ["/single/"],
        });
        var variables = new Dictionary<string, string> { ["flavour"] = "fortran", ["library"] = "lib/it.a", ["compiler"] = "cc" };

        // Act: what the local file has not, the environment has.
        var (resolved, missing) = ContenderResolver.Resolve(suite, variables, name => name == "threads" ? "1" : null);

        // Assert
        missing.ShouldBeEmpty();
        var contender = resolved.Contenders["other"];
        contender.Command.ShouldBe("shims/fortran/shim");
        contender.Arguments.ShouldBe(["--with", "lib/it.a"]);
        contender.Environment["THREADS"].ShouldBe("1");
        contender.Build.ShouldNotBeNull().Command.ShouldBe("cc");
        contender.Build.Arguments.ShouldBe(["-o", "shim", "lib/it.a"]);
        contender.League.ShouldBe("fastest");
        contender.LeavesOut.ShouldBe(["/single/"]);
        resolved.Reference.ShouldBe("reference");
        resolved.Presets.ShouldBeSameAs(suite.Presets);
    }

    [Fact]
    public void Resolve_WhenTheLocalFileAndTheEnvironmentBothHaveAName_ShouldTakeTheLocalFiles()
    {
        // Arrange
        var suite = MakeSuite(new SuiteOptions.ContenderOptions { Command = "{where}" });

        // Act
        var (resolved, _) = ContenderResolver.Resolve(suite, new Dictionary<string, string> { ["where"] = "here" }, _ => "there");

        // Assert
        resolved.Contenders["other"].Command.ShouldBe("here");
    }

    [Fact]
    public void Resolve_WhenAContenderNamesWhatTheMachineHasNot_ShouldLeaveItOutAndSayWhat()
    {
        // Arrange
        var suite = MakeSuite(new SuiteOptions.ContenderOptions { Command = "shim", Arguments = ["{blis}", "{also}", "{blis}"] });

        // Act
        var (resolved, missing) = ContenderResolver.Resolve(suite, new Dictionary<string, string>(), _ => null);

        // Assert: the rest of the suite stands.
        resolved.Contenders.Keys.ShouldBe(["reference"]);
        missing.ShouldContainKeyAndValue("other", "also, blis");
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{ blis }")]
    [InlineData("{1st}")]
    [InlineData("a { b")]
    public void Resolve_WhenBracesHoldNoName_ShouldLeaveThemAsTheyAre(string text)
    {
        // Arrange: braces of a command line of the system's, say.
        var suite = MakeSuite(new SuiteOptions.ContenderOptions { Command = text });

        // Act
        var (resolved, missing) = ContenderResolver.Resolve(suite, new Dictionary<string, string>(), _ => null);

        // Assert
        missing.ShouldBeEmpty();
        resolved.Contenders["other"].Command.ShouldBe(text);
    }

    private static SuiteOptions MakeSuite(SuiteOptions.ContenderOptions other) => new()
    {
        Suite = "suite",
        Reference = "reference",
        Contenders = new Dictionary<string, SuiteOptions.ContenderOptions>
        {
            ["reference"] = new() { Command = "reference" },
            ["other"] = other,
        },
        Presets = new Dictionary<string, SuiteOptions.PresetOptions> { ["quick"] = new() { Sets = ["quick"] } },
    };
}
