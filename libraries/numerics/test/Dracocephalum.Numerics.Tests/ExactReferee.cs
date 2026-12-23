using System.Numerics;
using Dracocephalum.Numerics.Kernels;

namespace Dracocephalum.Numerics.Tests;

/// <summary>
/// Sums of products worked out exactly, in whole numbers of any size, and
/// how far a computed sum lies from one: the referee that kinds of
/// arithmetic are judged by, since neither is the exact result.
/// </summary>
/// <remarks>
/// Every finite double is a whole number times a power of two no smaller
/// than 2^-1074, so every product of two is a whole number times 2^-2148,
/// and so is their sum: <see cref="BigInteger"/> holds it with no
/// rounding at all. Values of single precision are doubles exactly. The
/// values given are finite.
/// </remarks>
internal static class ExactReferee
{
    // The power of two every product is a whole number of.
    private const int Scale = 2148;

    /// <summary>Gives how far a computed sum of products lies from the exact sum, against the sum of the products' sizes.</summary>
    /// <param name="left">The first factor of each product.</param>
    /// <param name="right">The second factor of each product.</param>
    /// <param name="computed">The sum as computed.</param>
    /// <returns>
    /// The error over the sum of the absolute values of the products, the
    /// measure a dot product's error is bounded by; zero where every
    /// product is zero and so is what was computed.
    /// </returns>
    public static double GetRelativeError(ReadOnlySpan<double> left, ReadOnlySpan<double> right, double computed)
    {
        var exact = BigInteger.Zero;
        var size = BigInteger.Zero;
        for (var index = 0; index < left.Length; index++)
        {
            var product = ToWhole(left[index], Scale / 2) * ToWhole(right[index], Scale / 2);
            exact += product;
            size += BigInteger.Abs(product);
        }

        var error = BigInteger.Abs(ToWhole(computed, Scale) - exact);
        if (error.IsZero)
        {
            return 0;
        }

        return size.IsZero ? double.PositiveInfinity : Math.Exp(BigInteger.Log(error) - BigInteger.Log(size));
    }

    // The value as a whole number of 2^-power, exactly.
    private static BigInteger ToWhole(double value, int power)
    {
        var bits = BitConverter.DoubleToInt64Bits(value);
        var negative = bits < 0;
        var exponent = (int)((bits >> 52) & 0x7FF);
        var mantissa = bits & 0xF_FFFF_FFFF_FFFFL;
        if (exponent == 0)
        {
            exponent = 1;
        }
        else
        {
            mantissa |= 1L << 52;
        }

        // The value is mantissa * 2^(exponent - 1075).
        var whole = new BigInteger(mantissa) << (exponent - 1075 + power);
        return negative ? -whole : whole;
    }
}
