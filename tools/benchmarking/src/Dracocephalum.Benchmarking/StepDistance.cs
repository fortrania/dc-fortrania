namespace Dracocephalum.Benchmarking;

/// <summary>
/// How far one value is from another in steps of their type: how many
/// values of the type lie from the one to the other. It is the measure
/// of a result against the one correctly rounded, and wants nothing of
/// what the values are of.
/// </summary>
internal static class StepDistance
{
    /// <summary>Gives the steps from a value to another, both doubles.</summary>
    /// <param name="value">The value.</param>
    /// <param name="other">The other.</param>
    /// <returns>The steps, none where the two have the same bits or are noughts of either sign; or <see langword="null"/> where either is no number or infinite and they differ.</returns>
    public static double? GetSteps(double value, double other)
    {
        if (BitConverter.DoubleToInt64Bits(value) == BitConverter.DoubleToInt64Bits(other))
        {
            return 0;
        }

        if (!double.IsFinite(value) || !double.IsFinite(other))
        {
            return null;
        }

        return Math.Abs((double)(Order(BitConverter.DoubleToInt64Bits(value)) - (decimal)Order(BitConverter.DoubleToInt64Bits(other))));
    }

    /// <summary>Gives the steps from a value to another, both singles.</summary>
    /// <param name="value">The value.</param>
    /// <param name="other">The other.</param>
    /// <returns>The steps, or <see langword="null"/> where either is no number or infinite and they differ.</returns>
    public static double? GetSteps(float value, float other)
    {
        if (BitConverter.SingleToInt32Bits(value) == BitConverter.SingleToInt32Bits(other))
        {
            return 0;
        }

        if (!float.IsFinite(value) || !float.IsFinite(other))
        {
            return null;
        }

        return Math.Abs(Order(BitConverter.SingleToInt32Bits(value)) - Order(BitConverter.SingleToInt32Bits(other)));
    }

    // A value's bits as a whole number that rises with the value: the
    // bits of a value below nought count down from nought as it falls.
    private static long Order(long bits) => bits >= 0 ? bits : long.MinValue - bits;

    private static long Order(int bits) => bits >= 0 ? bits : (long)int.MinValue - bits;
}
