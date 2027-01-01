using Fortrania.Analysis;
using Fortrania.Syntax;
using Shouldly;

namespace Fortrania.Tests.Analysis;

public class ExpressionSourceTests
{
    [Theory]
    [InlineData("SIN ( HALF )", "SIN(HALF)")]
    [InlineData("S*S+COS(HALF)**2", "S * S + COS(HALF) ** 2")]
    [InlineData("-( A + 1.5D0 ) / MAX ( B, 2.0D0 )", "-(A + 1.5D0) / MAX(B, 2.0D0)")]
    [InlineData("N .GT. 2 .AND. .NOT. FLAG", "N .GT. 2 .AND. .NOT. FLAG")]
    [InlineData("'AB' // 'C'", "'AB' // 'C'")]
    [InlineData("( 1.0, -2.0 )", "(1.0, -2.0)")]
    public void Of_WhenGivenAnExpression_ShouldWriteItAsAProgramMight(string written, string expected)
    {
        // Arrange
        var expression = Parse(written);

        // Act
        var text = ExpressionSource.Of(expression);

        // Assert
        text.ShouldBe(expected);
    }

    [Theory]
    [InlineData("0.5D0", true)]
    [InlineData("-2", true)]
    [InlineData("( 1.0, -2.0 )", true)]
    [InlineData("( 4 )", true)]
    [InlineData("'TEXT'", true)]
    [InlineData("HALF", false)]
    [InlineData("2 * 3", false)]
    [InlineData("SIN ( 0.5D0 )", false)]
    [InlineData("-HALF", false)]
    public void IsWrittenOutright_WhenGivenAnExpression_ShouldTellALiteralFromWhatIsWorkedOut(string written, bool expected)
    {
        // Arrange
        var expression = Parse(written);

        // Act
        var isOutright = ExpressionSource.IsWrittenOutright(expression);

        // Assert
        isOutright.ShouldBe(expected);
    }

    // The expression a PARAMETER statement gives a name, whatever its
    // type: only how it is written is looked at.
    private static Expression Parse(string written)
    {
        using var reader = new StringReader($"      SUBROUTINE HOST\n      PARAMETER ( X = {written} )\n      END");
        var unit = SourceParser.Parse(FixedFormReader.Read(reader)).Units.ShouldHaveSingleItem();
        return SymbolTableBuilder.Build(unit, _ => null).Find("X").ShouldNotBeNull().ConstantValue.ShouldNotBeNull();
    }
}
