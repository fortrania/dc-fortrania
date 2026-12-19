using Shouldly;

namespace Fortrania.Runtime.Tests;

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
    [InlineData(nameof(FusedArithmeticAccuracy.Normal), 16, "P128.k256.c8")]
    [InlineData(nameof(FusedArithmeticAccuracy.Normal), 100_000, "P128.k256.c8")]
    [InlineData(nameof(FusedArithmeticAccuracy.High), 16, "P8.k256.c8")]
    [InlineData(nameof(FusedArithmeticAccuracy.High), 64, "P8.k256.c8")]
    [InlineData(nameof(FusedArithmeticAccuracy.High), 65, "T16-64.k256.c8")]
    [InlineData(nameof(FusedArithmeticAccuracy.High), 100_000, "T16-64.k256.c8")]
    [InlineData(nameof(FusedArithmeticAccuracy.Higher), 16, "C8.k256.c8")]
    [InlineData(nameof(FusedArithmeticAccuracy.Higher), 100_000, "C8.k256.c8")]
    [InlineData(nameof(FusedArithmeticAccuracy.Highest), 16, "D2")]
    [InlineData(nameof(FusedArithmeticAccuracy.Highest), 100_000, "D2")]
    public void Choose_WhenGivenALevelAndALength_ShouldGiveItsOrder(string accuracy, int length, string code)
    {
        // Act
        var order = SummationOrder.Choose(Enum.Parse<FusedArithmeticAccuracy>(accuracy), length);

        // Assert
        order.ToString().ShouldBe(code);
    }

    [Fact]
    public void Choose_WhenTheLevelIsNone_ShouldThrow()
    {
        // Act & Assert
        Should.Throw<ArgumentOutOfRangeException>(() => SummationOrder.Choose((FusedArithmeticAccuracy)7, 100));
    }

    [Fact]
    public void FusedArithmeticAccuracy_WhenCompared_ShouldRunFromNormalToHighestWithTheDefaultAtZero()
    {
        // Act & Assert: the numbers keep the order, and a value nobody set is the default.
        default(FusedArithmeticAccuracy).ShouldBe(FusedArithmeticAccuracy.Higher);
        (FusedArithmeticAccuracy.Normal < FusedArithmeticAccuracy.High).ShouldBeTrue();
        (FusedArithmeticAccuracy.High < FusedArithmeticAccuracy.Higher).ShouldBeTrue();
        (FusedArithmeticAccuracy.Higher < FusedArithmeticAccuracy.Highest).ShouldBeTrue();
    }
}
