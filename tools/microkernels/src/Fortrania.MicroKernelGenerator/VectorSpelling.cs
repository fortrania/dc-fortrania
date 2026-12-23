using System.Globalization;
using Dracocephalum.Numerics.Kernels;

namespace Fortrania.MicroKernelGenerator;

/// <summary>
/// How one kind of vector is spelled in a micro-kernel: its type, its load,
/// and what makes one of a single value. The platform's vectors of every
/// width have the same members, so a kind differs from another by the
/// number in its names alone.
/// </summary>
/// <param name="Type">The vector's type, of elements <c>T</c>.</param>
/// <param name="Load">The method that reads one from an address.</param>
/// <param name="Create">The method that makes one of a single value in every element.</param>
internal readonly record struct VectorSpelling(string Type, string Load, string Create)
{
    /// <summary>Gives the spelling of a kind of vector.</summary>
    /// <param name="vectors">The kind, whose value is the number of its bits.</param>
    /// <returns>The spelling.</returns>
    internal static VectorSpelling Of(MicroKernelShape.VectorKind vectors)
    {
        if (vectors == MicroKernelShape.VectorKind.None)
        {
            throw new ArgumentOutOfRangeException(nameof(vectors), vectors, "A micro-kernel works in vectors.");
        }

        var name = "Vector" + ((int)vectors).ToString(CultureInfo.InvariantCulture);
        return new(name + "<T>", name + ".Load", name + ".Create");
    }
}
