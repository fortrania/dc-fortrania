using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// Statements over arrays where they were refused: one a labelled DO ends
/// at, jumped to and shared by two loops; expressions of arrays written,
/// of two dimensions, in an implied DO of the list, of text and under a
/// logical IF; and an array worked out as the argument of a function, in
/// an assignment, a condition, the bound of a DO and a statement over
/// arrays, and of a call, with labels to return to and without. The
/// expected lines are what the reference compiler's program wrote.
/// </summary>
public sealed class TranslatorArrayStatementTests : IDisposable
{
    private const string Source =
        """
        subroutine seven ( log )
           character*(*) log
           double precision a(4), b(4), m(2,3), total, x
           character*2 c(3)
           integer i, j, k, n, p
           external total
           p = 25
           open ( p, file=log, status='new' )
           a = (/ 1d0, 2d0, 3d0, 4d0 /)
           b = 0
           m = 1
           c(1) = 'ab'
           c(2) = 'cd'
           c(3) = 'ef'
           ! a statement over arrays a labelled DO ends at, and jumped to
           do 10 i = 1, 3
              if ( i == 2 ) go to 10
              m(1,i) = 5
        10    m(:,i) = m(:,i) + i
           do 20 i = 1, 2
           do 20 j = 1, 2
        20    b(i:i) = b(i:i) + j
           write ( p, '(a,6f5.1)' ) 'loops ', m
           write ( p, '(a,4f5.1)' ) 'share ', b
           ! expressions of arrays written
           write ( p, '(a,4f5.1)' ) 'expr  ', 2 * a(1:4) + b
           write ( p, '(a,6f5.1)' ) 'two   ', m(1:2,1:3) * 10 - 9
           write ( p, '(a,4f5.1)' ) 'inner ', ( a(1:2) * j, j = 1, 2 )
           write ( p, '(a,3a)' ) 'text  ', c(1:3) // '!'
           if ( a(1) > 0 ) write ( p, '(a,2f5.1)' ) 'guard ', -a(3:4)
           ! functions given an array worked out
           x = total ( a(1:3) * 2, 3 )
           write ( p, '(a,f6.1)' ) 'call  ', x
           x = total ( (/ 1d0, 2d0 /), 2 ) + total ( m(1,1:3) + a(2:4), 3 )
           write ( p, '(a,f6.1)' ) 'two   ', x
           if ( total ( a + 1, 4 ) > 13 ) write ( p, '(a)' ) 'if    yes'
           n = 0
           do k = 1, int ( total ( a(1:2) / 2, 2 ) * 2 )
              n = n + 1
           end do
           write ( p, '(a,i3)' ) 'bound ', n
           b(1:3) = a(1:3) + total ( a * 0 + 1, 4 )
           write ( p, '(a,3f5.1)' ) 'over  ', b(1:3)
           ! calls given an array worked out
           call show ( p, a(2:4) + 1, 3 )
           call pick ( a(1:2) * 3, *30, *40 )
           write ( p, '(a)' ) 'pick  none'
           go to 50
        30 write ( p, '(a)' ) 'pick  first'
           go to 50
        40 write ( p, '(a)' ) 'pick  second'
        50 close ( p )
        end subroutine seven

        double precision function total ( v, n )
           integer n
           double precision v(n)
           integer i
           total = 0
           do i = 1, n
              total = total + v(i)
           end do
        end function total

        subroutine show ( p, v, n )
           integer p, n
           double precision v(n)
           write ( p, '(a,3f5.1)' ) 'show  ', v
        end subroutine show

        subroutine pick ( v, * , * )
           double precision v(2)
           if ( v(2) > 5 ) return 2
           return 1
        end subroutine pick

        """;

    private static readonly string[] Expected =
    [
        "loops   6.0  2.0  3.0  3.0  8.0  4.0",
        "share   3.0  3.0  0.0  0.0",
        "expr    5.0  7.0  6.0  8.0",
        "two    51.0 11.0 21.0 21.0 71.0 31.0",
        "inner   1.0  2.0  2.0  4.0",
        "text  ab!cd!ef!",
        "guard  -3.0 -4.0",
        "call    12.0",
        "two     29.0",
        "if    yes",
        "bound   3",
        "over    5.0  6.0  7.0",
        "show    3.0  4.0  5.0",
        "pick  second",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenStatementsOverArraysStandWhereTheyWereRefused_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("seven.f90", Source, "SEVEN");

        // Assert
        lines.ShouldBe(Expected);
    }

    [Theory]
    [InlineData("subroutine s ( log )|character*(*) log|double precision a(2), f|external f|integer i|i = 0|do while ( f ( a * 2 ) > i )|i = i + 1|end do|end subroutine s", "The condition of a DO WHILE calls a function over arrays or one given an array worked out, or joins text of a length known only as the program runs, which is not handled yet")]
    [InlineData("subroutine s ( log )|character*(*) log|double precision a(2), f|external f|if ( a(1) > 0 ) then|a(1) = 1|else if ( f ( a + 1 ) > 0 ) then|a(1) = 2|end if|end subroutine s", "The condition of an ELSE IF calls a function over arrays or one given an array worked out, or joins text of a length known only as the program runs, which is not handled yet")]
    [InlineData("subroutine s ( log )|character*(*) log|double precision a(2)|read ( 5, * ) a(1:2) + 1|end subroutine s", "An expression stands in a list that is read, which the language does not allow")]
    public void Translate_WhenAnArrayIsWorkedOutWhereItIsNotTaken_ShouldSayWhy(string source, string expected)
    {
        // Act
        var result = _translation.Translate("try.f90", source.Replace('|', '\n') + "\n");

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains(expected, StringComparison.Ordinal));
    }
}
