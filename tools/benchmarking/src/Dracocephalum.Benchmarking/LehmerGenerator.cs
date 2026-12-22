namespace Dracocephalum.Benchmarking;

/// <summary>
/// The generator a set names <c>lehmer</c>: 48,271 times the last value
/// modulo two to the 31st less one. No product of it leaves 64 bits, so
/// every language a shim is written in works it out alike.
/// </summary>
/// <remarks>
/// It is the driver's, so that there is one of it for whatever is
/// written in C#: a shim, which refers to the driver for it, and what the
/// driver itself makes of a case's data. A shim in another language has
/// its own, and the checksum of its data says whether it is the same.
/// </remarks>
public struct LehmerGenerator
{
    private const long Modulus = 2147483647;
    private const long Multiplier = 48271;
    private long _state;

    /// <summary>Initializes a new instance of the <see cref="LehmerGenerator"/> struct.</summary>
    /// <param name="seed">What it starts from, brought inside its range.</param>
    public LehmerGenerator(long seed)
    {
        _state = Math.Abs(seed) % Modulus;
        if (_state == 0)
        {
            _state = 1;
        }
    }

    /// <summary>Gives the next value of a case's data.</summary>
    /// <param name="isWide">Whether the value is times a power of two from the minus 20th to the 20th, the kind <c>wide</c>; between a half below zero and a half above otherwise.</param>
    /// <returns>The value, as a double whatever the case's type.</returns>
    public double Draw(bool isWide)
    {
        _state = (Multiplier * _state) % Modulus;
        var value = (_state / 2147483647.0) - 0.5;
        if (isWide)
        {
            _state = (Multiplier * _state) % Modulus;
            value = Math.ScaleB(value, (int)(_state % 41) - 20);
        }

        return value;
    }
}
