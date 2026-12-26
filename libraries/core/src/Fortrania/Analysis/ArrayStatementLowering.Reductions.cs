using System.Collections.Frozen;
using Fortrania.Syntax;

namespace Fortrania.Analysis;

/// <content>
/// The functions that give one value from the elements of an array, or with
/// <c>DIM=</c> an array of one dimension fewer: <c>SUM</c>, <c>PRODUCT</c>,
/// <c>MAXVAL</c>, <c>MINVAL</c>, <c>MAXLOC</c>, <c>MINLOC</c>,
/// <c>COUNT</c>, <c>ANY</c>, <c>ALL</c> and <c>DOT_PRODUCT</c>. Each is
/// worked out before the statement that has it, as the loops over its
/// argument that FORTRAN 77 writes, and the statement names what it gave:
/// a variable, or a section of a temporary array given back after the
/// statement. The elements are taken in the order they lie, the first
/// dimension innermost, so that a sum adds them in the order the reference
/// compiler's program does and comes to the same bits.
/// </content>
/// <remarks>
/// What the reference compiler gives where nothing is taken is kept: an
/// empty array, or a mask that holds nowhere, gives 0 to a sum, 1 to a
/// product, the most negative number of the type to <c>MAXVAL</c> and the
/// largest to <c>MINVAL</c>, and 0 to <c>MAXLOC</c>. A real that is not a
/// number is passed over by <c>MAXVAL</c> and its like, unless every element
/// taken is one: then the value is one too, and the place the first.
/// </remarks>
internal sealed partial class ArrayStatementLowering
{
    private static readonly FrozenSet<string> Reductions = new[]
    {
        "SUM", "PRODUCT", "MAXVAL", "MINVAL", "MAXLOC", "MINLOC", "COUNT", "ANY", "ALL", "DOT_PRODUCT",
    }.ToFrozenSet(StringComparer.Ordinal);

    // The temporary arrays a function along one dimension gave, by name,
    // which the statement that has it reads as any array.
    private readonly Dictionary<string, Symbol> _madeArrays = new(StringComparer.Ordinal);

    // The temporary arrays the statement being lowered reads, to be given
    // back once it has run, in the order they were taken.
    private readonly List<string> _releasedAfter = [];

    // A function over arrays the language supplies, given an array whose
    // elements it is to take: not yet the form the runtime takes, which
    // the simplest MAXVAL and its like are written as before this.
    private bool IsReduction(Expression expression) =>
        expression is Expression.Reference call
        && Reductions.Contains(call.Identifier)
        && IsIntrinsic(call.Identifier)
        && call.Arguments.Any(argument => HasArray(argument is Expression.NamedArgument named ? named.Value : argument));

    // The arguments of such a function, by what they are for. The second
    // of SUM and its like given by its place is the mask where it is
    // logical and the dimension otherwise, as the language has both forms.
    private (Expression Array, Expression? Other, Expression? Dimension, Expression? Mask) GetReductionArguments(Expression.Reference call, SourceLocation at)
    {
        var name = call.Identifier;
        string[] keywords = name switch
        {
            "DOT_PRODUCT" => ["VECTOR_A", "VECTOR_B"],
            "COUNT" or "ANY" or "ALL" => ["MASK", "DIM"],
            _ => ["ARRAY", "DIM", "MASK"],
        };

        var given = new Dictionary<string, Expression>(StringComparer.Ordinal);
        var place = 0;
        foreach (var argument in call.Arguments)
        {
            string keyword;
            var value = argument;
            if (argument is Expression.NamedArgument named)
            {
                keyword = Array.IndexOf(keywords, named.Keyword) >= 0
                    ? named.Keyword
                    : throw at.Error($"{name} is given {named.Keyword}=, which it does not take or which is not handled yet.");
                value = named.Value;
            }
            else
            {
                keyword = place < keywords.Length ? keywords[place++] : throw at.Error($"{name} is given more arguments than it takes.");
                if (keyword == "DIM" && keywords[0] == "ARRAY" && (HasArray(value) || ResolveType(value, at) == DataType.Logical))
                {
                    keyword = "MASK";
                    place++;
                }
            }

            if (!given.TryAdd(keyword, value))
            {
                throw at.Error($"{name} is given {keyword} twice.");
            }
        }

        var first = keywords[0];
        var array = given.GetValueOrDefault(first) ?? throw at.Error($"{name} is given no {first}.");
        return name == "DOT_PRODUCT"
            ? (array, given.GetValueOrDefault("VECTOR_B") ?? throw at.Error("DOT_PRODUCT is given no VECTOR_B."), null, null)
            : (array, null, given.GetValueOrDefault("DIM"), first == "MASK" ? null : given.GetValueOrDefault("MASK"));
    }

    // Such a function worked out before the statement that has it: the
    // loops over its argument, into a variable the statement then names;
    // or, along one dimension of an array of two, into a temporary array
    // the statement then reads a section of.
    private Expression HoistReduction(Expression.Reference call, List<Construct> hoisted, SourceLocation at, SourceStatement plain)
    {
        _hasLowered = true;
        var name = call.Identifier;
        var (array, other, dimension, mask) = GetReductionArguments(call, at);
        Construct ToSimple(Statement statement) => new Construct.Simple(new ParsedStatement(statement, plain));

        // DOT_PRODUCT is the sum of the products of the two, the first
        // taken as its conjugate where it is complex, or for logicals
        // whether any two that stand together both hold.
        // The type of what is taken is asked before CONJG is written into
        // it, which the names of the unit may not know yet.
        var operation = name;
        var taken = array;
        var elementType = ResolveType(ToFirstElement(array, at), at);
        if (name == "DOT_PRODUCT")
        {
            var type = elementType;
            elementType = type == DataType.Logical ? type : ResolveType(ToFirstElement(new Expression.Binary(BinaryOperator.Multiply, array, other!), at), at);
            if (type == DataType.Logical)
            {
                operation = "ANY";
                taken = new Expression.Binary(BinaryOperator.And, array, other!);
            }
            else
            {
                operation = "SUM";
                var left = type.IsComplex() ? new Expression.Reference("CONJG", [array]) : array;
                if (type.IsComplex())
                {
                    RequireIntrinsic("CONJG", name, at);
                }

                taken = new Expression.Binary(BinaryOperator.Multiply, left, other!);
            }
        }

        var prelude = new List<Statement>();
        var temporaries = new List<string>();
        var found = FindArrayExpression(taken) ?? throw at.Error($"{name} is taken of an array, a section of one or an expression of arrays.");
        var made = IsMade(found) ? Materialize(found, prelude, temporaries, at) : null;
        var shaping = made ?? GetOperand(found, at) ?? throw at.Error($"{name} is taken of an expression of arrays whose shape is not known.");
        var (loops, _) = MakeLoops(shaping);
        var context = new Context(shaping, loops, prelude, at) { IsStored = false };
        if (made is not null)
        {
            context.Made[found] = made;
        }

        var element = ToElement(taken, context);
        var condition = mask is null ? null : ToElement(mask, context);
        temporaries.AddRange(context.Temporaries);
        if (elementType == DataType.Character)
        {
            throw at.Error($"{name} of text is not handled yet.");
        }

        var resultType = operation switch
        {
            "COUNT" or "MAXLOC" or "MINLOC" => DataType.Integer,
            "ANY" or "ALL" => DataType.Logical,
            _ => elementType,
        };

        int? along = null;
        if (dimension is not null)
        {
            along = ToLinear(dimension, at) is { IsConstant: true, Constant: var asked }
                ? asked >= 1 && asked <= loops.Count
                    ? (int)asked
                    : throw at.Error($"{name} is taken along dimension {asked} of what has {loops.Count}.")
                : throw at.Error($"{name} is taken along a dimension known only as the program runs, which is not handled yet.");
        }

        hoisted.AddRange(prelude.Select(ToSimple));
        var reduction = new Reduction(operation, element, condition, elementType, plain);

        // MAXLOC and MINLOC with no dimension give the subscripts of the
        // place, an array of as many as the array has dimensions, one for
        // one of one.
        if (operation is "MAXLOC" or "MINLOC" && along is null)
        {
            return HoistPlaces(reduction, loops, hoisted, temporaries, at);
        }

        // One value: of all the elements, or along the one dimension an
        // array of one has.
        if (along is null || loops.Count == 1)
        {
            var value = new Expression.Name(MakeName("T", resultType));
            hoisted.AddRange(Reduce(reduction, value, loops));
            hoisted.AddRange(Release(temporaries).Select(ToSimple));
            return value;
        }

        // Along one dimension of an array of two: for each place in the
        // other, the value of the elements along this one, into a
        // temporary array of as many as the other has.
        if (loops.Count > 2)
        {
            throw at.Error($"{name} along one dimension of an array of more than two is not handled yet.");
        }

        var kept = loops[2 - along.Value];
        var reduced = loops[along.Value - 1];
        var count = Fold(GetExtent(kept), at);
        var before = new List<Statement>();
        var result = TakeTemporary(resultType, count, before, temporaries, at);
        _madeArrays[result.Symbol.Name] = result.Symbol;
        hoisted.AddRange(before.Select(ToSimple));

        var turn = new Expression.Name(MakeName("I", DataType.Integer));
        var each = new Expression.Name(MakeName("T", resultType));
        hoisted.Add(ToSimple(new Statement.Assignment(turn, Zero)));
        hoisted.Add(Nest(
            [kept],
            [
                ToSimple(new Statement.Assignment(turn, Add(turn, One))),
                .. Reduce(reduction, each, [reduced]),
                ToSimple(new Statement.Assignment(new Expression.Reference(result.Symbol.Name, [turn]), each)),
            ],
            plain));

        // The temporary arrays are given back after the statement, the
        // last taken first.
        _releasedAfter.AddRange(temporaries);
        return new Expression.Reference(result.Symbol.Name, [new Expression.Range(One, count, null)]);
    }

    // MAXLOC or MINLOC with no dimension: the subscript of the place in
    // each dimension, counted from one in the array or section, into a
    // temporary array of as many as it has dimensions.
    private Expression.Reference HoistPlaces(Reduction reduction, List<LoopAxis> loops, List<Construct> hoisted, List<string> temporaries, SourceLocation at)
    {
        Construct ToSimple(Statement statement) => new Construct.Simple(new ParsedStatement(statement, reduction.Plain));
        var count = ToNumber(loops.Count);
        var before = new List<Statement>();
        var result = TakeTemporary(DataType.Integer, count, before, temporaries, at);
        _madeArrays[result.Symbol.Name] = result.Symbol;
        hoisted.AddRange(before.Select(ToSimple));

        var place = new Expression.Name(MakeName("T", DataType.Integer));
        var subscripts = loops.Select(_ => new Expression.Name(MakeName("I", DataType.Integer))).ToList();
        hoisted.AddRange(Reduce(reduction, place, loops, subscripts));
        hoisted.AddRange(subscripts.Select((subscript, index) =>
            ToSimple(new Statement.Assignment(new Expression.Reference(result.Symbol.Name, [ToNumber(index + 1)]), subscript))));
        _releasedAfter.AddRange(temporaries);
        return new Expression.Reference(result.Symbol.Name, [new Expression.Range(One, count, null)]);
    }

    // The statements that work out one value over the loops given: the
    // value given its start, the loops with what each turn does to it, and
    // what is done after. For MAXLOC and MINLOC, the subscripts of the
    // place in each dimension are kept as well where they are asked for.
    private List<Construct> Reduce(Reduction reduction, Expression.Name value, IReadOnlyList<LoopAxis> loops, IReadOnlyList<Expression.Name>? subscripts = null)
    {
        var plain = reduction.Plain;
        Construct ToSimple(Statement statement) => new Construct.Simple(new ParsedStatement(statement, plain));
        Expression Holds(Expression condition) =>
            reduction.Condition is null ? condition : new Expression.Binary(BinaryOperator.And, reduction.Condition, condition);
        var logicalTrue = new Expression.Literal(DataType.Logical, ".TRUE.");
        var logicalFalse = new Expression.Literal(DataType.Logical, ".FALSE.");

        var start = new List<Construct>();
        var body = new List<Construct>();
        var after = new List<Construct>();
        var element = reduction.Element;
        switch (reduction.Operation)
        {
            case "SUM" or "PRODUCT":
                var isSum = reduction.Operation == "SUM";
                start.Add(ToSimple(new Statement.Assignment(value, isSum ? Zero : One)));
                Statement step = new Statement.Assignment(value, new Expression.Binary(isSum ? BinaryOperator.Add : BinaryOperator.Multiply, value, new Expression.Parenthesized(element)));
                body.Add(ToSimple(reduction.Condition is null ? step : new Statement.LogicalIf(reduction.Condition, step)));
                break;

            case "COUNT":
                start.Add(ToSimple(new Statement.Assignment(value, Zero)));
                body.Add(ToSimple(new Statement.LogicalIf(Holds(element), new Statement.Assignment(value, Add(value, One)))));
                break;

            case "ANY":
                start.Add(ToSimple(new Statement.Assignment(value, logicalFalse)));
                body.Add(ToSimple(new Statement.LogicalIf(Holds(element), new Statement.Assignment(value, logicalTrue))));
                break;

            case "ALL":
                start.Add(ToSimple(new Statement.Assignment(value, logicalTrue)));
                body.Add(ToSimple(new Statement.LogicalIf(
                    Holds(new Expression.Unary(UnaryOperator.Not, new Expression.Parenthesized(element))),
                    new Statement.Assignment(value, logicalFalse))));
                break;

            default:
                ReduceToExtreme(reduction, value, loops, subscripts, start, body, after);
                break;
        }

        return [.. start, Nest(loops, body, plain), .. after];
    }

    // MAXVAL, MINVAL, MAXLOC and MINLOC: the greatest or the least, the
    // first of several that are, and for reals passing over what is not a
    // number until every element taken has been.
    private void ReduceToExtreme(
        Reduction reduction,
        Expression.Name value,
        IReadOnlyList<LoopAxis> loops,
        IReadOnlyList<Expression.Name>? subscripts,
        List<Construct> start,
        List<Construct> body,
        List<Construct> after)
    {
        var plain = reduction.Plain;
        Construct ToSimple(Statement statement) => new Construct.Simple(new ParsedStatement(statement, plain));
        Construct When(Expression condition, IReadOnlyList<Construct> then, IReadOnlyList<Construct>? otherwise = null) => new Construct.If(
            otherwise is null
                ? [new IfBranch(new ParsedStatement(new Statement.BlockIf(condition), plain), then)]
                : [new IfBranch(new ParsedStatement(new Statement.BlockIf(condition), plain), then), new IfBranch(new ParsedStatement(new Statement.Else(), plain), otherwise)],
            new ParsedStatement(new Statement.EndIf(), plain));
        Expression Is(BinaryOperator comparison, Expression left, Expression right) => new Expression.Binary(comparison, left, right);
        var logicalTrue = new Expression.Literal(DataType.Logical, ".TRUE.");
        var logicalFalse = new Expression.Literal(DataType.Logical, ".FALSE.");

        var isPlace = reduction.Operation is "MAXLOC" or "MINLOC";
        var isGreatest = reduction.Operation is "MAXVAL" or "MAXLOC";
        var type = reduction.ElementType;
        if (type.IsComplex() || type == DataType.Logical)
        {
            throw new SourceLocation(plain.Line, null).Error($"{reduction.Operation} is taken of numbers that are neither integers nor reals.");
        }

        var isReal = type != DataType.Integer;
        var taken = new Expression.Name(MakeName("T", type));
        var best = isPlace ? new Expression.Name(MakeName("T", type)) : value;
        var further = isGreatest ? BinaryOperator.GreaterThan : BinaryOperator.LessThan;

        // Where the elements are taken, counted from one, and the turn of
        // each loop then, counted from one too.
        var counted = isPlace ? new Expression.Name(MakeName("I", DataType.Integer)) : null;
        IReadOnlyList<Construct> Keep()
        {
            var kept = new List<Construct>();
            if (isPlace)
            {
                kept.Add(ToSimple(new Statement.Assignment(value, counted!)));
                for (var index = 0; index < (subscripts?.Count ?? 0); index++)
                {
                    var loop = loops[index];
                    kept.Add(ToSimple(new Statement.Assignment(subscripts![index], loop.IsCounted ? Add(loop.Variable, One) : Add(Subtract(loop.Variable, loop.From), One))));
                }
            }

            return kept;
        }

        // The start: no place, and a value every element taken is past.
        if (isPlace)
        {
            start.Add(ToSimple(new Statement.Assignment(value, Zero)));
            start.Add(ToSimple(new Statement.Assignment(counted!, Zero)));
            start.AddRange(subscripts?.Select(subscript => ToSimple(new Statement.Assignment(subscript, Zero))) ?? []);
            body.Add(ToSimple(new Statement.Assignment(counted!, Add(counted!, One))));
        }

        var huge = new Expression.Reference("HUGE", [best]);
        RequireIntrinsic("HUGE", reduction.Operation, new SourceLocation(plain.Line, null));
        start.Add(ToSimple(new Statement.Assignment(
            best,
            isGreatest
                ? isReal ? new Expression.Unary(UnaryOperator.Minus, huge) : Subtract(new Expression.Unary(UnaryOperator.Minus, huge), One)
                : huge)));

        var each = new List<Construct> { ToSimple(new Statement.Assignment(taken, reduction.Element)) };
        if (!isReal)
        {
            // An integer is always a number: the first of the greatest.
            var isPast = Is(further, taken, best);
            each.Add(When(
                isPlace ? new Expression.Binary(BinaryOperator.Or, Is(BinaryOperator.Equal, value, Zero), isPast) : isPast,
                [ToSimple(new Statement.Assignment(best, taken)), .. Keep()]));
        }
        else
        {
            // A real may be no number. Until one that is has been taken
            // nothing is compared; the place is the first taken all the
            // same, which is the place where every element is none.
            var found = new Expression.Name(MakeName("L", DataType.Logical));
            var any = new Expression.Name(MakeName("L", DataType.Logical));
            start.Add(ToSimple(new Statement.Assignment(found, logicalFalse)));
            start.Add(ToSimple(new Statement.Assignment(any, logicalFalse)));
            each.Add(ToSimple(new Statement.Assignment(any, logicalTrue)));
            if (isPlace)
            {
                each.Add(When(Is(BinaryOperator.Equal, value, Zero), Keep()));
            }

            each.Add(When(
                new Expression.Unary(UnaryOperator.Not, found),
                [When(Is(BinaryOperator.Equal, taken, taken), [ToSimple(new Statement.Assignment(best, taken)), ToSimple(new Statement.Assignment(found, logicalTrue)), .. Keep()])],
                [When(Is(further, taken, best), [ToSimple(new Statement.Assignment(best, taken)), .. Keep()])]));
            if (!isPlace)
            {
                after.Add(ToSimple(new Statement.LogicalIf(
                    new Expression.Binary(BinaryOperator.And, any, new Expression.Unary(UnaryOperator.Not, found)),
                    new Statement.Assignment(value, taken))));
            }
        }

        if (reduction.Condition is null)
        {
            body.AddRange(each);
        }
        else
        {
            body.Add(When(reduction.Condition, each));
        }
    }

    // The type of an expression that may name what this has made: each
    // such name stands for a value of its type, which the names of the unit
    // do not know.
    private DataType ResolveType(Expression expression, SourceLocation at) =>
        _typer.ResolveType(
            _made.Count == 0
                ? expression
                : SyntaxRewriter.Rewrite(expression, part => part switch
                {
                    Expression.Name name when FindMade(name.Identifier) is { } type => StandIn(type),
                    Expression.Reference reference when FindMade(reference.Identifier) is { } type => StandIn(type),
                    _ => null,
                }),
            at);

    private DataType? FindMade(string name)
    {
        foreach (var made in _made)
        {
            if (made.Name == name)
            {
                return made.Type;
            }
        }

        return null;
    }

    private static Expression StandIn(DataType type)
    {
        var real = new Expression.Literal(DataType.Real, "0.0");
        var wide = new Expression.Literal(DataType.DoublePrecision, "0.0D0");
        return type switch
        {
            DataType.Integer => Zero,
            DataType.Real => real,
            DataType.DoublePrecision => wide,
            DataType.Complex => new Expression.ComplexLiteral(real, real),
            DataType.DoubleComplex => new Expression.ComplexLiteral(wide, wide),
            DataType.Logical => new Expression.Literal(DataType.Logical, ".FALSE."),
            DataType.Character => new Expression.Literal(DataType.Character, "' '"),
            _ => throw new ArgumentOutOfRangeException(nameof(type)),
        };
    }

    // The variables the implied DO loops of a list vary.
    private static HashSet<string> GetControlVariables(IReadOnlyList<IOItem> items)
    {
        var varied = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in items)
        {
            if (item is IOItem.ImpliedDo loop)
            {
                varied.Add(loop.ControlVariable);
                varied.UnionWith(GetControlVariables(loop.Items));
            }
        }

        return varied;
    }

    // A symbol of the unit, or a temporary array a function along one
    // dimension gave.
    private Symbol? FindSymbol(string name) => _table.Find(name) ?? _madeArrays.GetValueOrDefault(name);

    // What one function over arrays is to do at each turn: the operation,
    // the element taken, the mask's element where there is one, and the
    // type of the elements.
    private sealed record Reduction(string Operation, Expression Element, Expression? Condition, DataType ElementType, SourceStatement Plain);
}
