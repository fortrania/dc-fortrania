using Shouldly;

namespace Fortrania.Build.Tests;

/// <summary>
/// The package's targets in a build after one that changed nothing: a
/// warning is said again without translating, and a file the settings
/// ignore is listed as ignored and starts no translation.
/// </summary>
public sealed class BuildTargetsUnchangedTests : BuildTargetsTestBase
{
    [Fact]
    public async Task Build_WhenTheTranslationWarnedAndNothingChanged_ShouldSayTheWarningAgainWithoutTranslating()
    {
        // Arrange: the program passes one variable as two arguments of a
        // procedure of the library's that gives one a value, which is
        // warned of and compiles.
        Put("Lib/fortran/addto.f", "      SUBROUTINE ADDTO ( A, B )\n      DOUBLE PRECISION A, B\n      A = A + B\n      END\n");
        Put("App/fortran/both.f", "      SUBROUTINE BOTH ( V )\n      DOUBLE PRECISION V\n      CALL ADDTO ( V, V )\n      END\n");
        const string Warning = "warning : BOTH passes V as arguments 1 and 2 of ADDTO";
        var translated = await BuildAsync();

        // Act
        var unchanged = await BuildAsync();

        // Assert
        translated.Code.ShouldBe(0, translated.Output);
        translated.Output.ShouldContain(Warning);
        unchanged.Code.ShouldBe(0, unchanged.Output);
        unchanged.Output.ShouldNotContain("Translated:");
        unchanged.Output.ShouldContain(Warning);
        Directory.GetFiles(Path.Combine(Root, "App/obj"), "Example.App.fortrania-diagnostics.sarif", SearchOption.AllDirectories).ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Build_WhenTheSettingsIgnoreFilesTheirPathsFind_ShouldNotTranslateAgainForThem()
    {
        // Arrange: the library's paths at any depth, and a file among them
        // that is ignored and is not FORTRAN.
        Put("Lib/lib.fortrania.json", """{ "output": ".", "sources": [ { "name": "Core", "files": [ { "paths": [ "fortran/**/*.f" ], "ignores": [ "**/draft_*.f" ] } ] } ] }""");
        Put("Lib/fortran/old/draft_one.f", "This is not FORTRAN.\n");
        (await BuildAsync()).Code.ShouldBe(0);

        // Act
        var unchanged = await BuildAsync();

        // Assert
        unchanged.Code.ShouldBe(0, unchanged.Output);
        unchanged.Output.ShouldNotContain("Translated:");
        File.ReadAllLines(Directory.GetFiles(Path.Combine(Root, "Lib/obj"), "fortrania.inventory", SearchOption.AllDirectories).Single())
            .ShouldContain("ignored " + Path.GetFullPath(Path.Combine(Root, "Lib/fortran/old/draft_one.f")));
    }
}
