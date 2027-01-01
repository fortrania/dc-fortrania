using Dracocephalum.Numerics;
using Shouldly;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// The error function as a translated program takes it. In single
/// precision a context's level of accuracy chooses between two results:
/// the routine for single precision at the first level, and the nearest
/// single-precision value at every level above. The numbers are ones
/// where the two differ, with the bits of each: the first as the
/// reference compiler's program has it on the system whose C library the
/// routine is ported from, the second worked out in quadruple precision.
/// </summary>
public unsafe class FortranSpecialFunctionsTests
{
    [Theory]
    [InlineData(ArithmeticAccuracy.Basic, -0.9F, 0x3FE60116)]
    [InlineData(ArithmeticAccuracy.Medium, -0.9F, 0x3FE60117)]
    [InlineData(ArithmeticAccuracy.Higher, -0.9F, 0x3FE60117)]
    [InlineData(ArithmeticAccuracy.Basic, 3.0F, 0x37B94EFC)]
    [InlineData(ArithmeticAccuracy.Highest, 3.0F, 0x37B94EFB)]
    public void Erfc_WhenInSinglePrecision_ShouldGiveWhatTheLevelOfAccuracyChooses(ArithmeticAccuracy level, float x, int expected)
    {
        // Arrange
        var options = new FortranContextOptions();
        options.Kernel.ArithmeticAccuracy = level;
        using var context = new FortranContext(options, FortranClock.System, FortranHeap.Native, TestFortran.CreateIO());

        // Act
        var result = Fortran.Erfc(context, x);

        // Assert
        BitConverter.SingleToInt32Bits(result).ShouldBe(expected);
    }

    [Fact]
    public void Erf_WhenInSinglePrecision_ShouldGiveTheSameAtEveryLevelWhereTheTwoResultsAgree()
    {
        // Arrange
        var strict = new FortranContextOptions();
        strict.Kernel.ArithmeticAccuracy = ArithmeticAccuracy.Basic;
        using var first = new FortranContext(strict, FortranClock.System, FortranHeap.Native, TestFortran.CreateIO());
        using var usual = new FortranContext(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, TestFortran.CreateIO());

        // Act & Assert
        BitConverter.SingleToInt32Bits(Fortran.Erf(first, 0.5F)).ShouldBe(0x3F053F7B);
        BitConverter.SingleToInt32Bits(Fortran.Erf(usual, 0.5F)).ShouldBe(0x3F053F7B);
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
