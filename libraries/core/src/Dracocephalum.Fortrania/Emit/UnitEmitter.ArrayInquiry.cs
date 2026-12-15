using Dracocephalum.Fortrania.Analysis;
using Dracocephalum.Fortrania.Syntax;

namespace Dracocephalum.Fortrania.Emit;

/// <content>
/// Writes what is asked of an array whole: whether an allocatable array is
/// allocated, and its bounds and size, which are worked out from the
/// bounds the unit has for it, as the place of an element is. Nothing of
/// the array is read.
/// </content>
internal sealed partial class UnitEmitter
{
    private Code Inquiry(Expression.Reference reference)
    {
        var name = reference.Identifier;
        var at = new SourceLocation(_line, null);
        var (array, dimension) = ArrayInquiry.GetArguments(reference, at);
        var symbol = ArrayInquiry.FindArray(_table, array, name, at);

        // An allocatable array has the address of its elements exactly
        // while it is allocated.
        if (name == "ALLOCATED")
        {
            return new Code(new TreeExpression.Binary(TreeExpression.Operation.NotEqual, new TreeExpression.Local(Local(symbol)), new TreeExpression.Null()), DataType.Logical);
        }

        Func<int, TreeExpression> ask = name switch
        {
            "SIZE" => index => GetExtentNode(symbol, index),
            "LBOUND" => index => GetLowerBoundNode(symbol, index),
            _ => index => GetUpperBoundNode(symbol, index),
        };
        var rank = symbol.Dimensions.Count;
        if (dimension is null)
        {
            var extents = Enumerable.Range(0, rank).Select(ask).ToList();
            return new Code(
                extents.All(extent => extent is TreeExpression.Integer)
                    ? new TreeExpression.Integer(extents.Aggregate(1L, (product, extent) => product * ((TreeExpression.Integer)extent).Value))
                    : new TreeExpression.Product(extents),
                DataType.Integer);
        }

        var isSizeAssumed = symbol.Dimensions[^1].Upper is null;
        if (Known(dimension) is { } known)
        {
            if (known < 1 || known > rank)
            {
                throw at.Error($"{name} is asked of dimension {known} of {symbol.Name}, which has {rank}.");
            }

            return name != "LBOUND" && known == rank && isSizeAssumed
                ? throw at.Error($"{name} is asked of the last dimension of {symbol.Name}, which is *, and the language gives it no upper bound.")
                : new Code(ask(known - 1), DataType.Integer);
        }

        // A dimension known only as the program runs chooses among them.
        // The last dimension of an array whose size is assumed has no
        // upper bound, and the language has it not asked for.
        var asked = Value(dimension).Node;
        var answers = name != "LBOUND" && isSizeAssumed ? rank - 1 : rank;
        var chosen = ask(answers - 1);
        for (var index = answers - 2; index >= 0; index--)
        {
            chosen = new TreeExpression.Conditional(new TreeExpression.Binary(TreeExpression.Operation.Equal, asked, new TreeExpression.Integer(index + 1)), ask(index), chosen);
        }

        return new Code(new TreeExpression.Grouped(chosen), DataType.Integer);
    }

    // How many elements lie along a dimension: none where its upper bound
    // is below its lower. An allocatable array's bounds were read back
    // from its record, which never has them so.
    private TreeExpression GetExtentNode(Symbol array, int index)
    {
        var bound = array.Dimensions[index];
        if (KnownBounds(bound) is { } known)
        {
            return new TreeExpression.Integer(Math.Max(0, (long)known.Upper - known.Lower + 1));
        }

        if (bound.Lower is null)
        {
            var upperNode = Value(bound.Upper!).Node;
            return array.IsAllocatable ? upperNode : Called("Math.Max", DataType.Integer, new TreeExpression.Integer(0), upperNode).Node;
        }

        var count = new TreeExpression.Binary(
            TreeExpression.Operation.Add,
            new TreeExpression.Binary(TreeExpression.Operation.Subtract, Value(bound.Upper!).Node, Value(bound.Lower).Node),
            new TreeExpression.Integer(1));
        return array.IsAllocatable ? new TreeExpression.Grouped(count) : Called("Math.Max", DataType.Integer, new TreeExpression.Integer(0), count).Node;
    }

    // The lower bound, which the language has be one along a dimension
    // that has no elements.
    private TreeExpression GetLowerBoundNode(Symbol array, int index)
    {
        var bound = array.Dimensions[index];
        if (bound.Lower is null)
        {
            return new TreeExpression.Integer(1);
        }

        if (KnownBounds(bound) is { } known)
        {
            return new TreeExpression.Integer(known.Upper >= known.Lower ? known.Lower : 1);
        }

        var lowerNode = Value(bound.Lower).Node;
        return array.IsAllocatable ? lowerNode : WhenNotEmpty(bound, lowerNode, 1);
    }

    // The upper bound, which the language has be nought along a dimension
    // that has no elements.
    private TreeExpression GetUpperBoundNode(Symbol array, int index)
    {
        var bound = array.Dimensions[index];
        if (KnownBounds(bound) is { } known)
        {
            return new TreeExpression.Integer(known.Upper >= known.Lower ? known.Upper : 0);
        }

        var upperNode = Value(bound.Upper!).Node;
        return array.IsAllocatable
            ? upperNode
            : bound.Lower is null
                ? Called("Math.Max", DataType.Integer, new TreeExpression.Integer(0), upperNode).Node
                : WhenNotEmpty(bound, upperNode, 0);
    }

    // A bound where its dimension has elements, and a number where not.
    private TreeExpression.Grouped WhenNotEmpty(DimensionBound bound, TreeExpression node, int otherwise) =>
        new(new TreeExpression.Conditional(
            new TreeExpression.Binary(TreeExpression.Operation.GreaterOrEqual, Value(bound.Upper!).Node, Value(bound.Lower!).Node),
            node,
            new TreeExpression.Integer(otherwise)));

    // Both bounds of a dimension, where both are known when translating.
    private (int Lower, int Upper)? KnownBounds(DimensionBound bound) =>
        (bound.Lower is null ? 1 : Known(bound.Lower), bound.Upper is null ? null : Known(bound.Upper)) is ({ } lower, { } upper) ? (lower, upper) : null;
}
