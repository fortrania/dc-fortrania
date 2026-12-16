using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// One name brought in from two modules, as the language reads it: names
/// only one of them has; one renamed; one constant reached through two
/// modules, which is one; a name for several procedures in both, whose
/// procedures are joined; a name a procedure inside the unit declares
/// again, and one a procedure of a module brings in by a USE of its own
/// over its module's. And what the language refuses: two constants of one
/// name, even of one value, that the unit names; a name brought in and
/// declared again; and, not handled yet, a module that brings in one name
/// from two. The expected lines are what the reference compiler's program
/// wrote, and the refusals are the reference compiler's.
/// </summary>
public sealed class TranslatorUseAssociationTests : IDisposable
{
    private const string Modules =
        """
        module a
           implicit none
           integer, parameter :: x = 1, onlya = 10
           interface twice
              module procedure twice_i
           end interface
        contains
           integer function twice_i ( i )
              integer i
              twice_i = 2 * i
           end function twice_i
        end module a

        module b
           implicit none
           integer, parameter :: x = 2, onlyb = 20
           interface twice
              module procedure twice_r
           end interface
        contains
           real function twice_r ( r )
              real r
              twice_r = 2 * r
           end function twice_r
        end module b

        module c
           use a
        end module c

        module d
           integer, parameter :: x = 4
        contains
           integer function own ( )
              use b, only: x
              own = x
           end function own
        end module d
        """;

    private const string Assoc =
        """
        subroutine assoc ( log )
           use a
           use b, xb => x
           use c
           character*(*) log
           integer n
           open ( 24, file=log, status='new' )
           write ( 24, '(a,4i4)' ) 'names ', onlya, onlyb, x, xb
           write ( 24, '(a,i4,f6.1)' ) 'twice ', twice ( 3 ), twice ( 1.5 )
           n = inner ( )
           write ( 24, '(a,2i4)' ) 'shade ', n, mine ( )
           close ( 24 )
        contains
           integer function inner ( )
              integer onlya
              onlya = 7
              inner = onlya + x
           end function inner
           integer function mine ( )
              use d, only: own
              mine = own ( )
           end function mine
        end subroutine assoc
        """;

    private static readonly string[] Expected =
    [
        "names   10  20   1   2",
        "twice    6   3.0",
        "shade    8   2",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenOneNameIsBroughtInFromTwoModulesAndTheLanguageAllowsIt_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Arrange
        _translation.Add("modules.f90", Modules);

        // Act
        var lines = _translation.Run("assoc.f90", Assoc, "ASSOC");

        // Assert
        lines.ShouldBe(Expected);
    }

    [Theory]
    [InlineData("subroutine s|use a|use b|print *, x|end subroutine s", "X is ambiguous: the unit names it, and it is X of the module A and X of the module B.")]
    [InlineData("subroutine s|use a|use b|integer y(x)|y = 0|end subroutine s", "X is ambiguous: the unit names it, and it is X of the module A and X of the module B.")]
    [InlineData("module a2|integer, parameter :: x = 1|end module a2|module b2|integer, parameter :: x = 1|end module b2|subroutine s|use a2|use b2|print *, x|end subroutine s", "X is ambiguous: the unit names it, and it is X of the module A2 and X of the module B2.")]
    [InlineData("subroutine s|use a|integer x|end subroutine s", "X is brought in from the module A, and declared by the unit as well, which the language does not allow.")]
    [InlineData("module e|use a|use b|end module e", "X is X of the module A and X of the module B: a module that brings in one name from two modules is not handled yet.")]
    public void Translate_WhenANameIsBroughtInAsTheLanguageDoesNotAllow_ShouldSayWhy(string source, string expected)
    {
        // Arrange
        _translation.Add("modules.f90", Modules);

        // Act
        var result = _translation.Translate("try.f90", source.Replace('|', '\n') + "\n");

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains(expected, StringComparison.Ordinal));
    }
}
