using Shouldly;

namespace Fortrania.Build.Tests;

/// <summary>
/// The package's targets where what a build left is taken away: a clean
/// leaves nothing of a translation in the intermediate folder and the
/// next build translates again; and a build told never to translate
/// compiles what is committed.
/// </summary>
/// <remarks>
/// One test, of builds one after another in one folder, as
/// <see cref="BuildTargetsTests"/> is and for the same reason.
/// </remarks>
public sealed class BuildTargetsCleanTests : BuildTargetsTestBase
{
    // What a translation and its build leave in the intermediate folder.
    private static readonly string[] OursInObj = ["*.g.cs", "fortrania.inventory", "fortrania.command", ".fortrania-manifest.json", "*.fortrania-diagnostics.sarif"];

    [Fact]
    public async Task CleanThenBuild_WhenATranslationLiesInTheIntermediateFolder_ShouldLeaveNothingOfItAndTranslateAgainAndToldNeverCompileWhatIsCommitted()
    {
        // Arrange: the program's translation is in its intermediate folder.
        (await BuildAsync()).Code.ShouldBe(0);

        // Act: a clean, and the build after it.
        var cleaned = await RunAsync("dotnet", "clean", Path.Combine(Root, "App/Example.App.csproj"), "-nodeReuse:false");
        var left = OursInObj.SelectMany(pattern => Directory.GetFiles(Path.Combine(Root, "App/obj"), pattern, SearchOption.AllDirectories)).ToList();
        var (code, output) = await BuildAsync();
        var ran = await RunAsync("dotnet", Path.Combine(Root, "App/bin/Debug/net10.0/Example.App.dll"));

        // Then the library's build and its sources gone, as a checkout
        // with its translation committed has it, and a build told never
        // to translate.
        foreach (var folder in new[] { "Lib/obj", "Lib/bin", "Lib/fortran", "Lib/more/half.f" })
        {
            var path = Path.Combine(Root, folder);
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
            else
            {
                File.Delete(path);
            }
        }

        var never = await BuildAsync("-p:FortraniaTranslate=never");
        var ranCommitted = await RunAsync("dotnet", Path.Combine(Root, "App/bin/Debug/net10.0/Example.App.dll"));

        // Assert, the clean and the build after it.
        cleaned.Code.ShouldBe(0, cleaned.Output);
        left.ShouldBeEmpty();
        code.ShouldBe(0, output);
        output.ShouldContain("Translated: 2 program units, 3 files written");
        ran.Code.ShouldBe(9 + 2 + 2, "the program of the build after the clean");

        // Told never to translate.
        never.Code.ShouldBe(0, never.Output);
        never.Output.ShouldNotContain("Translated:", customMessage: "the build told never to translate");
        ranCommitted.Code.ShouldBe(9 + 2 + 2, "the program of the build told never to translate");
    }
}
