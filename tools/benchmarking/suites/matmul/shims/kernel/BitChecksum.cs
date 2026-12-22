using System.Globalization;

namespace Dracocephalum.Benchmarking.Shims.Matmul;

/// <summary>
/// Two running checksums of the bits of values, as every shim of the
/// suite takes them: the upper half of a double's bits and then the
/// lower, each times a small number modulo two to the 31st less one.
/// What the driver compares is their text.
/// </summary>
internal struct BitChecksum
{
    private const long Modulus = 2147483647;
    private long _first;
    private long _second;

    /// <summary>Takes a value's bits in.</summary>
    /// <param name="value">The value, as a double: a single is exact in one.</param>
    public void Take(double value)
    {
        var bits = BitConverter.DoubleToUInt64Bits(value);
        var upper = (long)(bits >> 32);
        var lower = (long)(bits & 0xFFFFFFFF);
        _first = (((((_first * 31) + upper) % Modulus) * 31) + lower) % Modulus;
        _second = (((((_second * 127) + upper) % Modulus) * 127) + lower) % Modulus;
    }

    /// <inheritdoc/>
    public override readonly string ToString() => string.Create(CultureInfo.InvariantCulture, $"{_first}.{_second}");
}
