using Fortrania.Syntax;

namespace Fortrania.Analysis;

/// <content>
/// A subscript that is an array of one dimension, a vector subscript: the
/// section it makes has the elements at the places the array holds, in the
/// order it holds them, <c>A ( (/ 3, 1, 2 /) )</c>. Its dimension runs as
/// any other in a statement over arrays, over as many turns as the array
/// has elements, and the subscript at a turn is the array's element at
/// that turn, worked out as any expression of arrays is.
/// </content>
/// <remarks>
/// Such a section lies nowhere as it is read, so nothing takes it where
/// its elements lie: given to a procedure it is copied, and the language
/// has the procedure store nothing to it, so nothing is copied back.
/// </remarks>
internal sealed partial class ArrayStatementLowering
{
    // Whether a subscript is an array, and so no single place. A function
    // that gives one value of an array, SUM and its like, is a single
    // place, and so is what asks about an array.
    private bool IsVector(Expression subscript) => subscript switch
    {
        Expression.Range or Expression.NamedArgument => false,
        Expression.ArrayConstructor => true,
        Expression.Unary unary => IsVector(unary.Operand),
        Expression.Binary binary => IsVector(binary.Left) || IsVector(binary.Right),
        Expression.Parenthesized parenthesized => IsVector(parenthesized.Inner),
        Expression.Reference call when IsReduction(call) => false,
        Expression.Reference call when IsArrayFunction(call) || IsTransfer(call) => true,
        Expression.Reference call when IsIntrinsic(call.Identifier) => HasArray(call) && call.Arguments.Any(IsVector),
        _ => IsArray(subscript),
    };

    // Whether an array is written with a subscript that is an array.
    private bool HasVector(Expression expression) =>
        expression is Expression.Reference reference
        && FindSymbol(reference.Identifier) is { IsArray: true }
        && reference.Arguments.Any(IsVector);

    private static bool HasVector(ArrayOperand operand) => operand.Subscripts.Any(subscript => subscript.Vector is not null);

    // The dimension a subscript that is an array makes: it runs from one
    // to as many as the array has elements.
    private Subscript ToVectorAxis(Expression vector, Symbol of, SourceLocation at)
    {
        if (!ResolveType(ToFirstElement(vector, at), at).IsInteger())
        {
            throw at.Error($"A subscript of {of.Name} is an array of other than whole numbers.");
        }

        return new Subscript(One, CountVector(vector, of, at), null, IsAxis: true) { Vector = vector };
    }

    // How many elements a subscript that is an array has: those of the
    // first array in it, which is to be of one dimension.
    private Expression CountVector(Expression vector, Symbol of, SourceLocation at)
    {
        var found = FindArrayExpression(vector) ?? throw at.Error($"A subscript of {of.Name} is an array that has no array to take its shape from.");
        if (found is Expression.ArrayConstructor constructor)
        {
            return constructor.Items.Any(HasArray)
                ? throw at.Error($"A subscript of {of.Name} is an array constructor with an array or an implied DO among its values, where its statement cannot have it worked out before; that is not handled yet.")
                : ToNumber(constructor.Items.Count);
        }

        if (IsTransfer(found))
        {
            return found is Expression.Reference { Arguments: [_, _, var size] }
                ? size
                : throw at.Error("TRANSFER is taken with its size given, TRANSFER ( SOURCE, MOLD, SIZE ); what it gives without one is not handled yet.");
        }

        var operand = GetOperand(found, at) ?? throw at.Error($"A subscript of {of.Name} is an array whose shape is not known.");
        return operand.Subscripts.Where(subscript => subscript.IsAxis).ToList() is [var only]
            ? GetCount(only, at)
            : throw at.Error($"A subscript of {of.Name} is an array of more than one dimension, which the language does not allow.");
    }

    // The subscript such a dimension has at a turn of its loop: the value
    // the array has there. What it reads beforehand and the temporary
    // arrays it takes are the statement's.
    private Expression ToVectorElement(Expression vector, LoopAxis loop, Context context)
    {
        var inner = new Context(context.Target, [loop], context.Prelude, context.At) { IsStored = context.IsStored, Varying = context.Varying };
        var element = ToElement(vector, inner);
        context.NeedsCopy |= inner.NeedsCopy;
        context.Temporaries.AddRange(inner.Temporaries);
        return element;
    }

    // The subscripts of what gives loops their shape at a turn of them,
    // with each that is an array as the value it has at the turn.
    private List<Expression> PlaceVectors(
        ArrayOperand shaping,
        IReadOnlyList<LoopAxis> loops,
        List<Expression> subscripts,
        List<Statement> prelude,
        List<string> temporaries,
        SourceLocation at)
    {
        if (!HasVector(shaping))
        {
            return subscripts;
        }

        var context = new Context(shaping, loops, prelude, at) { IsStored = false };
        var placed = new List<Expression>();
        var axis = 0;
        for (var index = 0; index < shaping.Subscripts.Count; index++)
        {
            var subscript = shaping.Subscripts[index];
            var loop = subscript.IsAxis ? loops[axis++] : null;
            placed.Add(loop is null || subscript.Vector is null ? subscripts[index] : ToVectorElement(subscript.Vector, loop, context));
        }

        temporaries.AddRange(context.Temporaries);
        return placed;
    }

    // An array stored to through a subscript that is an array, whose
    // values the statement itself would change as it stores: the language
    // has every subscript read before anything is stored.
    private void RequireVectorsApart(ArrayOperand target, SourceLocation at)
    {
        foreach (var vector in target.Subscripts.Select(subscript => subscript.Vector).OfType<Expression>())
        {
            var names = NameWalker.NamesIn(vector).ToList();
            if (names.Contains(target.Symbol.Name) || (_equivalenced.Contains(target.Symbol.Name) && names.Exists(_equivalenced.Contains)))
            {
                throw at.Error($"{target.Symbol.Name} is stored to through a subscript that is an array and reads {target.Symbol.Name}, or what shares its storage; that is not handled yet.");
            }
        }
    }
}
