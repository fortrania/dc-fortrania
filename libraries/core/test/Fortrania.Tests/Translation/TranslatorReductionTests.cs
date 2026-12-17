using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// The functions that give one value from the elements of an array, or along
/// one dimension an array of one fewer: SUM, PRODUCT, DOT_PRODUCT, MAXVAL,
/// MINVAL, MAXLOC, MINLOC, COUNT, ANY and ALL, of arrays, sections and
/// expressions of arrays, with masks, along either dimension of an array of
/// two, one inside another, of nothing, and of reals that are not numbers;
/// and standing in an assignment over arrays, a condition, the bound of a DO
/// and the arguments of a call. The expected lines are what the reference
/// compiler's program wrote.
/// </summary>
public sealed class TranslatorReductionTests : IDisposable
{
    private const string Source =
        """
        subroutine reduce ( log )
          implicit none
          character*(*) log
          integer, parameter :: m = 3, n = 4
          real ( kind = 8 ) :: x(5), y(5), a(m,n), col(n), row(m), nan
          real :: r(3), z(0)
          integer :: k(6), e(0), loc(1), loc2(2), i, j
          logical :: big(5)
          complex :: c(2)
          open ( 26, file=log, status='new' )
          x = (/ 1.5D0, -2.0D0, 3.25D0, 0.5D0, -1.0D0 /)
          y = (/ 2.0D0, 1.0D0, -1.0D0, 4.0D0, 3.0D0 /)
          k = (/ 3, 9, -4, 9, 0, 2 /)
          c = (/ (1.0, 2.0), (3.0, -1.0) /)
          do j = 1, n
            do i = 1, m
              a(i,j) = real ( 10 * i + j, kind = 8 ) * (-1.0D0) ** (i + j)
            end do
          end do
          write ( 26, '(a,3f10.4)' ) 'sum      ', sum ( x ), sum ( x(2:4) ), sum ( x, mask = x > 0.0D0 )
          write ( 26, '(a,2f10.4)' ) 'product  ', product ( x ), product ( x(1:5:2) )
          write ( 26, '(a,f10.4)' ) 'dot      ', dot_product ( x, y )
          write ( 26, '(a,2f8.2)' ) 'dot c    ', dot_product ( c, c )
          write ( 26, '(a,2f10.4)' ) 'max min  ', maxval ( x ), minval ( x )
          write ( 26, '(a,2f10.4)' ) 'maxv expr', maxval ( abs ( x - y ) ), minval ( x * y )
          write ( 26, '(a,4i4)' ) 'int      ', maxval ( k ), minval ( k ), sum ( k ), product ( k(1:2) )
          loc = maxloc ( k )
          write ( 26, '(a,i4)' ) 'maxloc   ', loc(1)
          write ( 26, '(a,3i4)' ) 'loc dim  ', maxloc ( k, dim = 1 ), minloc ( k, 1 ), maxloc ( x, mask = x < 2.0D0, dim = 1 )
          write ( 26, '(a,2i4,2l2)' ) 'count etc', count ( x > 0.0D0 ), count ( k == 9 ), any ( k < 0 ), all ( k < 10 )
          big = x > y
          write ( 26, '(a,i4,2l2)' ) 'logical  ', count ( big ), any ( big ), all ( .not. big )
          col = sum ( a, dim = 1 )
          row = sum ( a, dim = 2 )
          write ( 26, '(a,4f8.1)' ) 'col sums ', col
          write ( 26, '(a,3f8.1)' ) 'row sums ', row
          write ( 26, '(a,4f8.1)' ) 'col max  ', maxval ( a, dim = 1 )
          write ( 26, '(a,f8.1)' ) 'nested   ', maxval ( maxval ( a, dim = 2 ), dim = 1 )
          write ( 26, '(a,f8.1,f8.1)' ) 'whole 2d ', sum ( a ), maxval ( abs ( a(2:3,2:4) ) )
          loc2 = maxloc ( a )
          write ( 26, '(a,2i4)' ) 'maxloc2d ', loc2
          loc2 = minloc ( a(2:3,:) )
          write ( 26, '(a,2i4)' ) 'minloc2d ', loc2
          write ( 26, '(a,4i4)' ) 'loc along', maxloc ( a, dim = 1 )
          row(1:m) = sqrt ( sum ( a(1:m,1:n) ** 2, dim = 2 ) )
          write ( 26, '(a,3f10.4)' ) 'norms    ', row
          write ( 26, '(a,es14.6,2es14.6)' ) 'empty    ', sum ( z ), maxval ( z ), minval ( z )
          write ( 26, '(a,2i13,2i4)' ) 'empty int', maxval ( e ), minval ( e ), maxloc ( e, 1 ), count ( e > 0 )
          nan = 0.0D0
          nan = nan / nan
          r = (/ 2.0, 0.0, 5.0 /)
          r(2) = real ( nan )
          write ( 26, '(a,2f6.1,2i4)' ) 'nan      ', maxval ( r ), minval ( r ), maxloc ( r, 1 ), minloc ( r, 1 )
          r = real ( nan )
          write ( 26, '(a,2f6.1,2i4)' ) 'all nan  ', maxval ( r ), minval ( r ), maxloc ( r, 1 ), minloc ( r, 1 )
          if ( sum ( x ) > 2.0D0 ) write ( 26, '(a)' ) 'if holds'
          x(1:5) = x(1:5) / sum ( x(1:5) )
          write ( 26, '(a,5f8.4)' ) 'scaled   ', x
          do i = 1, int ( sum ( y ) )
            j = i
          end do
          write ( 26, '(a,i4)' ) 'do bound ', j
          call show ( sum ( y ), maxval ( k ) )
          close ( 26 )
        end subroutine reduce
        subroutine show ( s, l )
          real ( kind = 8 ) s
          integer l
          write ( 26, '(a,f8.2,i4)' ) 'passed   ', s, l
        end subroutine

        """;

    private static readonly string[] Expected =
    [
        "sum          2.2500    1.7500    5.2500",
        "product      4.8750   -4.8750",
        "dot         -3.2500",
        "dot c       15.00    0.00",
        "max min      3.2500   -2.0000",
        "maxv expr    4.2500   -3.2500",
        "int         9  -4  19  27",
        "maxloc      2",
        "loc dim     2   3   1",
        "count etc   3   2 T T",
        "logical     1 T F",
        "col sums     21.0   -22.0    23.0   -24.0",
        "row sums     -2.0     2.0    -2.0",
        "col max      31.0    22.0    33.0    24.0",
        "nested       33.0",
        "whole 2d     -2.0    34.0",
        "maxloc2d    3   3",
        "minloc2d    2   4",
        "loc along   3   2   3   2",
        "norms       25.0998   45.0555   65.0385",
        "empty      0.000000E+00 -3.402823E+38  3.402823E+38",
        "empty int  -2147483648   2147483647   0   0",
        "nan         5.0   2.0   3   1",
        "all nan     NaN   NaN   1   1",
        "if holds",
        "scaled     0.6667 -0.8889  1.4444  0.2222 -0.4444",
        "do bound    9",
        "passed       9.00   9",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenFunctionsOverArraysAreTaken_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("reduce.f90", Source, "REDUCE");

        // Assert
        lines.ShouldBe(Expected);
    }

    [Fact]
    public void Translate_WhenASumIsTaken_ShouldWriteTheLoopOverItsElementsBeforeTheStatement()
    {
        // Act
        _translation.Translate("reduce.f90", Source).Messages.Where(message => message.IsError).ShouldBeEmpty();

        // Assert: the elements are added in the order they lie, and the
        // statement names the variable they were added into.
        var unit = File.ReadAllText(Path.Combine(_translation.Output, "Example.Toolkit", "Generated", "Core", "REDUCE.g.cs")).ReplaceLineEndings("\n");
        unit.ShouldContain(
            """
                    t_14 = 0;
                    for (i_13 = 1; i_13 <= 5; i_13 += 1)
                    {
                        if (x[i_13 - 1] > 0.0)
                        {
                            t_14 = t_14 + (x[i_13 - 1]);
                        }
                    }
            """.ReplaceLineEndings("\n"));
        unit.ShouldContain("MaxValue(&x[0], 5, 1)");
    }

    [Theory]
    [InlineData("integer i|real a(3)|a = 1.0|i = 0|do while ( sum ( a ) > i )|i = i + 1|end do", "The condition of a DO WHILE calls a function over arrays")]
    [InlineData("integer i|real a(3)|a = 1.0|write ( *, * ) ( sum ( a(1:i) ), i = 1, 3 )", "SUM in a list is given I, which an implied DO there varies; that is not handled yet.")]
    [InlineData("real a(2,2,2), b(2,2)|a = 1.0|b = sum ( a, dim = 1 )", "SUM along one dimension of an array of more than two is not handled yet.")]
    [InlineData("character*4 t(3)|t = 'ab'|write ( *, * ) maxval ( t, mask = t /= 'x' )", "MAXVAL of text is not handled yet.")]
    public void Translate_WhenAFunctionOverArraysStandsWhereItIsNotHandled_ShouldSaySo(string body, string expected)
    {
        // Act
        var result = _translation.Translate("try.f90", "subroutine s\n" + body.Replace('|', '\n') + "\nend subroutine s\n");

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains(expected, StringComparison.Ordinal));
    }
}
