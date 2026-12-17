using System.Globalization;
using Fortrania.Analysis;
using Fortrania.Syntax;

namespace Fortrania.Emit;

/// <content>
/// Writes the named constants that are arrays. Their elements are the
/// assembly's, as a character constant's bytes are, and a method that
/// names one takes their address once and reads them there as it reads
/// any array: text among the library's other character constants, and
/// numbers as a span the class gives from the image. Nothing is made when
/// a unit is first called, and nothing is kept for an instance.
/// </content>
internal sealed partial class UnitEmitter
{
    // The properties of the unit's constant arrays of numbers, each
    // written once however many of its methods name it.
    private readonly Dictionary<string, TreeConstantArray> _constantArrays = new(StringComparer.Ordinal);

    // The name the class holds a constant array by: no FORTRAN name starts
    // with an underscore or has a word in lower case, so it meets none of
    // the unit's procedures, and the unit's own name keeps two units'
    // constants of one name apart.
    private string GetConstantArrayName(Symbol array) => $"_{array.Name}_of_{MemberStem}";

    // Where a method finds the elements of a constant array: the address
    // of its first.
    private TreeExpression GetConstantArrayAddress(Symbol array)
    {
        var elements = _evaluator.GetElements(array);
        var name = GetConstantArrayName(array);
        var type = array.Type!.Type;
        var bounds = GetConstantBounds(array);
        var heading = $"{array.Name}({string.Join(",", bounds.Select(DescribeBound))}) of {UnitName}, "
            + (elements.Count == 1 ? "1 element" : string.Create(CultureInfo.InvariantCulture, $"{elements.Count} elements"));

        if (type == DataType.Character)
        {
            var values = elements.Select(element => ((Constant.Character)element).Value).ToList();
            var length = values.Count == 0 ? 0 : values[0].Length;
            heading += string.Create(CultureInfo.InvariantCulture, $" of {length} character{(length == 1 ? string.Empty : "s")}:");
            var described = new TextConstantArray(name, [heading, .. DescribeElements(bounds, values.Select(value => value.ToStringLiteral()))]);
            return new TreeExpression.Call(Runtime("AddrOf"), [new TreeExpression.Utf8(string.Concat(values), array.Name) { Array = described }]);
        }

        var isComplex = type is DataType.Complex or DataType.DoubleComplex;
        if (!_constantArrays.ContainsKey(name))
        {
            var numbers = elements.SelectMany(ToStoredNumbers).Select(number => (TreeExpression)new TreeExpression.Number(number)).ToList();
            var column = bounds.Count > 1 && elements.Count > 0 ? (bounds[0].Upper - bounds[0].Lower + 1) * (isComplex ? 2 : 1) : 0;
            heading += (isComplex ? ", each its real part and then its imaginary" : string.Empty)
                + (column > 0 ? ", a column to a line" : string.Empty)
                + ".";
            _constantArrays[name] = new TreeConstantArray(GetSpanType(type), name, numbers, column, [heading]);
        }

        TreeExpression address = new TreeExpression.Call(Runtime("AddrOf"), [new TreeExpression.Local(name)]);
        return isComplex ? new TreeExpression.Converted(type.ToCSharpStorageType() + "*", address) : address;
    }

    // What a span holds for an element of each type: a complex element is
    // two numbers, and a logical is the integer it is stored as.
    private static string GetSpanType(DataType type) => type switch
    {
        DataType.Integer or DataType.Logical => "int",
        DataType.Real or DataType.Complex => "float",
        _ => "double",
    };

    private static IEnumerable<Constant> ToStoredNumbers(Constant element) => element switch
    {
        Constant.Complex complex => [new Constant.Real(complex.RealPart), new Constant.Real(complex.ImaginaryPart)],
        Constant.DoubleComplex complex => [new Constant.DoublePrecision(complex.RealPart), new Constant.DoublePrecision(complex.ImaginaryPart)],
        Constant.Logical logical => [new Constant.Integer(logical.Value ? 1 : 0)],
        _ => [element],
    };

    // The bounds of each dimension, which the evaluation of the elements
    // has already found to be constant integers.
    private List<(int Lower, int Upper)> GetConstantBounds(Symbol array) =>
        [.. array.Dimensions.Select(bound => (bound.Lower is { } lower ? GetConstantInteger(lower, array) : 1, GetConstantInteger(bound.Upper!, array)))];

    private int GetConstantInteger(Expression bound, Symbol array) =>
        ((Constant.Integer)_evaluator.TryEvaluate(bound, array.Line, array.IncludeFile)!).Value;

    private static string DescribeBound((int Lower, int Upper) bound) =>
        bound.Lower == 1
            ? bound.Upper.ToString(CultureInfo.InvariantCulture)
            : string.Create(CultureInfo.InvariantCulture, $"{bound.Lower}:{bound.Upper}");

    // Each element on a line of its own, after its subscripts, the first
    // varying fastest as the elements lie in memory.
    private static IEnumerable<string> DescribeElements(List<(int Lower, int Upper)> bounds, IEnumerable<string> values)
    {
        var position = bounds.Select(bound => bound.Lower).ToArray();
        var lines = new List<(string Subscripts, string Value)>();
        foreach (var value in values)
        {
            lines.Add(($"({string.Join(",", position.Select(subscript => subscript.ToString(CultureInfo.InvariantCulture)))})", value));
            for (var index = 0; index < position.Length && ++position[index] > bounds[index].Upper; index++)
            {
                position[index] = bounds[index].Lower;
            }
        }

        var width = lines.Count == 0 ? 0 : lines.Max(line => line.Subscripts.Length);
        return lines.Select(line => $"  {line.Subscripts.PadLeft(width)} {line.Value}");
    }
}
