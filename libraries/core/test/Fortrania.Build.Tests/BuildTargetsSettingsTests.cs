using Shouldly;

namespace Fortrania.Build.Tests;

/// <summary>
/// The package's targets by the settings files a project has: one taken
/// out of the items is translated without, and a project with none says
/// so and fails.
/// </summary>
public sealed class BuildTargetsSettingsTests : BuildTargetsTestBase
{
    [Fact]
    public async Task Build_WhenASettingsFileIsRemovedFromTheItems_ShouldTranslateWithoutIt()
    {
        // Arrange: the library's second settings file taken out, and the
        // program no longer calling what it brought.
        Put("Lib/Example.Lib.csproj", ProjectFile("""<ItemGroup><Fortrania Remove="more.fortrania.json" /></ItemGroup>"""));
        Put("App/fortran/main.f", Program.Replace(" + HALF ( 4.0D0 )", string.Empty, StringComparison.Ordinal));

        // Act
        var (code, output) = await BuildAsync();

        // Assert
        code.ShouldBe(0, output);
        Directory.Exists(Path.Combine(Root, "Lib/more/Generated")).ShouldBeFalse();
        (await RunAsync("dotnet", Path.Combine(Root, "App/bin/Debug/net10.0/Example.App.dll"))).Code.ShouldBe(9 + 2);
    }

    [Fact]
    public async Task Build_WhenTheProjectsFolderHasNoSettings_ShouldSaySoAndFail()
    {
        // Arrange
        File.Delete(Path.Combine(Root, "Lib/lib.fortrania.json"));
        File.Delete(Path.Combine(Root, "Lib/more.fortrania.json"));

        // Act
        var (code, output) = await BuildAsync();

        // Assert
        code.ShouldNotBe(0);
        output.ShouldContain("The project has no settings to translate");
    }
}
