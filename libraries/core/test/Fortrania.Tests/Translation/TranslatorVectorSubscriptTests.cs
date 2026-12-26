using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// A subscript that is an array of places, a vector subscript: an array
/// whole, a section of one, one written out, an expression of arrays, and
/// such a section inside another; read through and stored through, in one
/// dimension and in several; where the array of places is itself what is
/// stored to; in a list that is written and one that is read, in a
/// function over arrays, as an argument, which is a copy, and of text.
/// The expected lines are what the reference compiler's program wrote.
/// </summary>
public sealed class TranslatorVectorSubscriptTests : IDisposable
{
    private const string Source =
        """
        subroutine vsub ( log )
          implicit none
          character*(*) log
          integer, parameter :: p(3) = (/ 4, 1, 2 /)
          integer :: a(5), k(3), b(3), m(3,4), r(2,3), i, j, n, k2(2)
          real :: x(6), y(3), q(3,3), v(3), w(3)
          integer, allocatable :: z(:)
          logical :: l(5)
          character(len=3) :: c(4), d(2)
          character(len=20) :: line
          open ( 26, file=log, status='new' )
          a = (/ 10, 20, 30, 40, 50 /)
          k = (/ 5, 1, 3 /)
          b = a(k)
          write ( 26, '(3i4)') b
          b = a((/ 2, 2, 4 /))
          write ( 26, '(3i4)') b
          b = a(k - 1 + (/ 0, 1, 0 /)) + 1
          write ( 26, '(3i4)') b
          b = a(k(3:1:-1))
          write ( 26, '(3i4)') b
          b = a(k((/ 2, 3, 1 /)))
          write ( 26, '(3i4)') b
          a(k) = (/ 1, 2, 3 /)
          write ( 26, '(5i4)') a
          a(k) = a(k) * 2
          write ( 26, '(5i4)') a
          a(k) = a(1:3)
          write ( 26, '(5i4)') a
          a(1:3) = a(k)
          write ( 26, '(5i4)') a
          a((/ 4, 2 /)) = 0
          write ( 26, '(5i4)') a
          k = (/ 3, 1, 2 /)
          k = k(k)
          write ( 26, '(3i4)') k
          k(1:3) = a(k(3:1:-1))
          write ( 26, '(3i4)') k
          do j = 1, 4
            do i = 1, 3
              m(i, j) = 10 * i + j
            end do
          end do
          k2 = (/ 3, 1 /)
          k = (/ 4, 2, 1 /)
          r = m(k2, k)
          write ( 26, '(6i4)') r
          r = m(k2, 2:4)
          write ( 26, '(6i4)') r
          b = m(2, k)
          write ( 26, '(3i4)') b
          m(k2, 1) = (/ -1, -2 /)
          write ( 26, '(12i4)') m
          m(k2, k) = r
          write ( 26, '(12i4)') m
          a = (/ 10, 20, 30, 40, 50 /)
          k = (/ 5, 1, 3 /)
          write ( 26, '(3i4)') a(k)
          write ( 26, '(3i4)') a(k) + 1
          write ( 26, '(4i4)') a((/ 1, 5 /)), a(k(1:2))
          write ( 26, '(3i4,l2)') sum ( a(k) ), maxval ( a(k) ), size ( a(k) ), any ( a(k) > 45 )
          call show ( a(k), 3 )
          call show ( a(k + 0) / 10, 3 )
          write ( 26, '(5i4)') a
          write ( 26, '(i4)') total ( a(k), 3 )
          x = (/ 1.5, 2.5, 3.5, 4.5, 5.5, 6.5 /)
          y = x(k) + x((/ 1, 1, 1 /))
          write ( 26, '(3f6.2)') y
          z = a(k)
          write ( 26, '(4i4)') size ( z ), z
          z = (/ a(k), a(k(2:3)) /)
          write ( 26, '(6i4)') size ( z ), z
          n = 3
          b = a((/ (2 * i - 1, i = 1, n) /))
          write ( 26, '(3i4)') b
          l = .false.
          l(k) = .true.
          write ( 26, '(5l2)') l
          write ( 26, '(3i4)') a(p)
          write ( 26, '(3i4)') a(p(2:3))
          line = '7 8 9'
          read ( line, * ) a(k)
          write ( 26, '(5i4)') a
          do i = 1, 3
            q(i, :) = (/ 1.0 * i, 2.0 * i, 3.0 * i /)
          end do
          v = (/ 1.0, 2.0, 3.0 /)
          w = matmul ( q(k - 2 * (/ 1, 0, 1 /) + (/ 0, 1, 0 /), :), v )
          write ( 26, '(3f8.2)') w
          w = matmul ( q, v((/ 3, 2, 1 /)) )
          write ( 26, '(3f8.2)') w
          write ( 26, '(4f8.2)') reshape ( q((/ 1, 3 /), (/ 2, 1 /)), (/ 4 /) )
          c(1) = 'abc'
          c(2) = 'def'
          c(3) = 'ghi'
          c(4) = 'jkl'
          write ( 26, '(4a4)') c((/ 4, 2 /))
          d = c((/ 3, 1 /))
          write ( 26, '(2a4)') d
          call step ( a, k, 3 )
          write ( 26, '(5i4)') a
          if ( a(1) > 0 ) a(k) = -a(k)
          write ( 26, '(5i4)') a
          write ( 26, '(3i6)') dot_product ( a(k), a(p) ), maxloc ( a(k) ), count ( a(p) > 0 )
          close ( 26 )
        contains
          subroutine show ( t, m )
            integer :: m, t(m)
            write ( 26, '(a,5i4)') 'show', t
            t(1) = -99
          end subroutine
          integer function total ( t, m )
            integer :: m, t(m)
            total = sum ( t )
          end function
        end subroutine vsub

        subroutine step ( a, k, n )
          integer :: n, a(*), k(n)
          a(k) = a(k) + 1
          a(k(1:2)) = a(k(2:1:-1))
        end subroutine step
        """;

    private static readonly string[] Expected =
    [
        "  50  10  30",
        "  20  20  40",
        "  41  11  21",
        "  30  10  50",
        "  10  30  50",
        "   2  20   3  40   1",
        "   4  20   6  40   2",
        "  20  20   6  40   4",
        "   4  20   6  40   4",
        "   4   0   6   0   4",
        "   2   3   1",
        "   4   6   0",
        "  34  14  32  12  31  11",
        "  32  12  33  13  34  14",
        "  24  22  21",
        "  -2  21  -1  12  22  32  13  23  33  14  24  34",
        "  14  21  34  13  22  33  13  23  33  12  24  32",
        "  50  10  30",
        "  51  11  31",
        "  10  50  50  10",
        "  90  50   3 T",
        "show  50  10  30",
        "show   5   1   3",
        "  10  20  30  40  50",
        "  90",
        "  7.00  3.00  5.00",
        "   3  50  10  30",
        "   5  50  10  30  10  30",
        "  10  30  50",
        " T F T F T",
        "  40  10  20",
        "  10  20",
        "   8  20   9  40   7",
        "   42.00   28.00   14.00",
        "   10.00   20.00   30.00",
        "    2.00    6.00    1.00    3.00",
        " jkl def",
        " ghi abc",
        "   8  20  10  40   9",
        "  -8  20 -10  40  -9",
        "  -496     2     2",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenSubscriptsAreArraysOfPlaces_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("vsub.f90", Source, "VSUB");

        // Assert
        lines.ShouldBe(Expected);
    }

    [Fact]
    public void Translate_WhenAnArrayIsReadThroughAnArrayOfPlaces_ShouldReadTheElementAtThePlaceEachTurnHas()
    {
        // Act
        _translation.Translate("vsub.f90", Source).Messages.Where(message => message.IsError).ShouldBeEmpty();

        // Assert: B = A ( K ) is one loop, with no temporary array.
        var unit = File.ReadAllText(Path.Combine(_translation.Output, "Example.Toolkit", "Generated", "Core", "VSUB.g.cs")).ReplaceLineEndings("\n");
        unit.ShouldMatch(@"b\[(i_\d+) - 1\] = a\[k\[\1 - 1\] - 1\];");
    }

    [Theory]
    [InlineData("integer :: k(3)|k = (/ 3, 1, 2 /)|k(k) = (/ 7, 8, 9 /)", "K is stored to through a subscript that is an array and reads K, or what shares its storage; that is not handled yet.")]
    [InlineData("integer :: a(4)|real :: x(2)|x = 1.0|a = 1|print *, a(x)", "A subscript of A is an array of other than whole numbers.")]
    [InlineData("integer :: a(4), m(2,2)|m = 1|a = 1|print *, a(m)", "A subscript of A is an array of more than one dimension, which the language does not allow.")]
    [InlineData("integer :: a(4), k(3), b(2)|k = 1|a = 1|b = a(k)", "A has 3 element(s) where 2 are stored to, in dimension 1 of the statement: the shapes do not agree.")]
    [InlineData("real :: h(4)|call random_number ( h((/ 2, 4 /)) )", "RANDOM_NUMBER is given a section of H through a subscript that is an array, which the language has no procedure store to.")]
    [InlineData("integer :: a(5), i|a = 1|print '(3i4)', (a((/ i, i + 1 /)), i = 1, 2)", "An array worked out in a list is given I, which an implied DO there varies; that is not handled yet.")]
    public void Translate_WhenASubscriptThatIsAnArrayIsNotHandledOrIsWrong_ShouldSaySo(string body, string expected)
    {
        // Act
        var result = _translation.Translate("try.f90", "subroutine s\n" + body.Replace('|', '\n') + "\nend subroutine s\n");

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains(expected, StringComparison.Ordinal));
    }
}
