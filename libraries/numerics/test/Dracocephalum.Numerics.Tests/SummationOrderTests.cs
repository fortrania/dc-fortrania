using Dracocephalum.Numerics.Kernels;
using Shouldly;

namespace Dracocephalum.Numerics.Tests;

/// <summary>
/// The order of a sum as a value: its code written and read back, what is
/// no code, and the order each level takes a sum of a given length in.
/// </summary>
public class SummationOrderTests
{
    [Theory]
    [InlineData(nameof(SummationKind.Parts), 128, 0, 256, 8, "P128.k256.c8")]
    [InlineData(nameof(SummationKind.Parts), 256, 0, 256, 0, "P256.k256")]
    [InlineData(nameof(SummationKind.Parts), 8, 0, 0, 0, "P8")]
    [InlineData(nameof(SummationKind.Tiers), 16, 64, 256, 8, "T16-64.k256.c8")]
    [InlineData(nameof(SummationKind.Cascade), 8, 0, 256, 8, "C8.k256.c8")]
    [InlineData(nameof(SummationKind.Cascade), 8, 0, 0, 4, "C8.c4")]
    [InlineData(nameof(SummationKind.Compensated), 0, 0, 0, 0, "D2")]
    [InlineData(nameof(SummationKind.Stripes), 8, 0, 0, 0, "S8")]
    [InlineData(nameof(SummationKind.Stripes), 16, 0, 64, 0, "S16.k64")]
    public void ToString_WhenParsedBack_ShouldGiveTheSameOrder(string kind, int part, int group, int depth, int compensated, string code)
    {
        // Arrange: the kind by its name, the type being the runtime's own.
        var sut = new SummationOrder(Enum.Parse<SummationKind>(kind), part, group, depth, compensated);

        // Act
        var written = sut.ToString();
        var read = SummationOrder.Parse(written);

        // Assert
        written.ShouldBe(code);
        read.ShouldBe(sut);
    }

    [Fact]
    public void ToString_WhenNobodySetTheOrder_ShouldBeOneSumFromEndToEnd()
    {
        // Act
        var written = default(SummationOrder).ToString();

        // Assert
        written.ShouldBe("P0");
        SummationOrder.Parse(written).ShouldBe(default);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(".k256")]
    [InlineData("X8")]
    [InlineData("p128")]
    [InlineData("P")]
    [InlineData("P-8")]
    [InlineData("P+8")]
    [InlineData("P 8")]
    [InlineData("C0")]
    [InlineData("S0")]
    [InlineData("S1")]
    [InlineData("S6")]
    [InlineData("T16")]
    [InlineData("T16-16")]
    [InlineData("T16-40")]
    [InlineData("T64-16")]
    [InlineData("T0-64")]
    [InlineData("D3")]
    [InlineData("D2.k256")]
    [InlineData("P128.k0")]
    [InlineData("P128.c0")]
    [InlineData("P128.c8.k256")]
    [InlineData("P128.k256.k128")]
    [InlineData("P128.k256.c8.c8")]
    [InlineData("P128.x4")]
    [InlineData("P128.")]
    public void TryParse_WhenTheTextIsNoCode_ShouldRefuse(string? text)
    {
        // Act
        var parsed = SummationOrder.TryParse(text, out var order);

        // Assert
        parsed.ShouldBeFalse();
        order.ShouldBe(default);
    }

    [Fact]
    public void Parse_WhenTheTextIsNoCode_ShouldThrowNamingIt()
    {
        // Act & Assert
        Should.Throw<FormatException>(() => SummationOrder.Parse("X8")).Message.ShouldContain("X8");
    }

    [Theory]
    [InlineData(nameof(ArithmeticAccuracy.Medium), 16, "P128.k256.c8")]
    [InlineData(nameof(ArithmeticAccuracy.Medium), 100_000, "P128.k256.c8")]
    [InlineData(nameof(ArithmeticAccuracy.High), 16, "P8.k256.c8")]
    [InlineData(nameof(ArithmeticAccuracy.High), 64, "P8.k256.c8")]
    [InlineData(nameof(ArithmeticAccuracy.High), 65, "T16-64.k256.c8")]
    [InlineData(nameof(ArithmeticAccuracy.High), 100_000, "T16-64.k256.c8")]
    [InlineData(nameof(ArithmeticAccuracy.Higher), 16, "C8.k256.c8")]
    [InlineData(nameof(ArithmeticAccuracy.Higher), 100_000, "C8.k256.c8")]
    [InlineData(nameof(ArithmeticAccuracy.Highest), 16, "D2")]
    [InlineData(nameof(ArithmeticAccuracy.Highest), 100_000, "D2")]
    public void Choose_WhenGivenALevelAndALength_ShouldGiveItsOrder(string accuracy, int length, string code)
    {
        // Act
        var order = SummationOrder.Choose(Enum.Parse<ArithmeticAccuracy>(accuracy), length);

        // Assert
        order.ToString().ShouldBe(code);
    }

    [Theory]
    [InlineData(nameof(ArithmeticAccuracy.Medium), 128, 1, 8, "S8")]
    [InlineData(nameof(ArithmeticAccuracy.Medium), 129, 1, 8, "P128.k256.c8")]
    [InlineData(nameof(ArithmeticAccuracy.High), 1, 1, 64, "S8")]
    [InlineData(nameof(ArithmeticAccuracy.Higher), 3, 1, 128, "S8")]
    [InlineData(nameof(ArithmeticAccuracy.Highest), 3, 1, 64, "D2")]
    [InlineData(nameof(ArithmeticAccuracy.Medium), 3, 1, 7, "P128.k256.c8")]
    [InlineData(nameof(ArithmeticAccuracy.Medium), 4, 1, 8, "S8")]
    [InlineData(nameof(ArithmeticAccuracy.Medium), 3, 1, 15, "P128.k256.c8")]
    [InlineData(nameof(ArithmeticAccuracy.Medium), 3, 1, 16, "S8")]
    [InlineData(nameof(ArithmeticAccuracy.High), 1, 5, 15, "P8.k256.c8")]
    [InlineData(nameof(ArithmeticAccuracy.High), 1, 5, 16, "S8")]
    [InlineData(nameof(ArithmeticAccuracy.Higher), 1, 1, 23, "C8.k256.c8")]
    [InlineData(nameof(ArithmeticAccuracy.Higher), 1, 1, 24, "S8")]
    [InlineData(nameof(ArithmeticAccuracy.Higher), 3, 1, 129, "C8.k256.c8")]
    [InlineData(nameof(ArithmeticAccuracy.Medium), 3, 2, 64, "P128.k256.c8")]
    [InlineData(nameof(ArithmeticAccuracy.High), 1, 5, 64, "S8")]
    [InlineData(nameof(ArithmeticAccuracy.Medium), 1, 4100, 128, "S8")]
    [InlineData(nameof(ArithmeticAccuracy.Higher), 1, 5, 129, "C8.k256.c8")]
    [InlineData(nameof(ArithmeticAccuracy.Highest), 1, 5, 64, "D2")]
    [InlineData(nameof(ArithmeticAccuracy.High), 2, 5, 64, "P8.k256.c8")]
    [InlineData(nameof(ArithmeticAccuracy.Medium), 1, 0, 64, "P128.k256.c8")]
    [InlineData(nameof(ArithmeticAccuracy.Higher), 0, 1, 64, "C8.k256.c8")]
    public void Choose_WhenGivenALevelAndAShape_ShouldTakeAProductOfOneColumnOrOneRowInLanesWhereItsSumsAreShort(string accuracy, int rows, int columns, int length, string code)
    {
        // Act
        var order = SummationOrder.Choose(Enum.Parse<ArithmeticAccuracy>(accuracy), rows, columns, length);

        // Assert
        order.ToString().ShouldBe(code);
    }

    [Fact]
    public void Choose_WhenTheLevelIsNone_ShouldThrow()
    {
        // Act & Assert
        Should.Throw<ArgumentOutOfRangeException>(() => SummationOrder.Choose((ArithmeticAccuracy)7, 100));
    }

    [Fact]
    public void ArithmeticAccuracy_ShouldKeepItsNumbersWhichRunFromBasicToHighestWithOneFreeAfterTheFirst()
    {
        // Act & Assert: a program compiled against a level holds its
        // number, so each is what it was given and stays so; they keep
        // the order, and the one between the first two is no level.
        Enum.GetValues<ArithmeticAccuracy>().Select(level => (level.ToString(), (int)level))
            .ShouldBe([("Basic", 0), ("Medium", 2), ("High", 3), ("Higher", 4), ("Highest", 5)]);
        Enum.IsDefined((ArithmeticAccuracy)1).ShouldBeFalse();
    }

    [Theory]
    [InlineData(nameof(ArithmeticAccuracy.Basic))]
    [InlineData("1")]
    [InlineData("99")]
    public void Choose_WhenTheLevelNamesNoOrder_ShouldRefuseIt(string level)
    {
        // Act & Assert: the first level is the plain loop's, planned apart, and has no order here.
        Should.Throw<ArgumentOutOfRangeException>(() => SummationOrder.Choose(Enum.Parse<ArithmeticAccuracy>(level), 100)).ParamName.ShouldBe("accuracy");
    }
}
