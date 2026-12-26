using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// A FORMAT between a unit's declarations and its first statement that
/// does something, in a unit where a statement over arrays has the
/// translator declare variables of its own: those are declared after the
/// FORMAT, which ends the declarations no more than a comment does.
/// </summary>
public sealed class TranslatorFormatPlacementTests : IDisposable
{
    private const string Source =
        """
        subroutine fmtp ( log )
          implicit none
          character*(*) log
          integer, parameter :: n = 3
          real ( kind = 8 ) w(2*n)
          integer i
          100 format ( 1x, i4 )
          if ( n <= 0 ) then
            return
          end if
          open ( 26, file=log, status='new' )
          w = 1.0d0
          i = int ( sum ( w(1:n) + w(n+1:2*n) ) )
          write ( 26, 100 ) i
          200 format ( 1x, 'after', i3 )
          write ( 26, 200 ) i + 1
          close ( 26 )
        end subroutine fmtp
        """;

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenAFormatStandsBeforeTheFirstStatementThatDoesSomething_ShouldDeclareWhatTheTranslatorMakesAfterIt()
    {
        // Act
        var lines = _translation.Run("fmtp.f90", Source, "FMTP");

        // Assert: what the reference compiler's program writes.
        lines.ShouldBe(["    6", " after  7"]);
    }

    [Fact]
    public void Translate_WhenADeclarationFollowsAStatementThatDoesSomething_ShouldStillSaySo()
    {
        // Act
        var result = _translation.Translate("try.f90", "subroutine s\ninteger i\n100 format ( i4 )\ni = 1\ninteger j\nend subroutine s\n");

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains("A declaration cannot follow the first executable statement of its program unit.", StringComparison.Ordinal));
    }
}
