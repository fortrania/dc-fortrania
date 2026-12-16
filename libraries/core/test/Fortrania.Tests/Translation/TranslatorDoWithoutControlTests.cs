using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// A <c>DO</c> with no control, which repeats until an <c>EXIT</c> leaves
/// it: with <c>CYCLE</c>, one inside another, one that names the label it
/// ends at, and in fixed form with the label joined to the word. The
/// expected lines are what the reference compiler's program wrote.
/// </summary>
public sealed class TranslatorDoWithoutControlTests : IDisposable
{
    private const string Free =
        """
        subroutine loops ( log )
           character*(*) log
           integer i, j, n
           open ( 26, file=log, status='new' )
           i = 0
           n = 0
           do
              i = i + 1
              if ( mod ( i, 2 ) == 0 ) cycle
              if ( i > 9 ) exit
              n = n + i
           end do
           write ( 26, '(a,2i4)' ) 'odd  ', i, n
           i = 0
           do
              i = i + 1
              j = 0
              do
                 j = j + 1
                 if ( j >= i ) exit
              end do
              if ( i * j > 20 ) exit
           end do
           write ( 26, '(a,2i4)' ) 'inner', i, j
           i = 0
           do 10
              i = i + 3
              if ( i > 10 ) exit
        10 continue
           write ( 26, '(a,i4)' ) 'label', i
           close ( 26 )
        end subroutine loops
        """;

    private const string Fixed =
        """
              SUBROUTINE FIXED ( LOG )
              CHARACTER*(*) LOG
              INTEGER I
              OPEN ( 27, FILE=LOG, STATUS='NEW' )
              I = 1
              DO10
                 I = I * 2
                 IF ( I .GT. 100 ) EXIT
           10 CONTINUE
              WRITE ( 27, '(A,I5)' ) 'JOINED', I
              CLOSE ( 27 )
              END
        """;

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenADoHasNoControl_ShouldRepeatUntilAnExitAsTheReferenceCompilersProgramDoes()
    {
        // Act
        var lines = _translation.Run("loops.f90", Free, "LOOPS");

        // Assert
        lines.ShouldBe(["odd    11  25", "inner   5   5", "label  12"]);
    }

    [Fact]
    public void Run_WhenADoWithNoControlIsInFixedFormWithItsLabelJoinedToIt_ShouldReadItSo()
    {
        // Act
        var lines = _translation.Run("fixed.f", Fixed, "FIXED");

        // Assert
        lines.ShouldBe(["JOINED  128"]);
    }
}
