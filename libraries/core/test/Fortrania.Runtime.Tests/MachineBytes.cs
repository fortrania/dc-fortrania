using System.Text;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// Makes the bytes of a file as the machine that runs the tests lays them,
/// so that a test of a file in the machine's own order says the same on a
/// machine of either byte order, and turns them round for a file of the
/// other.
/// </summary>
internal static class MachineBytes
{
    /// <summary>Gets a value indicating whether the machine puts the most significant byte of a number first.</summary>
    public static bool IsBigEndian => !BitConverter.IsLittleEndian;

    /// <summary>Gets the order the machine puts the bytes of a number in.</summary>
    public static FortranByteOrder Machine => IsBigEndian ? FortranByteOrder.BigEndian : FortranByteOrder.LittleEndian;

    /// <summary>Gets the order the machine does not put them in.</summary>
    public static FortranByteOrder Other => IsBigEndian ? FortranByteOrder.LittleEndian : FortranByteOrder.BigEndian;

    /// <summary>Gives the bytes of each item one after another: a number in the machine's order, text as it is.</summary>
    /// <param name="items">Integers of four bytes, reals of eight, and strings of text.</param>
    /// <returns>The bytes.</returns>
    public static byte[] Of(params object[] items) =>
    [
        .. items.SelectMany(item => item switch
        {
            int number => BitConverter.GetBytes(number),
            double number => BitConverter.GetBytes(number),
            string text => Encoding.ASCII.GetBytes(text),
            _ => throw new ArgumentException($"An item of {item.GetType().Name} has no bytes here.", nameof(items)),
        }),
    ];

    /// <summary>Gives the bytes with each piece turned round, for the bytes of a file of the other order.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <param name="sizes">How many bytes each piece is, one after another, a piece of text a byte at a time.</param>
    /// <returns>The bytes turned round.</returns>
    public static byte[] Swapped(byte[] bytes, params int[] sizes)
    {
        var swapped = bytes.ToArray();
        var at = 0;
        foreach (var size in sizes)
        {
            swapped.AsSpan(at, size).Reverse();
            at += size;
        }

        if (at != bytes.Length)
        {
            throw new ArgumentException($"The pieces are {at} bytes, and there are {bytes.Length}.", nameof(sizes));
        }

        return swapped;
    }
}
