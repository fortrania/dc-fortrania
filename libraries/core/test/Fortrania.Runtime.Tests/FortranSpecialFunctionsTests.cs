using Dracocephalum.Numerics;
using Shouldly;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// The special functions as a translated program takes them: each is
/// the numerics library's, rounded correctly in both precisions, and
/// takes no context. The numbers of the error function in single
/// precision are ones where a C library in long use gives the neighbour
/// of the nearest: what is held is the nearest, worked out in quadruple
/// precision.
/// </summary>
public unsafe class FortranSpecialFunctionsTests
{
    [Theory]
    [InlineData(-0.9F, 0x3FE60117)]
    [InlineData(3.0F, 0x37B94EFB)]
    public void Erfc_WhenInSinglePrecision_ShouldGiveTheNearestNumber(float x, int expected)
    {
        // Act
        var result = Fortran.Erfc(x);

        // Assert
        BitConverter.SingleToInt32Bits(result).ShouldBe(expected);
    }

    [Fact]
    public void Erf_WhenInSinglePrecision_ShouldGiveTheNearestNumber()
    {
        // Act & Assert
        BitConverter.SingleToInt32Bits(Fortran.Erf(0.5F)).ShouldBe(0x3F053F7B);
    }

    [Fact]
    public void ErfAndErfc_WhenInDoublePrecision_ShouldGiveTheRoutinesOfTheLibrary()
    {
        // Act & Assert
        BitConverter.DoubleToInt64Bits(Fortran.Erf(1.3)).ShouldBe(0x3FEDE364A1372D3A);
        BitConverter.DoubleToInt64Bits(Fortran.Erfc(1.3)).ShouldBe(0x3FB0E4DAF646962E);
    }

    [Fact]
    public void Gamma_WhenInEitherPrecision_ShouldGiveTheNumberRoundedCorrectly()
    {
        // Act & Assert: the square root of pi, as each precision holds it
        // nearest, and the product of the whole numbers up to four.
        BitConverter.DoubleToInt64Bits(Fortran.Gamma(0.5)).ShouldBe(0x3FFC5BF891B4EF6B);
        BitConverter.SingleToInt32Bits(Fortran.Gamma(0.5F)).ShouldBe(0x3FE2DFC5);
        Fortran.Gamma(5.0).ShouldBe(24.0);
        Fortran.Gamma(5.0F).ShouldBe(24.0F);
    }
}
