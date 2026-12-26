using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// WHERE, as a statement and as a block with ELSEWHERE: a mask of an
/// expression, of a logical array and of sections; ELSEWHERE with a mask
/// of its own, of Fortran 95, and several of them; several assignments
/// under one mask; a mask that reads what the block stores to, which is
/// kept before anything is stored; a function taken only where the mask
/// holds; arrays of two dimensions; a function over arrays in the mask and
/// in what is stored; and a WHERE held by a logical IF. The expected
/// lines are what the reference compiler's program wrote.
/// </summary>
public sealed class TranslatorWhereTests : IDisposable
{
    private const string Source =
        """
        subroutine wher ( log )
          implicit none
          character*(*) log
          integer, parameter :: n = 5
          real :: a(n), b(n), c(n), m(2,3), q(2,3)
          integer :: k(n), i
          logical :: flag(n)
          open ( 26, file=log, status='new' )
          a = (/ 1.0, -2.0, 3.0, -4.0, 0.0 /)
          b = 9.0
          where ( a < 0.0 ) b = -a
          write ( 26, '(5f6.1)' ) b
          where ( a > 0.0 )
            b = sqrt ( a )
            c = 1.0
          elsewhere
            b = 0.0
            c = -1.0
          end where
          write ( 26, '(5f7.3)' ) b
          write ( 26, '(5f6.1)' ) c
          where ( a /= 0.0 ) a = 1.0 / a
          write ( 26, '(5f7.3)' ) a
          a = (/ 1.0, -2.0, 3.0, -4.0, 0.0 /)
          where ( a < 0.0 )
            a = -a
            b = a
          elsewhere
            a = a + 10.0
            b = -a
          end where
          write ( 26, '(5f6.1)' ) a
          write ( 26, '(5f6.1)' ) b
          k = (/ 5, 4, 3, 2, 1 /)
          where ( k(1:4) > k(2:5) ) k(1:4) = k(2:5)
          write ( 26, '(5i4)' ) k
          flag = k > 1
          where ( flag ) k = 0
          where ( .not. flag ) k = k + 7
          write ( 26, '(5i4)' ) k
          do i = 1, 3
            m(1,i) = real ( i )
            m(2,i) = -real ( i )
          end do
          q = 0.0
          where ( m > 0.0 )
            q = m * 2.0
          elsewhere
            q = m
          end where
          write ( 26, '(6f6.1)' ) q
          where ( m(1,:) > 1.5 ) m(2,:) = m(1,:) + sum ( m(1,:) )
          write ( 26, '(6f6.1)' ) m
          a = (/ 1.0, 2.0, 3.0, 4.0, 5.0 /)
          where ( a > sum ( a ) / n ) a = maxval ( a )
          write ( 26, '(5f6.1)' ) a
          where ( a(n:1:-1) > 4.5 ) c = a
          write ( 26, '(5f6.1)' ) c
          if ( n > 2 ) where ( a < 2.5 ) a = 0.5
          write ( 26, '(5f6.1)' ) a
          a = (/ 1.0, -2.0, 3.0, -4.0, 0.0 /)
          where ( a > 2.0 )
            c = 2.0
          elsewhere ( a > 0.0 )
            c = 1.0
          elsewhere ( a < -3.0 )
            c = -2.0
          elsewhere
            c = 0.0
          end where
          write ( 26, '(5f6.1)' ) c
          where ( a > 0.0 )
            a = -a
          elsewhere ( a < -3.0 )
            a = a * 10.0
          elsewhere
            a = 7.0
          end where
          write ( 26, '(5f6.1)' ) a
          b = (/ 5.0, 1.0, 4.0, 2.0, 3.0 /)
          where ( b > sum ( b ) / n )
            c = 1.0
          elsewhere ( b < minval ( b ) + 1.5 )
            c = -1.0
          end where
          write ( 26, '(5f6.1)' ) c
          close ( 26 )
        end subroutine wher
        """;

    private static readonly string[] Expected =
    [
        "   9.0   2.0   9.0   4.0   9.0",
        "  1.000  0.000  1.732  0.000  0.000",
        "   1.0  -1.0   1.0  -1.0  -1.0",
        "  1.000 -0.500  0.333 -0.250  0.000",
        "  11.0   2.0  13.0   4.0  10.0",
        " -11.0   2.0 -13.0   4.0 -10.0",
        "   4   3   2   1   1",
        "   0   0   0   8   8",
        "   2.0  -1.0   4.0  -2.0   6.0  -3.0",
        "   1.0  -1.0   2.0   8.0   3.0   9.0",
        "   1.0   2.0   3.0   5.0   5.0",
        "   1.0   2.0   1.0  -1.0  -1.0",
        "   0.5   0.5   3.0   5.0   5.0",
        "   1.0   0.0   2.0  -2.0   0.0",
        "  -1.0   7.0  -3.0 -40.0   7.0",
        "   1.0  -1.0   1.0  -1.0   0.0",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenAssignmentsAreMasked_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("wher.f90", Source, "WHER");

        // Assert
        lines.ShouldBe(Expected);
    }

    [Theory]
    [InlineData("real :: a(3), b(3)|a = 1.0|where ( a > 0.0 )|where ( a > 1.0 )|b = a|end where|end where", "A WHERE inside another, of Fortran 95, is not handled yet.")]
    [InlineData("real :: a(3), x|a = 1.0|where ( a > 0.0 )|x = 1.0|end where", "An assignment in a WHERE stores to an array, and this one stores a single value.")]
    [InlineData("real :: a(3)|a = 1.0|where ( a > 0.0 )|call t ( a )|end where", "A WHERE holds assignments to arrays and no other statement.")]
    [InlineData("real :: a(3)|a = 1.0|where ( a > 0.0 ) call t ( a )", "A WHERE holds an assignment and no other statement.")]
    [InlineData("real :: a(3), b(4)|a = 1.0|where ( a > 0.0 ) b = 1.0", "the shapes do not agree")]
    [InlineData("real :: a(3)|a = 1.0|elsewhere", "ELSEWHERE has no WHERE to belong to")]
    [InlineData("real :: a(3)|a = 1.0|where ( a > 0.0 )|a = 0.0|elsewhere|a = 1.0|elsewhere|a = 2.0|end where", "ELSEWHERE follows one of the same WHERE that has no mask, which is the last")]
    public void Translate_WhenAWhereIsWrongOrNotHandled_ShouldSaySo(string body, string expected)
    {
        // Act
        var result = _translation.Translate("try.f90", "subroutine s\n" + body.Replace('|', '\n') + "\nend subroutine s\n");

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains(expected, StringComparison.Ordinal));
    }
}
