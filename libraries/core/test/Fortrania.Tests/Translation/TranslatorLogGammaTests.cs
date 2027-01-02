using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// <c>LOG_GAMMA</c> of Fortran 2008, in both precisions: the runtime's,
/// which is rounded correctly, so one result on every system and at every
/// level of accuracy; and of a constant, worked out as the program is
/// translated by the same routine.
/// </summary>
public sealed class TranslatorLogGammaTests : IDisposable
{
    private const string Source =
        """
        subroutine loggammas ( log )
          implicit none
          character*(*) log
          double precision x, half, below
          real r
          double precision, parameter :: g = log_gamma ( 0.5d0 )
          real, parameter :: gr = log_gamma ( 0.5 )
          open ( 26, file=log, status='new' )
          half = 0.5d0
          x = 1000.0d0
          below = -2.5d0
          r = 0.5
          write ( 26, '(z16.16,1x,z16.16)' ) log_gamma ( half ), g
          write ( 26, '(z8.8,1x,z8.8)' ) log_gamma ( r ), gr
          write ( 26, '(es22.15)' ) log_gamma ( x )
          write ( 26, '(f20.17)' ) log_gamma ( below )
          close ( 26 )
        end subroutine loggammas
        """;

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenAProgramTakesTheLogarithmOfGamma_ShouldWriteTheNumbersRoundedCorrectlyInEachPrecision()
    {
        // Act
        var lines = _translation.Run("loggammas.f90", Source, "LOGGAMMAS");

        // Assert: half the logarithm of pi as each precision holds it
        // nearest, the same worked out as the program runs and as it is
        // translated; the logarithm for a number whose gamma no type
        // holds; and that of the size of gamma where gamma is below
        // nothing.
        lines.ShouldBe(
        [
            "3FE250D048E7A1BD 3FE250D048E7A1BD",
            "3F128682 3F128682",
            " 5.905220423209181E+03",
            "-0.05624371649767405",
        ]);
    }

    [Fact]
    public void Translate_WhenAConstantIsTheLogarithmOfGammaOfAConstant_ShouldWriteTheExpressionBesideItsValue()
    {
        // Act
        var result = _translation.Translate("loggammas.f90", Source);
        var text = File.ReadAllText(Directory.GetFiles(_translation.Output, "LOGGAMMAS.g.cs", SearchOption.AllDirectories).Single());

        // Assert
        result.Succeeded.ShouldBeTrue(string.Join('\n', result.Messages));
        text.ShouldContain("const double g = 0.5723649429247001 /* LOG_GAMMA(0.5D0) */;");
        text.ShouldContain("/* LOG_GAMMA(0.5) */;");
    }

    [Fact]
    public void Translate_WhenAConstantIsTheLogarithmOfGammaOfAWholeNumberBelowNothing_ShouldSayItIsNoConstant()
    {
        // Arrange: gamma has no number to give at a whole number below
        // nothing, and so no logarithm.
        const string Pole =
            """
            subroutine pole ( y )
              implicit none
              double precision y
              double precision, parameter :: g = log_gamma ( -1.0d0 )
              y = g
            end subroutine pole
            """;

        // Act
        var result = _translation.Translate("pole.f90", Pole);

        // Assert
        result.Succeeded.ShouldBeFalse();
    }
}
