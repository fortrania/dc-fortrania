using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// A procedure of a module that names a common block the library names
/// too, and procedures passed as arguments: one of a module from a unit
/// that uses it, one of a module and one of the library from within the
/// module. The expected lines are what the reference compiler's program
/// wrote.
/// </summary>
public sealed class TranslatorModulePassingTests : IDisposable
{
    private const string Source =
        """
        module shapes
           implicit none
        contains
           double precision function half ( x )
              double precision x
              half = x / 2.0d0
           end function half
        
           double precision function viaown ( x )
              double precision x, apply, sq
              external apply, sq
              viaown = apply ( half, x ) + apply ( sq, x )
           end function viaown
        
           subroutine bump ( k )
              integer k, count
              common / cnt / count
              count = count + k
           end subroutine bump
        end module shapes
        
        double precision function sq ( x )
           double precision x
           sq = x * x
        end function sq
        
        double precision function apply ( g, x )
           double precision g, x
           external g
           apply = g ( x )
        end function apply
        
        subroutine mods ( log )
           use shapes
           character*(*) log
           integer p, count
           double precision apply
           external apply
           common / cnt / count
           p = 24
           open ( p, file=log, status='new' )
           count = 1
           call bump ( 5 )
           call bump ( 10 )
           write ( p, '(a,i4)' ) 'count', count
           write ( p, '(a,f8.2)' ) 'half', apply ( half, 9.0d0 )
           write ( p, '(a,f8.2)' ) 'own', viaown ( 4.0d0 )
           close ( p )
        end subroutine mods
        """;

    private static readonly string[] Expected =
    [
        "count  16",
        "half    4.50",
        "own   18.00",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenAModuleSharesACommonBlockAndItsProceduresArePassed_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("mods.f90", Source, "MODS");
        var module = File.ReadAllText(Path.Combine(_translation.Output, "Example.Toolkit", "Generated", "Core", "Modules.SHAPES.VIAOWN.g.cs"));

        // Assert
        lines.ShouldBe(Expected);

        // From within the module its own procedure is given with the
        // module itself, and one of the library with the library.
        module.ShouldContain("_VIAOWN_passes_HALF_of_SHAPES");
        module.ShouldContain("_library.APPLY(");
    }
}
