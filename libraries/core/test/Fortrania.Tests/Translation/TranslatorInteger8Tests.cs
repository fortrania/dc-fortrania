using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// Whole numbers of 64 bits, <c>INTEGER(8)</c>: declared by a kind, by
/// <c>SELECTED_INT_KIND</c> and by <c>INTEGER*8</c>; written with a kind;
/// in arithmetic with those of 32 bits, and converted to and from them
/// and reals; as the variable of a <c>DO</c>, a subscript and a power;
/// kept, in a <c>COMMON</c> block and given by <c>DATA</c>; given to
/// procedures and to the functions the language supplies; in a product
/// of matrices; read and written by a format, by a list and unformatted;
/// and read from the clock. A procedure inside another uses the kind and
/// the constants of the one it stands in. The expected lines are what
/// the reference compiler's program wrote.
/// </summary>
public sealed class TranslatorInteger8Tests : IDisposable
{
    private const string Source =
        """
        subroutine wide ( log )
          implicit none
          character*(*) log
          integer, parameter :: i8 = selected_int_kind(18)
          integer, parameter :: dp = kind(1.0d0)
          integer(i8), parameter :: modulus = 2147483647_i8
          integer(i8), parameter :: multiplier = 48271_i8
          integer(i8) :: seed, state, big, sizes(4), a, b, j, total, c1, c2, rate, v(3)
          integer(i8) :: grid(2,2), other(2,2), prod(2,2), kept
          integer(kind=8) :: k8
          integer*8 :: s8
          integer(i8), save :: held = 5000000000_i8
          integer(i8) :: first = 7000000000_i8
          integer :: i, n, small(4)
          real :: r
          real(dp) :: x, d
          logical :: ok
          character(len=40) :: line
          common /wide8/ kept
          data v / 1_i8, 20000000000_i8, -3_i8 /
          open ( 26, file=log, status='new' )
          seed = 12345
          state = seed
          do i = 1, 5
            state = mod ( state * multiplier, modulus )
          end do
          write ( 26, '(a,i0)' ) 'state ', state
          big = 2147483647_i8 * 4_i8 + 5
          write ( 26, '(a,i0,1x,i20)' ) 'big ', big, big
          write ( 26, * ) big, -big
          n = int ( mod ( big, 41_i8 ) ) - 20
          write ( 26, '(a,i0)' ) 'narrowed ', n
          k8 = int ( 3.75d9, i8 )
          s8 = int ( n, kind = 8 ) * 1000000000_i8
          write ( 26, '(a,i0,1x,i0)' ) 'converted ', k8, s8
          x = real ( big, dp ) / 2
          write ( 26, '(a,f16.1)' ) 'real ', x
          sizes = (/ 10_i8, 20_i8, 30_i8, 40_i8 /)
          sizes(2) = sizes(1) + sizes(4) * 100000000000_i8
          write ( 26, '(a,4(1x,i0))' ) 'sizes ', sizes
          a = iand ( ishft ( big, -32 ), 4294967295_i8 )
          b = iand ( big, 4294967295_i8 )
          write ( 26, '(a,i0,1x,i0)' ) 'halves ', a, b
          write ( 26, '(a,i0,1x,i0,1x,i0)' ) 'max min abs ', max ( big, 1_i8 ), min ( big, 7_i8 ), abs ( -big )
          if ( big > 2147483647 ) write ( 26, '(a)' ) 'compared'
          call bump ( big, n )
          write ( 26, '(a,i0,1x,i0)' ) 'passed ', big, twice ( big )
          write ( 26, '(a,i0,1x,i0)' ) 'kinds ', kind ( big ), kind ( n )
          write ( 26, '(a,i0)' ) 'huge ', huge ( big )
          big = 6000000000_i8
          n = big / 3000000000_i8
          i = big - 5999999990_i8
          write ( 26, '(a,i0,1x,i0)' ) 'assigned narrower ', n, i
          big = n
          big = big + 2**30
          write ( 26, '(a,i0)' ) 'widened ', big
          r = big
          d = big * 3
          write ( 26, '(a,es12.5,1x,f14.1)' ) 'to reals ', r, d
          big = 2.5d10
          write ( 26, '(a,i0)' ) 'from real ', big
          total = 0
          do j = 3000000000_i8, 3000000004_i8, 2
            total = total + j
          end do
          write ( 26, '(a,i0,1x,i0)' ) 'do ', total, j
          small = (/ 10, 20, 30, 40 /)
          j = 3
          write ( 26, '(a,i0)' ) 'subscript ', small(j)
          write ( 26, '(a,i0)' ) 'power ', 3_i8 ** 25 + 2_i8 ** n
          write ( 26, '(a,i0,1x,i0)' ) 'kept ', held, first
          kept = 123456789012_i8
          call show
          ok = big > n .and. big /= 25000000001_i8
          write ( 26, '(a,l1)' ) 'logic ', ok
          write ( 26, '(a,3(1x,i0))' ) 'data ', v
          grid = reshape ( (/ 1_i8, 2_i8, 3_i8, 4_i8 /), (/ 2, 2 /) )
          other = grid * 1000000000_i8
          prod = matmul ( grid, other )
          write ( 26, '(a,4(1x,i0))' ) 'product ', prod
          write ( 26, '(a,i0,1x,i0)' ) 'sum max ', sum ( other ), maxval ( other )
          line = '  98765432109  -5 '
          read ( line, * ) big, j
          write ( 26, '(a,i0,1x,i0)' ) 'list read ', big, j
          line = '123456789012345'
          read ( line, '(i15)' ) big
          write ( 26, '(a,i0)' ) 'read ', big
          write ( line, '(i20)' ) big * 10
          write ( 26, '(a,a)' ) 'internal ', trim ( line )
          call take ( 5_i8, 4000000000_i8 * 2 )
          call system_clock ( c1, rate )
          call system_clock ( c2 )
          write ( 26, '(a,l1,1x,l1)' ) 'clock ', rate >= 1000, c2 >= c1
          write ( 26, '(a,i0,1x,i0,1x,i0)' ) 'more ', mod ( -big, 7_i8 ), sign ( 5_i8, -big ), dim ( big, 5_i8 )
          write ( 26, '(a,i0,1x,i0)' ) 'bits ', ior ( ishft ( 1_i8, 40 ), 5_i8 ), not ( 0_i8 )
          open ( 9, status='scratch', form='unformatted' )
          write ( 9 ) big, v
          rewind ( 9 )
          big = 0
          v = 0
          read ( 9 ) big, v
          write ( 26, '(a,4(1x,i0))' ) 'unformatted ', big, v
          close ( 9 )
          close ( 26 )
        contains
          subroutine bump ( w, by )
            integer(i8), intent(inout) :: w
            integer, intent(in) :: by
            w = w + by
          end subroutine
          function twice ( w ) result ( t )
            integer(i8), intent(in) :: w
            integer(i8) :: t
            t = multiplier - multiplier + 2 * w
          end function
        end subroutine wide
        subroutine show
          integer(kind=8) :: kept
          common /wide8/ kept
          write ( 26, '(a,i0)' ) 'common ', kept
        end subroutine
        subroutine take ( a, b )
          integer(kind=8) :: a, b
          write ( 26, '(a,i0,1x,i0)' ) 'taken ', a, b
        end subroutine

        """;

    private static readonly string[] Expected =
    [
        "state 887213142",
        "big 8589934593           8589934593",
        "           8589934593          -8589934593",
        "narrowed 14",
        "converted 3750000000 14000000000",
        "real     4294967296.5",
        "sizes  10 4000000000010 30 40",
        "halves 2 1",
        "max min abs 8589934593 7 8589934593",
        "compared",
        "passed 8589934607 17179869214",
        "kinds 8 4",
        "huge 9223372036854775807",
        "assigned narrower 2 10",
        "widened 1073741826",
        "to reals  1.07374E+09   3221225478.0",
        "from real 25000000000",
        "do 9000000006 3000000006",
        "subscript 30",
        "power 847288609447",
        "kept 5000000000 7000000000",
        "common 123456789012",
        "logic T",
        "data  1 20000000000 -3",
        "product  7000000000 10000000000 15000000000 22000000000",
        "sum max 10000000000 4000000000",
        "list read 98765432109 -5",
        "read 123456789012345",
        "internal     1234567890123450",
        "taken 5 8000000000",
        "clock T T",
        "more -5 -5 123456789012340",
        "bits 1099511627781 -1",
        "unformatted  123456789012345 1 20000000000 -3",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenWholeNumbersAreOf64Bits_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("wide.f90", Source, "WIDE");

        // Assert
        lines.ShouldBe(Expected);
    }

    [Fact]
    public void Translate_WhenAWholeNumberIsOf64Bits_ShouldDeclareItSoAndConvertWhereTheSizesMeet()
    {
        // Act
        _translation.Translate("wide.f90", Source).Messages.Where(message => message.IsError).ShouldBeEmpty();

        // Assert: its type, a number of its kind, and the conversion an
        // assignment to the narrower makes, which C# does not make itself.
        var unit = File.ReadAllText(Path.Combine(_translation.Output, "Example.Toolkit", "Generated", "Core", "WIDE.g.cs")).ReplaceLineEndings("\n");
        unit.ShouldContain("long big = 0;");
        unit.ShouldContain("const long modulus = 2147483647L;");
        unit.ShouldContain("n = (int)(big / 3000000000L);");
    }

    [Theory]
    [InlineData("integer n|n = 5|call take ( n )", "Argument 1 of TAKE is a whole number of 32 bits, and A there is one of 64: the procedure would read or store past it.")]
    [InlineData("call take ( 3 )", "Argument 1 of TAKE is a whole number of 32 bits, and A there is one of 64")]
    [InlineData("integer(8) w|w = 7|call narrow ( w )", "Argument 1 of NARROW is a whole number of 64 bits, and A there is one of 32")]
    [InlineData("integer(8) c|integer r|call system_clock ( c, r )", "SYSTEM_CLOCK given whole numbers of both sizes")]
    [InlineData("integer(2) n", "INTEGER of kind 2 is not supported: REAL, COMPLEX and INTEGER of kinds 4 and 8 are, and LOGICAL of kind 4.")]
    public void Translate_WhenTheSizesOfWholeNumbersDoNotAgree_ShouldSaySo(string body, string expected)
    {
        // Act
        var result = _translation.Translate(
            "try.f90",
            "subroutine s\n" + body.Replace('|', '\n') + "\nend subroutine s\nsubroutine take ( a )\ninteger(8) a\na = 1\nend subroutine\nsubroutine narrow ( a )\ninteger a\na = 1\nend subroutine\n");

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains(expected, StringComparison.Ordinal));
    }
}
