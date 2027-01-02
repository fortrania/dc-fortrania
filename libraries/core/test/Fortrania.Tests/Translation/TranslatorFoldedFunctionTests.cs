using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// The sine and the cosine of constants in double precision, which the
/// translator works out as it translates by the routine the program
/// would call as it runs: a named constant is the bits the program would
/// have, and is written with the expression it was worked out of beside
/// it.
/// </summary>
public sealed class TranslatorFoldedFunctionTests : IDisposable
{
    private const string Source =
        """
        subroutine folded ( log )
          implicit none
          character*(*) log
          double precision half, s, c, both, x, hs, hc, root
          parameter ( half = 0.5d0 )
          parameter ( s = sin ( half ), c = dcos ( 0.5d0 ) )
          parameter ( both = s * s + cos ( half ) ** 2 )
          parameter ( root = sqrt ( 2.0d0 ) * max ( s, c ) )
          parameter ( hs = sin ( -96.5d0 ), hc = cos ( -96.5d0 ) )
          open ( 26, file=log, status='new' )
          x = half
          write ( 26, '(z16.16,1x,z16.16)' ) s, c
          write ( 26, '(z16.16,1x,z16.16)' ) sin ( x ), cos ( x )
          write ( 26, '(z16.16,1x,z16.16)' ) both, root
          write ( 26, '(z16.16,1x,z16.16)' ) hs, hc
          close ( 26 )
        end subroutine folded
        """;

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenANamedConstantIsTheSineOrTheCosineOfAConstant_ShouldGiveItTheBitsTheProgramWouldWorkOut()
    {
        // Act
        var lines = _translation.Run("folded.f90", Source, "FOLDED");

        // Assert: the two rounded correctly, as the routines the runtime's
        // are ported from give them, whether worked out as the program is
        // translated or as it runs; and the sum of their squares worked
        // out of the two, with a product of more functions of constants,
        // as the reference compiler works the same statements out. The last two are of a number whose sine and
        // cosine one system's own library rounds the other way, so a
        // translator that took that library's would write another line.
        lines.ShouldBe(
        [
            "3FDEAEE8744B05F0 3FEC1528065B7D50",
            "3FDEAEE8744B05F0 3FEC1528065B7D50",
            "3FF0000000000000 3FF3DB804EE76703",
            "BFE8DA88A685AE7C BFE428236AB41735",
        ]);
    }

    [Fact]
    public void Translate_WhenAConstantIsWorkedOutOfAnExpression_ShouldWriteTheExpressionBesideItsValue()
    {
        // Act
        var result = _translation.Translate("folded.f90", Source);
        var text = File.ReadAllText(Directory.GetFiles(_translation.Output, "FOLDED.g.cs", SearchOption.AllDirectories).Single());

        // Assert: what was worked out says what of, and what was written
        // outright stands alone.
        result.Succeeded.ShouldBeTrue(string.Join('\n', result.Messages));
        text.ShouldContain("const double half = 0.5;");
        text.ShouldContain("const double s = 0.479425538604203 /* SIN(HALF) */;");
        text.ShouldContain("const double c = 0.8775825618903728 /* DCOS(0.5D0) */;");
        text.ShouldContain("/* S * S + COS(HALF) ** 2 */;");
    }

    [Fact]
    public void Translate_WhenAModulesConstantIsWorkedOutOfAnExpression_ShouldWriteTheExpressionBesideItsValue()
    {
        // Arrange
        const string Module =
            """
            module angles
              implicit none
              double precision, parameter :: half = 0.5d0
              double precision, parameter :: s = sin ( half )
            end module angles
            """;

        // Act
        var result = _translation.Translate("angles.f90", Module);
        var text = string.Concat(Directory.GetFiles(_translation.Output, "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText));

        // Assert
        result.Succeeded.ShouldBeTrue(string.Join('\n', result.Messages));
        text.ShouldContain("public const double HALF = 0.5;");
        text.ShouldContain("public const double S = 0.479425538604203 /* SIN(HALF) */;");
    }

    [Fact]
    public void Translate_WhenAConstantIsAFunctionOfOneInSinglePrecision_ShouldWriteTheExpressionBesideItsValue()
    {
        // Arrange: in single precision the sine, the cosine and the
        // tangent are rounded correctly too, and so one value on every
        // system.
        const string Single =
            """
            subroutine single ( r )
              implicit none
              real r, s, c, t
              parameter ( s = sin ( 0.5 ) )
              parameter ( c = cos ( 0.5 ) )
              parameter ( t = tan ( 0.5 ) )
              r = s + c + t
            end subroutine single
            """;

        // Act
        var result = _translation.Translate("single.f90", Single);
        var text = File.ReadAllText(Directory.GetFiles(_translation.Output, "SINGLE.g.cs", SearchOption.AllDirectories).Single());

        // Assert
        result.Succeeded.ShouldBeTrue(string.Join('\n', result.Messages));
        text.ShouldContain("const float s = 0.47942555f /* SIN(0.5) */;");
        text.ShouldContain("const float c = 0.87758255f /* COS(0.5) */;");
        text.ShouldContain("const float t = 0.5463025f /* TAN(0.5) */;");
    }
}
