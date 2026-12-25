using Fortrania.Syntax;

namespace Fortrania.Analysis;

/// <summary>What analysis asks of a type.</summary>
internal static class DataTypeExtensions
{
    /// <summary>Says whether values of the type are numbers, which convert among themselves on assignment.</summary>
    public static bool IsNumeric(this DataType type) =>
        type is DataType.Integer or DataType.Integer8 or DataType.Real or DataType.DoublePrecision or DataType.Complex or DataType.DoubleComplex;

    /// <summary>Says whether values of the type are complex, of either precision.</summary>
    /// <summary>Tells whether a type is a whole number, of either size.</summary>
    public static bool IsInteger(this DataType type) => type is DataType.Integer or DataType.Integer8;

    public static bool IsComplex(this DataType type) => type is DataType.Complex or DataType.DoubleComplex;
}
