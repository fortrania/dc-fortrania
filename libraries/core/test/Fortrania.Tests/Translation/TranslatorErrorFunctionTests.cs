using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// The error function and its complement, ERF and ERFC of Fortran 2008,
/// in both precisions: of one number, over a section, in a test, and of
/// a constant. The results are written as their bits, and the expected
/// lines are the numbers rounded correctly, which is one result on every
/// system and at every level of accuracy. Three of them are a unit from
/// what a C library in long use gives.
/// </summary>
public sealed class TranslatorErrorFunctionTests : IDisposable
{
    private const string Source =
        """
        subroutine erfs ( log )
          implicit none
          character*(*) log
          real(8) :: x(6), y(3)
          real(4) :: s(6), t(3)
          integer :: i
          open ( 26, file=log, status='new' )
          x = (/ 0.0d0, 0.5d0, -0.9d0, 1.3d0, 3.0d0, -7.0d0 /)
          do i = 1, 6
            write ( 26, '(z16.16,1x,z16.16)' ) erf ( x(i) ), erfc ( x(i) )
          end do
          s = real ( x )
          do i = 1, 6
            write ( 26, '(z8.8,1x,z8.8)' ) erf ( s(i) ), erfc ( s(i) )
          end do
          y = erf ( x(2:4) ) + erfc ( x(4:2:-1) )
          write ( 26, '(3(z16.16,1x))' ) y
          t = erfc ( s(1:3) * 2.0 )
          write ( 26, '(3(z8.8,1x))' ) t
          if ( erf ( x(2) ) > erfc ( x(2) ) ) write ( 26, '(a)' ) 'half is above'
          write ( 26, '(f12.8)' ) erf ( x(5) ) + erfc ( x(5) )
          close ( 26 )
        end subroutine erfs
        """;

    private static readonly string[] Expected =
    [
        "0000000000000000 3FF0000000000000",
        "3FE0A7EF5C18EDD2 3FDEB02147CE245C",
        "BFE98045A6C8A2E6 3FFCC022D3645173",
        "3FEDE364A1372D3A 3FB0E4DAF646962E",
        "3FEFFFD1AC4135F9 3EF729DF6503422A",
        "BFF0000000000000 4000000000000000",
        "00000000 3F800000",
        "3F053F7B 3EF5810A",
        "BF4C022D 3FE60117",
        "3F6F1B25 3D8726D9",
        "3F7FFE8D 37B94EFB",
        "BF800000 40000000",
        "3FE2C48ABAE1C098 3FF0000000000000 3FF69DBAA28F1FB4",
        "3F800000 3E21130B 3FFE9A84",
        "half is above",
        "  1.00000000",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenAProgramTakesTheErrorFunction_ShouldWriteTheNumbersRoundedCorrectly()
    {
        // Act
        var lines = _translation.Run("erfs.f90", Source, "ERFS");

        // Assert
        lines.ShouldBe(Expected);
    }

    [Fact]
    public void Translate_WhenAConstantIsTheErrorFunctionOfAConstant_ShouldWriteTheExpressionBesideItsValue()
    {
        // Arrange
        const string Constants =
            """
            subroutine consts ( y, z )
              implicit none
              double precision y
              real z
              double precision, parameter :: e = erf ( 0.5d0 )
              double precision, parameter :: c = erfc ( 3.0d0 )
              real, parameter :: er = erf ( 0.5 )
              real, parameter :: cr = erfc ( 3.0 )
              y = e + c
              z = er + cr
            end subroutine consts
            """;

        // Act
        var result = _translation.Translate("consts.f90", Constants);
        var text = File.ReadAllText(Directory.GetFiles(_translation.Output, "CONSTS.g.cs", SearchOption.AllDirectories).Single());

        // Assert
        result.Succeeded.ShouldBeTrue(string.Join('\n', result.Messages));
        text.ShouldContain("const double e = 0.5204998778130465 /* ERF(0.5D0) */;");
        text.ShouldContain("/* ERFC(3.0D0) */;");
        text.ShouldContain("/* ERF(0.5) */;");
        text.ShouldContain("/* ERFC(3.0) */;");
    }

    [Theory]
    [InlineData("integer :: i|real :: x|i = 1|x = erf ( i )", "ERF is given an integer, which it cannot take.")]
    [InlineData("real :: x|x = erfc ( 1.0, 2.0 )", "ERFC is given 2 arguments, which it cannot take.")]
    public void Translate_WhenTheErrorFunctionIsGivenWhatItDoesNotTake_ShouldSaySo(string body, string expected)
    {
        // Act
        var result = _translation.Translate("try.f90", "subroutine s\n" + body.Replace('|', '\n') + "\nend subroutine s\n");

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains(expected, StringComparison.Ordinal));
    }
}
