using Shouldly;

namespace Fortrania.Build.Tests;

/// <summary>
/// The package's targets from a first build on: what is translated,
/// compiled and run, and that nothing is translated or compiled again
/// until a source changes.
/// </summary>
/// <remarks>
/// One test, of builds one after another in one folder: each build takes
/// ten seconds and more, and every step here would begin from the same
/// first build were it a test of its own. Each step says which it is
/// where it fails.
/// </remarks>
public sealed class BuildTargetsTests : BuildTargetsTestBase
{
    [Fact]
    public async Task Build_OfALibraryOfTwoSettingsFilesAndAProgramWithSettingsOfTheirOwn_ShouldTranslateCompileAndRunThemAndNotAgainUntilASourceChanges()
    {
        // Act: the first build, one of nothing changed, one after a
        // source of the library was touched, one after a source was
        // added to the program, and one more of nothing changed.
        var first = await BuildAsync();
        var ran = await RunAsync("dotnet", Path.Combine(Root, "App/bin/Debug/net10.0/Example.App.dll"));
        var hasLibrarysFirst = File.Exists(Path.Combine(Root, "Lib/Generated/Core/TWICE.g.cs"));
        var hasLibrarysSecond = File.Exists(Path.Combine(Root, "Lib/more/Generated/Halves/HALF.g.cs"));
        var librarysSummary = File.ReadAllText(Path.Combine(Root, "Lib/Example.Lib.fortrania-summary.json"));
        var hasProgramsSummary = File.Exists(Path.Combine(Root, "App/Example.App.fortrania-summary.json"));
        var programsTranslation = Directory.GetFiles(Path.Combine(Root, "App/obj"), "TOOL.g.cs", SearchOption.AllDirectories);

        var unchanged = await BuildAsync();
        File.SetLastWriteTimeUtc(Path.Combine(Root, "Lib/fortran/lib.f"), DateTime.UtcNow);
        var touched = await BuildAsync();
        Put("App/fortran/extra.f", "      SUBROUTINE EXTRA\n      END\n");
        var added = await BuildAsync();
        var afterAdded = await BuildAsync();

        // Assert, the first build: the library's two settings files one
        // translation, kept in its folder with its summary beside its
        // project file; the program's in its intermediate folder, reaching
        // the library through the summary in its assembly.
        first.Code.ShouldBe(0, first.Output);
        hasLibrarysFirst.ShouldBeTrue("the first build");
        hasLibrarysSecond.ShouldBeTrue("the first build");
        librarysSummary.ShouldContain("\"project\": \"Example.Lib\"");
        hasProgramsSummary.ShouldBeTrue("the first build");
        programsTranslation.ShouldHaveSingleItem();
        first.Output.ShouldNotContain(": warning", Case.Sensitive);
        ran.Code.ShouldBe(9 + 2 + 2, "the program of the first build");

        // Nothing changed: neither translated nor compiled again, the
        // sources being compiled in the same order as by the build that
        // translated them, which wrote some for the first time.
        unchanged.Code.ShouldBe(0, unchanged.Output);
        unchanged.Output.ShouldNotContain("Translated:", customMessage: "the build of nothing changed");
        unchanged.Output.ShouldNotContain(CompilerRuns, customMessage: "the build of nothing changed");
        afterAdded.Output.ShouldNotContain(CompilerRuns, customMessage: "the build after the one that added a source");

        // A source of the library touched: the library only, both of its
        // settings files in one run: its summary is the same, so the
        // program that calls into it is not translated again.
        touched.Output.Split("Translated:").Length.ShouldBe(2, touched.Output);
        touched.Output.ShouldContain("Translated: 3 program units, 0 files written");
        added.Code.ShouldBe(0, added.Output);
        added.Output.ShouldContain("Translated: 3 program units, 2 files written");
    }
}
