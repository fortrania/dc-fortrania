using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// <c>TRANSFER</c> of one number read as another, with no size: a real
/// as the whole number of as many bytes and back, of single values,
/// elements and constants, standing in an assignment, an expression, a
/// list and a condition. The numbers are of one size, so that what is
/// read is the same whatever the order of a machine's bytes. The expected
/// lines are what the reference compiler's program wrote.
/// </summary>
public sealed class TranslatorTransferValueTests : IDisposable
{
    private const string Source =
        """
        subroutine trf ( log )
          implicit none
          character*(*) log
          integer, parameter :: dp = kind(1.0d0), i8 = selected_int_kind(18)
          real(dp) :: value, back, c(2,2)
          real :: r
          integer :: n, i, j
          integer(i8) :: bits, upper, lower
          open ( 26, file=log, status='new' )
          value = 1.5_dp
          bits = transfer ( value, bits )
          upper = iand ( ishft ( bits, -32 ), 4294967295_i8 )
          lower = iand ( bits, 4294967295_i8 )
          write ( 26, '(i0,1x,i0,1x,i0)') bits, upper, lower
          back = transfer ( bits, back )
          write ( 26, '(f6.2)') back
          r = 1.0
          n = transfer ( r, n )
          write ( 26, '(i0,1x,i0)') n, transfer ( -2.0, 1 )
          r = transfer ( 1073741824, 1.0 )
          write ( 26, '(f6.2)') r
          c = reshape ( (/ 1.0_dp, 2.0_dp, 3.0_dp, 4.0_dp /), (/ 2, 2 /) )
          do j = 1, 2
            do i = 1, 2
              bits = transfer ( c(i, j), bits )
              write ( 26, '(i0)') bits
            end do
          end do
          write ( 26, '(i0)') transfer ( value, bits ) + transfer ( 2.0_dp, 1_i8 )
          if ( transfer ( value, bits ) > 0 ) write ( 26, '(a)') 'positive'
          close ( 26 )
        end subroutine trf

        """;

    private static readonly string[] Expected =
    [
        "4609434218613702656 1073217536 0",
        "  1.50",
        "1065353216 -1073741824",
        "  2.00",
        "4607182418800017408",
        "4611686018427387904",
        "4613937818241073152",
        "4616189618054758400",
        "9221120237041090560",
        "positive",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenOneNumberIsReadAsAnother_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("trf.f90", Source, "TRF");

        // Assert
        lines.ShouldBe(Expected);
    }

    [Fact]
    public void Translate_WhenOneNumberIsReadAsAnother_ShouldGiveTheRuntimeTheValueAndNameBothTypes()
    {
        // Act
        _translation.Translate("trf.f90", Source).Messages.Where(message => message.IsError).ShouldBeEmpty();

        // Assert: the second argument says the type and is not worked out.
        var unit = File.ReadAllText(Path.Combine(_translation.Output, "Example.Toolkit", "Generated", "Core", "TRF.g.cs")).ReplaceLineEndings("\n");
        unit.ShouldContain("bits = Transfer<double, long>(value);");
        unit.ShouldContain("back = Transfer<long, double>(bits);");
        unit.ShouldContain("n = Transfer<float, int>(r);");
    }

    [Theory]
    [InlineData("real(8) :: a(4)|integer(8) :: b|a = 1|b = transfer ( a, b )", "TRANSFER stands where it is not handled yet; it is taken of one number read as another")]
    [InlineData("character(len=8) :: c|integer(8) :: b|c = 'abcdefgh'|b = transfer ( c, b )", "TRANSFER stands where it is not handled yet")]
    [InlineData("logical :: l|integer :: n|l = .true.|n = transfer ( l, n )", "TRANSFER stands where it is not handled yet")]
    [InlineData("real :: r|integer :: n(2)|r = 1|n = transfer ( r, n )", "TRANSFER is taken with its size given")]
    public void Translate_WhenTransferIsOfWhatIsNotHandled_ShouldSaySo(string body, string expected)
    {
        // Act
        var result = _translation.Translate("try.f90", "subroutine s\n" + body.Replace('|', '\n') + "\nend subroutine s\n");

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains(expected, StringComparison.Ordinal));
    }
}
