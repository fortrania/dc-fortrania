using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// An array written out with more than single values in it: an array
/// among its values, whole, a section or an expression of arrays; an
/// implied <c>DO</c>, one inside another, with a step and backwards,
/// with values that change how many a turn gives, and with no turn at
/// all; one array written out inside another; standing in an assignment,
/// to an allocatable array too, in a function over arrays, in a list
/// that is written and as an argument; and as a named constant and a
/// first value, where it is worked out when translating. The variable of
/// an implied <c>DO</c> is its own. The expected lines are what the
/// reference compiler's program wrote.
/// </summary>
public sealed class TranslatorArrayConstructorTests : IDisposable
{
    private const string Source =
        """
        subroutine ctor ( log )
          implicit none
          character*(*) log
          integer :: a(10), b(3), c(6), i, j, n, t(6), big(20)
          real(8) :: x(5), y(8)
          integer, allocatable :: d(:)
          integer, parameter :: np = 4
          integer, parameter :: k(6) = (/ (i, i = 1, 6) /)
          integer, parameter :: sq(np) = (/ (i * i, i = 1, np) /)
          real(8), parameter :: h(5) = (/ (0.5d0 * i, i = 0, 4) /)
          integer, parameter :: mix(7) = (/ 9, (i, -i, i = 1, 2), 8, 7 /)
          integer, parameter :: m(2,3) = reshape ( (/ ((10 * i + j, i = 1, 2), j = 1, 3) /), (/ 2, 3 /) )
          integer, parameter :: back(4) = (/ (i, i = 8, 2, -2) /)
          integer :: first(5) = (/ (2 * i, i = 1, 5) /)
          real :: w(3) = (/ (1.5 * i, i = 1, 3) /)
          open ( 26, file=log, status='new' )
          n = 4
          i = 77
          a = (/ (i, i = 1, 10) /)
          write ( 26, '(10i4)') a
          write ( 26, '(i0)') i
          b = (/ 7, 8, 9 /)
          c = (/ b, b + 1 /)
          write ( 26, '(6i4)') c
          c = (/ 0, b(1:2), 5, (i * i, i = 1, 2) /)
          write ( 26, '(6i4)') c
          x = (/ (0.5d0 * i, i = 1, 5) /)
          write ( 26, '(5f6.2)') x
          y = (/ (x(i), -x(i), i = 1, n) /)
          write ( 26, '(8f6.2)') y
          t = (/ ((i * 10 + j, j = 1, 2), i = 1, 3) /)
          write ( 26, '(6i4)') t
          t = (/ ((j, j = 1, i), i = 1, 3) /)
          write ( 26, '(6i4)') t
          a = (/ (i, i = 10, 1, -1) /)
          write ( 26, '(10i4)') a
          a(1:5) = (/ (i, i = 2, n * 2 + 2, 2) /)
          write ( 26, '(10i4)') a
          write ( 26, '(i0)') sum ( (/ (i, i = 1, 100) /) )
          write ( 26, '(6i4)') (/ (i + 1, i = 1, 3) /), (/ b /)
          call show ( (/ (2 * i, i = 1, 4) /), 4 )
          call show ( (/ b, (i, i = 1, 2) /), 5 )
          d = (/ (i, i = 1, n) /)
          write ( 26, '(i0,1x,4i3)') size ( d ), d
          big = 0
          big(1:n*3) = (/ (b, i = 1, n) /)
          write ( 26, '(20i2)') big
          c = (/ (i, i = 5, 4) , 1, 2, 3, 4, 5, 6 /)
          write ( 26, '(6i4)') c
          a = 0
          a(1:6) = (/ (/ 1, 2 /), (/ (i, i = 3, 4) /), b(2:3) /)
          write ( 26, '(10i4)') a
          if ( any ( (/ (i, i = 1, 3) /) == 2 ) ) write ( 26, '(a)') 'found'
          write ( 26, '(6i4)' ) k
          write ( 26, '(4i4)' ) sq
          write ( 26, '(5f6.2)' ) h
          write ( 26, '(7i4)' ) mix
          write ( 26, '(6i4)' ) m
          write ( 26, '(4i4)' ) back
          write ( 26, '(5i4)' ) first
          write ( 26, '(3f6.2)' ) w
          close ( 26 )
        contains
          subroutine show ( v, m )
            integer :: m, v(m)
            write ( 26, '(5i4)') v
          end subroutine
        end subroutine ctor

        """;

    private static readonly string[] Expected =
    [
        "   1   2   3   4   5   6   7   8   9  10",
        "77",
        "   7   8   9   8   9  10",
        "   0   7   8   5   1   4",
        "  0.50  1.00  1.50  2.00  2.50",
        "  0.50 -0.50  1.00 -1.00  1.50 -1.50  2.00 -2.00",
        "  11  12  21  22  31  32",
        "   1   1   2   1   2   3",
        "  10   9   8   7   6   5   4   3   2   1",
        "   2   4   6   8  10   5   4   3   2   1",
        "5050",
        "   2   3   4   7   8   9",
        "   2   4   6   8",
        "   7   8   9   1   2",
        "4   1  2  3  4",
        " 7 8 9 7 8 9 7 8 9 7 8 9 0 0 0 0 0 0 0 0",
        "   1   2   3   4   5   6",
        "   1   2   3   4   8   9   0   0   0   0",
        "found",
        "   1   2   3   4   5   6",
        "   1   4   9  16",
        "  0.00  0.50  1.00  1.50  2.00",
        "   9   1  -1   2  -2   8   7",
        "  11  21  12  22  13  23",
        "   8   6   4   2",
        "   2   4   6   8  10",
        "  1.50  3.00  4.50",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenArraysAreWrittenOutWithArraysAndImpliedDoLoops_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("ctor.f90", Source, "CTOR");

        // Assert
        lines.ShouldBe(Expected);
    }

    [Fact]
    public void Translate_WhenAnArrayIsWrittenOutWithAnImpliedDo_ShouldFillATemporaryArrayByALoopOfAVariableOfItsOwn()
    {
        // Act
        _translation.Translate("ctor.f90", Source).Messages.Where(message => message.IsError).ShouldBeEmpty();

        // Assert: as many elements as the turns come to, and the loop,
        // whose variable is not the unit's I.
        var unit = File.ReadAllText(Path.Combine(_translation.Output, "Example.Toolkit", "Generated", "Core", "CTOR.g.cs")).ReplaceLineEndings("\n");
        unit.ShouldContain("Take((long)10 * 4);");
        unit.ShouldContain("for (i_1 = 1; i_1 <= 10; i_1 += 1)");
        unit.ShouldNotContain("for (i = 1; i <= 10; i += 1)");
    }

    [Theory]
    [InlineData("integer :: a(6), b(3), i|a = 1|b = (/ (sum ( a(1:i) ), i = 1, 3) /)", "stands among the values of an implied DO and is given I, which the implied DO varies; that is not handled yet.")]
    [InlineData("character(len=2) :: c(3)|integer :: i|c = (/ ('ab', i = 1, 3) /)", "An array of text worked out in a statement is not handled yet.")]
    [InlineData("integer :: i, n|integer, parameter :: k(3) = (/ (i, i = 1, n) /)|print '(3i3)', k", "The values I takes in an implied DO are whole numbers known when translating")]
    [InlineData("integer :: i|integer, parameter :: k(3) = (/ (i, i = 1, 3, 0) /)|print '(3i3)', k", "The step of I in an implied DO is nothing.")]
    [InlineData("integer :: a(3), i|a = (/ (i, i = 1, 3 /)", "A closing parenthesis is expected after an implied DO.")]
    public void Translate_WhenAnImpliedDoIsNotHandledOrIsWrong_ShouldSaySo(string body, string expected)
    {
        // Act
        var result = _translation.Translate("try.f90", "subroutine s\n" + body.Replace('|', '\n') + "\nend subroutine s\n");

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains(expected, StringComparison.Ordinal));
    }
}
