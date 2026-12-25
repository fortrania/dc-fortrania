using System.Globalization;
using Fortrania.Analysis;
using Fortrania.Syntax;

namespace Fortrania.Translation;

/// <summary>
/// A named constant of a module of a summarized project, as a unit that
/// uses the module has to know it: its value is what the unit works with
/// when translating, for a kind, a bound or a sum, so it is written so as
/// to be read back to the same bits.
/// </summary>
/// <param name="Name">Its name in the module, in upper case.</param>
/// <param name="Type">Its type.</param>
/// <param name="Value">Its value: a number in the fewest digits that give it again, the real part of a complex one, <c>true</c> or <c>false</c>, or the text itself.</param>
/// <param name="Imaginary">The imaginary part of a complex value; nothing for any other.</param>
/// <param name="Length">For text, how many characters it is declared to have; nothing for any other.</param>
/// <param name="Origin">The module that declares it, where the module shows one it brought in from another; nothing for one of its own.</param>
internal sealed record ModuleConstantSummary(
    string Name,
    DataType Type,
    string Value,
    string? Imaginary,
    int? Length,
    ModuleOrigin? Origin)
{
    /// <summary>Gives a constant of a module as its project's summary writes it.</summary>
    /// <param name="constant">The constant.</param>
    /// <returns>Its summary.</returns>
    public static ModuleConstantSummary From(ModuleConstant constant)
    {
        ArgumentNullException.ThrowIfNull(constant);
        var (value, imaginary) = constant.Value switch
        {
            Constant.Integer integer => (integer.Value.ToString(CultureInfo.InvariantCulture), null),
            Constant.Integer8 integer => (integer.Value.ToString(CultureInfo.InvariantCulture), null),
            Constant.Real real => (real.Value.ToString("R", CultureInfo.InvariantCulture), null),
            Constant.DoublePrecision wide => (wide.Value.ToString("R", CultureInfo.InvariantCulture), null),
            Constant.Complex complex => (complex.RealPart.ToString("R", CultureInfo.InvariantCulture), complex.ImaginaryPart.ToString("R", CultureInfo.InvariantCulture)),
            Constant.DoubleComplex complex => (complex.RealPart.ToString("R", CultureInfo.InvariantCulture), complex.ImaginaryPart.ToString("R", CultureInfo.InvariantCulture)),
            Constant.Logical logical => (logical.Value ? "true" : "false", (string?)null),
            Constant.Character text => (text.Value, null),
            _ => throw new ArgumentOutOfRangeException(nameof(constant)),
        };

        return new ModuleConstantSummary(constant.Name, constant.Type, value, imaginary, constant.Length, constant.Origin);
    }

    /// <summary>Gives the constant as a unit that uses its module is told of it.</summary>
    /// <returns>The constant, with the value it was translated with.</returns>
    public ModuleConstant ToConstant()
    {
        static float Single(string text) => float.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
        static double Double(string text) => double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);

        Constant value = Type switch
        {
            DataType.Integer => new Constant.Integer(int.Parse(Value, NumberStyles.Integer, CultureInfo.InvariantCulture)),
            DataType.Integer8 => new Constant.Integer8(long.Parse(Value, NumberStyles.Integer, CultureInfo.InvariantCulture)),
            DataType.Real => new Constant.Real(Single(Value)),
            DataType.DoublePrecision => new Constant.DoublePrecision(Double(Value)),
            DataType.Complex => new Constant.Complex(Single(Value), Single(Imaginary ?? "0")),
            DataType.DoubleComplex => new Constant.DoubleComplex(Double(Value), Double(Imaginary ?? "0")),
            DataType.Logical => new Constant.Logical(Value == "true"),
            DataType.Character => new Constant.Character(Value),
            _ => throw new InvalidOperationException($"A constant of the type {Type} is not one a module shows."),
        };

        return new ModuleConstant(Name, value, Length) { Origin = Origin };
    }
}
