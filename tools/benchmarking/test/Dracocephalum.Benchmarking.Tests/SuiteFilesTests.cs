using Shouldly;

namespace Dracocephalum.Benchmarking.Tests;

/// <summary>
/// The suites kept with the driver can be followed: a file that cannot
/// is otherwise found when somebody next runs it.
/// </summary>
public class SuiteFilesTests
{
    public static TheoryData<string> SuiteFiles
    {
        get
        {
            var data = new TheoryData<string>();
            foreach (var file in Directory.EnumerateFiles(FindSuites(), "suite.json", SearchOption.AllDirectories))
            {
                data.Add(Path.GetRelativePath(FindSuites(), file));
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(SuiteFiles))]
    public async Task ReadSuiteAsync_OfASuiteKeptHere_ShouldGiveCasesForEveryPreset(string file)
    {
        // Arrange
        var path = Path.Combine(FindSuites(), file);

        // Act
        var suite = await SuiteLoader.ReadSuiteAsync(path, TestContext.Current.CancellationToken);

        // Assert
        suite.Presets.ShouldContainKey(suite.Preset);
        foreach (var (name, preset) in suite.Presets)
        {
            var cases = await SuiteLoader.ReadCasesAsync(path, preset.Sets, TestContext.Current.CancellationToken);
            cases.ShouldNotBeEmpty($"the preset {name}");
            cases.Select(@case => @case.Id).ShouldBeUnique();

            // A set that asks how near wants a referee, which is a contender.
            if (cases.Any(@case => @case.Measure == CaseMeasure.Nearness))
            {
                suite.Contenders.ShouldContainKey(suite.Referee.ShouldNotBeNull($"the preset {name}"));
            }

            foreach (var contender in preset.Contenders ?? [])
            {
                suite.Contenders.ShouldContainKey(contender, $"the preset {name}");
            }
        }
    }

    // The folder of suites, from wherever the tests were built to.
    private static string FindSuites()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            var suites = Path.Combine(folder.FullName, "suites");
            if (File.Exists(Path.Combine(folder.FullName, "Dracocephalum.Benchmarking.slnx")) && Directory.Exists(suites))
            {
                return suites;
            }
        }

        throw new DirectoryNotFoundException("The folder of suites is beside the driver's solution, which is not above the tests.");
    }
}
