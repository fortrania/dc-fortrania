using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// <c>MERGE</c>, one of two values by a condition: of numbers of every
/// type and of logical values, single ones and, element by element, whole
/// arrays and sections, with a single value beside an array; standing in
/// an expression and in a condition. The expected lines are what the
/// reference compiler's program wrote.
/// </summary>
public sealed class TranslatorMergeTests : IDisposable
{
    private const string Source =
        """
        subroutine mrg ( log )
          implicit none
          character*(*) log
          integer, parameter :: dp = kind(1.0d0)
          integer :: i, n, a(5), b(5), c(5)
          integer(8) :: w
          real(dp) :: x, y(3), z(3)
          real :: r
          complex :: q
          logical :: flag, picks(5), l
          open ( 26, file=log, status='new' )
          flag = .true.
          n = 7
          x = merge ( 2.0_dp**12, 2.0_dp**26, flag )
          write ( 26, '(f12.1)') x
          x = merge ( 2.0_dp**(-12), 2.0_dp**(-27), .not. flag )
          write ( 26, '(es12.4)') x
          i = merge ( n + 1, n - 1, n > 5 )
          w = merge ( 5000000000_8, 1_8, i == 8 )
          r = merge ( 1.5, 2.5, i < 0 )
          q = merge ( (1.0, 2.0), (3.0, 4.0), flag )
          l = merge ( flag, .false., n == 7 )
          write ( 26, '(i0,1x,i0,1x,f4.1,1x,2f4.1,1x,l1)') i, w, r, q, l
          do i = 1, 5
            a(i) = i
            b(i) = 10 * i
          end do
          c = merge ( a, b, mod ( a, 2 ) == 0 )
          write ( 26, '(5i4)') c
          picks = a > 3
          c = merge ( a, 0, picks )
          write ( 26, '(5i4)') c
          c(2:4) = merge ( b(1:3), -a(3:5), b(1:3) > 15 )
          write ( 26, '(5i4)') c
          y = (/ 1.0_dp, -2.0_dp, 3.0_dp /)
          z = merge ( y, 0.0_dp, y > 0 ) + merge ( 1.0_dp, 2.0_dp, flag )
          write ( 26, '(3f6.1)') z
          write ( 26, '(i0)') merge ( 1, 2, flag ) + merge ( 10, 20, .not. flag )
          if ( merge ( n, 0, flag ) == 7 ) write ( 26, '(a)') 'chosen'
          close ( 26 )
        end subroutine mrg

        """;

    private static readonly string[] Expected =
    [
        "      4096.0",
        "  7.4506E-09",
        "8 5000000000  2.5  1.0 2.0 T",
        "  10   2  30   4  50",
        "   0   0   0   4   5",
        "   0  -3  20  30   5",
        "   2.0   1.0   4.0",
        "21",
        "chosen",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenOneOfTwoValuesIsChosen_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("mrg.f90", Source, "MRG");

        // Assert
        lines.ShouldBe(Expected);
    }

    [Fact]
    public void Translate_WhenOneOfTwoValuesIsChosen_ShouldWriteTheChoiceWhereItStands()
    {
        // Act
        _translation.Translate("mrg.f90", Source).Messages.Where(message => message.IsError).ShouldBeEmpty();

        // Assert: no call, and only the value chosen is worked out.
        var unit = File.ReadAllText(Path.Combine(_translation.Output, "Example.Toolkit", "Generated", "Core", "MRG.g.cs")).ReplaceLineEndings("\n");
        unit.ShouldContain("i = (n > 5 ? n + 1 : n - 1);");
    }

    [Theory]
    [InlineData("character(len=3) :: c|c = merge ( 'abc', 'xyz', .true. )", "MERGE is given a character value, which it cannot take.")]
    [InlineData("integer :: n|n = merge ( 1, 2.0, .true. )", "The arguments of MERGE differ in type: an integer and a real.")]
    [InlineData("integer :: n|n = merge ( 1, 2, 3 )", "What MERGE chooses by is an integer, and a logical value is needed.")]
    [InlineData("integer :: n|n = merge ( 1, 2 )", "MERGE is given 2 arguments, which it cannot take.")]
    public void Translate_WhenMergeIsGivenWhatItDoesNotTake_ShouldSaySo(string body, string expected)
    {
        // Act
        var result = _translation.Translate("try.f90", "subroutine s\n" + body.Replace('|', '\n') + "\nend subroutine s\n");

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains(expected, StringComparison.Ordinal));
    }
}
