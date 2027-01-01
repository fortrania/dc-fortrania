using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// <c>GAMMA</c> of Fortran 2008, in both precisions: the runtime's, which
/// is rounded correctly, so one result on every system and at every level
/// of accuracy; and of a constant, worked out as the program is
/// translated by the same routine.
/// </summary>
public sealed class TranslatorGammaTests : IDisposable
{
    private const string Source =
        """
        subroutine gammas ( log )
          implicit none
          character*(*) log
          double precision x, half
          real r
          double precision, parameter :: g = gamma ( 0.5d0 )
          real, parameter :: gr = gamma ( 0.5 )
          open ( 26, file=log, status='new' )
          half = 0.5d0
          x = 170.0d0
          r = 0.5
          write ( 26, '(z16.16,1x,z16.16)' ) gamma ( half ), g
          write ( 26, '(z8.8,1x,z8.8)' ) gamma ( r ), gr
          write ( 26, '(es22.15)' ) gamma ( x )
          close ( 26 )
        end subroutine gammas
        """;

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenAProgramTakesTheGammaFunction_ShouldWriteTheNumbersRoundedCorrectlyInEachPrecision()
    {
        // Act
        var lines = _translation.Run("gammas.f90", Source, "GAMMAS");

        // Assert: the square root of pi as each precision holds it
        // nearest, the same worked out as the program runs and as it is
        // translated; and the product of the whole numbers up to 169,
        // which only the function of double precision holds, written
        // as the language writes an exponent of three digits.
        lines.ShouldBe(
        [
            "3FFC5BF891B4EF6B 3FFC5BF891B4EF6B",
            "3FE2DFC5 3FE2DFC5",
            " 4.269068009004705+304",
        ]);
    }

    [Fact]
    public void Translate_WhenAConstantIsTheGammaOfAConstant_ShouldWriteTheExpressionBesideItsValue()
    {
        // Act
        var result = _translation.Translate("gammas.f90", Source);
        var text = File.ReadAllText(Directory.GetFiles(_translation.Output, "GAMMAS.g.cs", SearchOption.AllDirectories).Single());

        // Assert
        result.Succeeded.ShouldBeTrue(string.Join('\n', result.Messages));
        text.ShouldContain("const double g = 1.772453850905516 /* GAMMA(0.5D0) */;");
        text.ShouldContain("/* GAMMA(0.5) */;");
    }

    [Fact]
    public void Translate_WhenAConstantIsTheGammaOfNothing_ShouldSayItIsNoConstant()
    {
        // Arrange: the gamma function has no number to give at nothing.
        const string Pole =
            """
            subroutine pole ( y )
              implicit none
              double precision y
              double precision, parameter :: g = gamma ( 0.0d0 )
              y = g
            end subroutine pole
            """;

        // Act
        var result = _translation.Translate("pole.f90", Pole);

        // Assert
        result.Succeeded.ShouldBeFalse();
    }
}
