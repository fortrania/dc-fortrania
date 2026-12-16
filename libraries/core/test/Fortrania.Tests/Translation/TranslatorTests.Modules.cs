using Fortrania.Tests.Emit;
using Fortrania.Translation;
using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// A module of one project used by another: translated together, and the
/// user alone against the first project's summary, which is to give the
/// same files. The module has a constant of each kind C# writes otherwise,
/// a name for two procedures, and a function that gives text.
/// </summary>
public sealed partial class TranslatorTests
{
    private const string Units =
        """
        module units
           implicit none
           integer, parameter :: dp = kind ( 1.d0 )
           real(dp), parameter :: au = 1.495978707d11
           complex(dp), parameter :: unit = ( 0.0_dp, 1.0_dp )
           character*4, parameter :: tag = 'AU'
           interface scaled
              module procedure scaled_d, scaled_i
           end interface
        contains
           real(dp) function scaled_d ( x )
              real(dp) x
              scaled_d = x / au
           end function scaled_d
           integer function scaled_i ( n )
              integer n
              scaled_i = 2 * n
           end function scaled_i
           character*6 function label ( n )
              integer n
              write ( label, '(a,i2)' ) 'n', n
           end function label
        end module units
        """;

    // The program ends with 2 + 10 + 3, as the reference compiler's does.
    private const string UnitsUser =
        """
        program tool
           use units
           character*6 s
           real(dp) d
           integer k
           d = scaled ( 2.0_dp * au )
           k = scaled ( 5 )
           s = label ( 7 )
           if ( tag /= 'AU' ) k = k + 100
           if ( aimag ( unit ) /= 1.0_dp ) k = k + 1000
           call exit ( int ( d ) + k + len_trim ( s ) )
        end program tool
        """;

    [Fact]
    public void Run_WhenAProjectUsesAModuleOfAnotherAgainstItsSummary_ShouldWriteWhatTranslatingBothAtOnceDoes()
    {
        // Arrange
        Put("core/units.f90", Units);
        Put("tool/main.f90", UnitsUser);
        var settings = Settings(Project("Example.Toolkit", Source("Core", "core/*.f90")), Project("Example.Tool", Source("ToolMain", "tool/*.f90")));
        var whole = Translate(settings);
        whole.Succeeded.ShouldBeTrue(string.Join('\n', whole.Messages));
        var files = Contents("out/Example.Tool");

        // The summary shows the module, a value as it is read back.
        var summary = Text("out/Example.Toolkit/Example.Toolkit.fortrania-summary.json");
        summary.ShouldContain("\"modules\": [");
        summary.ShouldContain("{\"name\":\"AU\",\"type\":");
        summary.ShouldContain("\"value\":\"149597870700\"");

        // The tool's translation goes, and so do the library's sources.
        Directory.Delete(Path.Combine(_root, "out/Example.Tool"), recursive: true);
        File.Delete(Path.Combine(_root, "core/units.f90"));

        // Act: the tool alone, against the library's summary.
        var apart = Translate(settings[1], new TranslationRunOptions { References = [Full("out/Example.Toolkit/Example.Toolkit.fortrania-summary.json")] });

        // Assert
        apart.Succeeded.ShouldBeTrue(string.Join('\n', apart.Messages));
        Contents("out/Example.Tool").ShouldBe(files);
        var compiled = TranslatedProgram.FromSources(
            Directory.GetFiles(Path.Combine(_root, "out"), "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText));
        compiled.RunMain("Example.Tool.Program").ShouldBe(15);
    }

    // Two projects with a module of one name: what only one of them has,
    // and AU, which both have with values a program tells apart.
    private const string GeometryUnits =
        """
        module units
           implicit none
           integer, parameter :: dp = kind ( 1.d0 )
           real(dp), parameter :: metre = 1.0_dp, au = 1.495978707d11
        end module units
        """;

    private const string AstroUnits =
        """
        module units
           implicit none
           integer, parameter :: wide = kind ( 1.d0 )
           real(wide), parameter :: au = 1.5d11, parsec = 3.0857d16
        end module units
        """;

    [Fact]
    public void Run_WhenTwoProjectsHaveAModuleOfOneNameAndAUnitUsesWhatOnlyOneHas_ShouldTakeEachFromItsOwn()
    {
        // Arrange
        Put("geometry/units.f90", GeometryUnits);
        Put("astro/units.f90", AstroUnits);
        Put("orbits/main.f90", "program orbits\n   use units\n   implicit none\n   call exit ( int ( metre ) + int ( parsec / 1.0d16 ) )\nend program orbits\n");

        // Act
        var result = Translate(Settings(
            Project("Example.Geometry", Source("Core", "geometry/*.f90")),
            Project("Example.Astro", Source("Core", "astro/*.f90")),
            Project("Example.Orbits", Source("Main", "orbits/*.f90"))));

        // Assert: one from each, as the reference compiler would give 1 + 3
        // had it the two.
        result.Succeeded.ShouldBeTrue(string.Join('\n', result.Messages));
        RunAll("Example.Orbits.Program").ShouldBe(4);
    }

    [Fact]
    public void Translate_WhenAUnitNamesWhatTwoProjectsModulesOfOneNameBothHave_ShouldSayWhichAndHowToChoose()
    {
        // Arrange
        Put("geometry/units.f90", GeometryUnits);
        Put("astro/units.f90", AstroUnits);
        Put("orbits/main.f90", "program orbits\n   use units\n   implicit none\n   call exit ( int ( au / 1.0d9 ) )\nend program orbits\n");

        // Act
        var result = Translate(Settings(
            Project("Example.Geometry", Source("Core", "geometry/*.f90")),
            Project("Example.Astro", Source("Core", "astro/*.f90")),
            Project("Example.Orbits", Source("Main", "orbits/*.f90"))));

        // Assert
        result.Succeeded.ShouldBeFalse();
        result.Messages.ShouldContain(message => message.IsError && message.Text.Contains(
            "AU is ambiguous: the unit names it, and it is AU of the module UNITS in Example.Geometry.Core and AU of the module UNITS in Example.Astro.Core. Say which project's module UNITS the source uses with \"imports\" in its settings.",
            StringComparison.Ordinal));
    }

    [Fact]
    public void Run_WhenTheSettingsImportAModuleOfOneNameFromAProject_ShouldTakeThatOneAndAFileEntrysOwnBeforeTheSources()
    {
        // Arrange: the source takes Geometry's UNITS, and the files of one
        // entry Astro's.
        Put("geometry/units.f90", GeometryUnits);
        Put("astro/units.f90", AstroUnits);
        Put("orbits/main.f90", "program orbits\n   use units\n   implicit none\n   integer n\n   call galactic ( n )\n   call exit ( 1000 * int ( au / 1.0d9 ) + n )\nend program orbits\n");
        Put("orbits/galactic/far.f90", "subroutine galactic ( n )\n   use units\n   implicit none\n   integer n\n   n = int ( au / 1.0d9 )\nend subroutine galactic\n");
        var orbits = Source("Main", "orbits/*.f90");
        orbits.Imports["units"] = "Example.Geometry";
        orbits.Files.Add(new TranslationOptions.FileOptions { Paths = ["orbits/galactic/*.f90"], Imports = { ["UNITS"] = "Example.Astro" } });

        // Act
        var result = Translate(Settings(
            Project("Example.Geometry", Source("Core", "geometry/*.f90")),
            Project("Example.Astro", Source("Core", "astro/*.f90")),
            Project("Example.Orbits", orbits)));

        // Assert: 149 from Geometry's AU, 150 from Astro's.
        result.Succeeded.ShouldBeTrue(string.Join('\n', result.Messages));
        RunAll("Example.Orbits.Program").ShouldBe(149150);
    }

    [Theory]
    [InlineData("Example.Nowhere", "UNITS", "The source Main imports the module UNITS from the project Example.Nowhere, which the run does not have.")]
    [InlineData("Example.Geometry", "KINDS", "The source Main imports the module KINDS from the project Example.Geometry, which has no module of that name.")]
    public void Translate_WhenTheSettingsImportAModuleFromWhereThereIsNone_ShouldSaySo(string project, string module, string expected)
    {
        // Arrange
        Put("geometry/units.f90", GeometryUnits);
        Put("orbits/main.f90", "program orbits\n   use units\n   implicit none\n   call exit ( int ( metre ) )\nend program orbits\n");
        var orbits = Source("Main", "orbits/*.f90");
        orbits.Imports[module] = project;

        // Act
        var result = Translate(Settings(Project("Example.Geometry", Source("Core", "geometry/*.f90")), Project("Example.Orbits", orbits)));

        // Assert
        result.Messages.ShouldContain(message => message.IsError && message.Text == expected);
    }

    [Fact]
    public void Translate_WhenTwoProjectsModulesOfOneNameHaveAProcedureOfOneName_ShouldSayACallCouldNotTellThemApart()
    {
        // Arrange
        const string WithScale = "module units\ncontains\n   double precision function scale ( x )\n      double precision x\n      scale = 2 * x\n   end function scale\nend module units\n";
        Put("geometry/units.f90", WithScale);
        Put("astro/units.f90", WithScale);

        // Act
        var result = Translate(Settings(Project("Example.Geometry", Source("Core", "geometry/*.f90")), Project("Example.Astro", Source("Core", "astro/*.f90"))));

        // Assert
        result.Messages.ShouldContain(message => message.IsError && message.Text.Contains(
            "The module UNITS of the project Example.Astro and the one of the project Example.Geometry both have the procedure SCALE, which a call could not tell apart.",
            StringComparison.Ordinal));
    }

    // Compiles all that the run wrote and calls the Main of a program.
    private int RunAll(string program) =>
        TranslatedProgram.FromSources(Directory.GetFiles(Path.Combine(_root, "out"), "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText))
            .RunMain(program);
}
