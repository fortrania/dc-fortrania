using System.Numerics;

namespace Dracocephalum.Benchmarking.Shims.MatmulReferee;

/// <summary>
/// A sum of products of doubles with nothing rounded: every double is a
/// whole number times a power of two, so a product of two is, and the
/// sum is kept as one whole number of as many digits as it needs, times
/// the smallest power any product can have. Rounding it once at the end
/// gives the value every other way of working the sum out is set
/// against.
/// </summary>
internal struct ExactSum
{
    // The smallest power of two a product of two doubles is a whole
    // number of: twice that of the smallest double.
    private const int LeastExponent = 2 * -1074;
    private BigInteger _sum;

    /// <summary>Adds the product of two values, exactly.</summary>
    /// <param name="left">A value, which is a number.</param>
    /// <param name="right">Another.</param>
    public void AddProduct(double left, double right)
    {
        var (first, firstExponent) = Split(left);
        var (second, secondExponent) = Split(right);
        if (first == 0 || second == 0)
        {
            return;
        }

        _sum += (new BigInteger(first) * second) << (firstExponent + secondExponent - LeastExponent);
    }

    /// <summary>Gives the sum rounded once to the double nearest it, a tie to the one whose last bit is nought.</summary>
    /// <returns>The double, an infinity where the sum is past the largest.</returns>
    public readonly double ToDouble() => Round(53, -1074, 1023);

    /// <summary>Gives the sum rounded once to the single nearest it, as a double.</summary>
    /// <returns>The single's value, an infinity where the sum is past the largest single.</returns>
    public readonly double ToSingle() => Round(24, -149, 127);

    // A double as a whole number times a power of two.
    private static (long Mantissa, int Exponent) Split(double value)
    {
        var bits = BitConverter.DoubleToInt64Bits(value);
        var fraction = bits & 0xFFFFFFFFFFFFF;
        var exponent = (int)((bits >> 52) & 0x7FF);
        var mantissa = exponent == 0 ? fraction : fraction | (1L << 52);
        return (bits < 0 ? -mantissa : mantissa, Math.Max(exponent, 1) - 1075);
    }

    // The sum rounded to a type of so many bits, whose smallest value is
    // two to the least power and whose largest has the greatest.
    private readonly double Round(int bits, int leastPower, int greatestPower)
    {
        if (_sum.IsZero)
        {
            return 0;
        }

        var size = BigInteger.Abs(_sum);
        var length = (int)size.GetBitLength();

        // The power of two of the last bit kept: the one that leaves so
        // many bits, and never below the type's smallest value.
        var last = Math.Max(LeastExponent + length - bits, leastPower);
        var shift = last - LeastExponent;
        BigInteger kept;
        if (shift <= 0)
        {
            kept = size << -shift;
        }
        else
        {
            kept = size >> shift;
            var rest = size - (kept << shift);
            var half = BigInteger.One << (shift - 1);
            if (rest > half || (rest == half && !kept.IsEven))
            {
                kept += 1;
            }
        }

        // Rounding up may have made a bit more, which is the next power.
        var value = Math.ScaleB((double)kept, last);
        if (kept.GetBitLength() + last - 1 > greatestPower)
        {
            value = double.PositiveInfinity;
        }

        return _sum.Sign < 0 ? -value : value;
    }
}
