using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// Blocks with a name, of Fortran 90. A DO: EXIT and CYCLE that give the
/// name of a loop around the innermost, a loop with no control left by
/// name, a named DO WHILE, a named loop that ends at a label, and loops
/// three deep. A block IF and a SELECT CASE, whose statements give the
/// name again. The expected lines are what the reference compiler's program
/// wrote.
/// </summary>
public sealed class TranslatorNamedBlockTests : IDisposable
{
    private const string Source =
        """
        subroutine ndo ( log )
          implicit none
          character*(*) log
          integer :: i, j, k, n, total
          open ( 26, file=log, status='new' )
          ! EXIT by name leaves the outer loop from the inner.
          total = 0
          outer: do i = 1, 5
            inner: do j = 1, 5
              if ( j > i ) cycle outer
              if ( i * j > 12 ) exit outer
              total = total + i * j
            end do inner
          end do outer
          write ( 26, '(3i5)' ) total, i, j
          ! A loop with no control, left by name, and an unnamed EXIT inside.
          n = 0
          k = 0
          loopa: do
            n = n + 1
            do j = 1, 10
              if ( j > n ) exit
              k = k + j
              if ( k > 40 ) exit loopa
            end do
          end do loopa
          write ( 26, '(3i5)' ) n, k, j
          ! A named DO WHILE, and CYCLE by its own name.
          n = 0
          k = 0
          w: do while ( n < 10 )
            n = n + 1
            if ( mod ( n, 3 ) == 0 ) cycle w
            k = k + n
          end do w
          write ( 26, '(2i5)' ) n, k
          ! A named loop that ends at a label, and three deep.
          total = 0
          a: do 10 i = 1, 3
            b: do j = 1, 3
              c: do k = 1, 3
                if ( k == 2 ) cycle b
                if ( i == 3 ) exit a
                total = total + 100 * i + 10 * j + k
              end do c
            end do b
        10 end do a
          write ( 26, '(4i5)' ) total, i, j, k
          ! Names on a block IF and on a SELECT CASE, given again inside them.
          do i = 1, 4
            pick: select case ( i )
            case ( 1 ) pick
              k = 10
            case ( 2:3 )
              test: if ( i == 2 ) then
                k = 20
              else if ( i == 7 ) then test
                k = 70
              else test
                k = 30
              end if test
            case default pick
              k = 40
            end select pick
            write ( 26, '(2i5)' ) i, k
          end do
          close ( 26 )
        end subroutine ndo
        """;

    private static readonly string[] Expected =
    [
        "   49    4    4",
        "    6   41    3",
        "   10   37",
        " 1026    3    1    1",
        "    1   10",
        "    2   20",
        "    3   30",
        "    4   40",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenLoopsAreLeftByName_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("ndo.f90", Source, "NDO");

        // Assert
        lines.ShouldBe(Expected);
    }

    [Theory]
    [InlineData("a: do i = 1, 3|end do", "END DO closes the block named A, and is to give that name")]
    [InlineData("do i = 1, 3|end do a", "END DO A is of a block that has no name")]
    [InlineData("a: do i = 1, 3|end do b", "END DO B is of the block named A")]
    [InlineData("a: if ( i > 0 ) then|end if", "END IF closes the block named A, and is to give that name")]
    [InlineData("a: if ( i > 0 ) then|else b|end if a", "ELSE B is of the block named A")]
    [InlineData("if ( i > 0 ) then|else if ( i < 0 ) then b|end if", "ELSE IF B is of a block that has no name")]
    [InlineData("a: select case ( i )|case ( 1 ) b|end select a", "CASE B is of the block named A")]
    [InlineData("a: select case ( i )|case default|end select", "END SELECT closes the block named A, and is to give that name")]
    [InlineData("a: do i = 1, 3|exit b|end do a", "EXIT B is in no DO loop of that name.")]
    [InlineData("a: do i = 1, 3|end do a|do i = 1, 3|cycle a|end do", "CYCLE A is in no DO loop of that name.")]
    [InlineData("a: i = 2", "A names a statement that opens no block")]
    public void Translate_WhenANameIsWrongOrNotHandled_ShouldSaySo(string body, string expected)
    {
        // Act
        var result = _translation.Translate("try.f90", "subroutine s\ninteger i\ni = 1\n" + body.Replace('|', '\n') + "\nend subroutine s\n");

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains(expected, StringComparison.Ordinal));
    }
}
