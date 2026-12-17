using System.Collections.Frozen;
using Fortrania.Syntax;

namespace Fortrania.Analysis;

/// <content>
/// The functions that give an array: <c>MATMUL</c>, <c>TRANSPOSE</c> and
/// <c>RESHAPE</c>. Each is worked out before the statement that has it, as
/// the loops FORTRAN 77 writes, into a temporary array of the shape it
/// gives; the statement names that array whole, as any other, and it is
/// given back after the statement has run. What the statement stores to
/// may then be what the function was given, <c>A = TRANSPOSE ( A )</c>,
/// as the language allows.
/// </content>
/// <remarks>
/// <c>MATMUL</c> adds the products along the dimension the two share in
/// the order the definition has, the first innermost, from nothing. The
/// reference compiler does the same where it writes the product in line,
/// which <c>-finline-matmul-limit</c> asks of it for every one; its
/// library adds them in an order of its own, which its program chooses as
/// it runs, so there the last bits may differ: <c>VARIANCES.md</c>,
/// <em>Where a result is one of several</em>.
/// </remarks>
internal sealed partial class ArrayStatementLowering
{
    private static readonly FrozenSet<string> ArrayFunctions = new[] { "MATMUL", "TRANSPOSE", "RESHAPE" }.ToFrozenSet(StringComparer.Ordinal);

    // A function of the language that gives an array, where the unit has
    // no name of its own by it.
    private bool IsArrayFunction(Expression expression) =>
        expression is Expression.Reference call && ArrayFunctions.Contains(call.Identifier) && IsIntrinsic(call.Identifier);

    // Such a function worked out before the statement that has it, into a
    // temporary array the statement then names; the temporary arrays it
    // took are given back after the statement, the last taken first.
    private Expression.Name HoistArrayFunction(Expression.Reference call, List<Construct> hoisted, SourceLocation at, SourceStatement plain)
    {
        _hasLowered = true;
        var temporaries = new List<string>();
        var result = call.Identifier switch
        {
            "MATMUL" => HoistMatrixProduct(call, hoisted, temporaries, at, plain),
            "TRANSPOSE" => HoistTranspose(call, hoisted, temporaries, at, plain),
            _ => HoistReshape(call, hoisted, temporaries, at, plain),
        };

        _releasedAfter.AddRange(temporaries);
        return new Expression.Name(result.Symbol.Name);
    }

    // MATMUL: for each row of the first and column of the second, the sum
    // of the products of their elements along the dimension the two share,
    // or of logicals whether any two that stand together both hold. An
    // array of one dimension is a row given first, and a column given
    // second.
    private ArrayOperand HoistMatrixProduct(Expression.Reference call, List<Construct> hoisted, List<string> temporaries, SourceLocation at, SourceStatement plain)
    {
        var arguments = IntrinsicArguments.Match(call, ["MATRIX_A", "MATRIX_B"], at);
        var left = arguments.GetValueOrDefault("MATRIX_A") ?? throw at.Error("MATMUL is given no MATRIX_A.");
        var right = arguments.GetValueOrDefault("MATRIX_B") ?? throw at.Error("MATMUL is given no MATRIX_B.");
        var prelude = new List<Statement>();
        var first = ToShaped(left, "MATMUL", prelude, temporaries, at);
        var second = ToShaped(right, "MATMUL", prelude, temporaries, at);
        if (first.Axes.Count is < 1 or > 2 || second.Axes.Count is < 1 or > 2 || first.Axes.Count + second.Axes.Count == 2)
        {
            throw at.Error("MATMUL is taken of two arrays of one or two dimensions, at least one of them of two.");
        }

        // The last dimension of the first and the first of the second are
        // the one they share, and have as many elements.
        var (last, next) = (first.Axes[^1], second.Axes[0]);
        if (last.Step is null && next.Step is null
            && ToLinear(Subtract(last.Last, last.First), at).Subtract(ToLinear(Subtract(next.Last, next.First), at)) is { IsConstant: true, Constant: not 0 })
        {
            throw at.Error("MATMUL is given a MATRIX_A whose last dimension has another number of elements than the first of MATRIX_B.");
        }

        var isLogical = ResolveType(ToFirstElement(left, at), at) == DataType.Logical;
        var type = isLogical ? DataType.Logical : ResolveType(ToFirstElement(new Expression.Binary(BinaryOperator.Multiply, left, right), at), at);
        var rowsOfFirst = first.Axes.Count == 2 ? first.Axes[0] : null;
        var columnsOfSecond = second.Axes.Count == 2 ? second.Axes[1] : null;
        List<Subscript> outerAxes = [.. new[] { rowsOfFirst, columnsOfSecond }.OfType<Subscript>()];

        // Where the kernel can take the two, its routine works the product
        // out, with the same bits as the loops below.
        if (GetKernelLayout(first, second, type, at) is { } layout)
        {
            var product = TakeTemporary(type, [.. outerAxes.Select(axis => GetCount(axis, at))], "MATMUL", prelude, temporaries, at);
            hoisted.AddRange(prelude.Select(statement => ToSimple(statement, plain)));
            hoisted.Add(ToSimple(
                new Statement.MultiplyMatrices(
                    layout.Left,
                    layout.LeftColumnStride,
                    layout.Right,
                    layout.RightColumnStride,
                    new Expression.Reference(product.Symbol.Name, [One]),
                    rowsOfFirst is null ? One : product.Subscripts[0].Last,
                    columnsOfSecond is null ? One : product.Subscripts[^1].Last,
                    Fold(GetCount(last, at), at)),
                plain));
            return product;
        }

        var rows = rowsOfFirst is null ? null : ToLoop(rowsOfFirst);
        var shared = ToLoop(last);
        var columns = columnsOfSecond is null ? null : ToLoop(columnsOfSecond);
        var elementOfFirst = ToElement(first, rows is null ? [shared] : [rows, shared], prelude, temporaries, at);
        var elementOfSecond = ToElement(second, columns is null ? [shared] : [shared, columns], prelude, temporaries, at);
        List<LoopAxis> outer = [.. new[] { rows, columns }.OfType<LoopAxis>()];
        var result = TakeTemporary(type, [.. outerAxes.Select(axis => GetCount(axis, at))], "MATMUL", prelude, temporaries, at);

        // Every element of what it gives starts from nothing, and the
        // products are added into it along the dimension the two share in
        // order, so that each comes to the bits of a sum taken one after
        // another. The shared dimension is the middle loop and the rows the
        // innermost, so that the first array and what it gives are read as
        // their elements lie, and not a whole column apart.
        var place = new Expression.Name(MakeName("I", DataType.Integer));
        var all = new Subscript(One, Fold(result.Subscripts.Select(subscript => subscript.Last).Aggregate((product, extent) => new Expression.Binary(BinaryOperator.Multiply, product, extent)), at), null, IsAxis: true);
        var cleared = new Statement.Assignment(new Expression.Reference(result.Symbol.Name, [place]), isLogical ? new Expression.Literal(DataType.Logical, ".FALSE.") : Zero);
        var element = ToElementReference(result.Symbol, [.. outer.Select(GetTurn)]);
        Statement add = isLogical
            ? new Statement.LogicalIf(
                new Expression.Binary(BinaryOperator.And, elementOfFirst, elementOfSecond),
                new Statement.Assignment(element, new Expression.Literal(DataType.Logical, ".TRUE.")))
            : new Statement.Assignment(element, Add(element, new Expression.Parenthesized(new Expression.Binary(BinaryOperator.Multiply, elementOfFirst, elementOfSecond))));
        hoisted.AddRange(prelude.Select(statement => ToSimple(statement, plain)));
        hoisted.Add(Nest([new LoopAxis(place, all, One, all.Last)], [cleared], plain));
        hoisted.Add(Nest([.. new[] { rows, shared, columns }.OfType<LoopAxis>()], [add], plain));
        return result;
    }

    // The first elements of the two arguments of MATMUL and how far apart
    // their columns lie, where the kernel can take them: numbers of a type
    // it has, a real or an integer, the same for both and for what they
    // give; each an array or a section and not an expression; and each
    // with the rows of a column one after another. A vector given first is
    // a row, whose elements may lie any distance apart.
    private KernelLayout? GetKernelLayout(Shaped first, Shaped second, DataType type, SourceLocation at)
    {
        if (type is not (DataType.Real or DataType.DoublePrecision or DataType.Integer)
            || !ReferenceEquals(first.Found, first.Argument)
            || !ReferenceEquals(second.Found, second.Argument)
            || ResolveType(ToFirstElement(first.Argument, at), at) != type
            || ResolveType(ToFirstElement(second.Argument, at), at) != type)
        {
            return null;
        }

        static bool IsDownColumns(Shaped shaped) => shaped.Operand.Subscripts[0] is { IsAxis: true, Step: null };
        static int GetDimension(Shaped shaped, int axis) =>
            shaped.Operand.Subscripts.Select((subscript, index) => (subscript, index)).Where(pair => pair.subscript.IsAxis).ElementAt(axis).index;
        Expression ToFirst(Shaped shaped) =>
            ToElementReference(shaped.Operand.Symbol, [.. shaped.Operand.Subscripts.Select(subscript => subscript.First)]);

        Expression? leftColumnStride = first.Axes.Count == 1
            ? GetStride(first.Operand, GetDimension(first, 0))
            : IsDownColumns(first) ? GetStride(first.Operand, GetDimension(first, 1)) : null;
        Expression? rightColumnStride = !IsDownColumns(second)
            ? null
            : second.Axes.Count == 1 ? One : GetStride(second.Operand, GetDimension(second, 1));
        return leftColumnStride is null || rightColumnStride is null
            ? null
            : new KernelLayout(ToFirst(first), Fold(leftColumnStride, at), ToFirst(second), Fold(rightColumnStride, at));
    }

    // The turn a loop is at, counted from one.
    private static Expression GetTurn(LoopAxis loop) => loop switch
    {
        { IsCounted: true } => Add(loop.Variable, One),
        { From: Expression.Literal { Text: "1" } } => loop.Variable,
        _ => Add(Subtract(loop.Variable, loop.From), One),
    };

    // TRANSPOSE: the element in row I and column J of what it is given in
    // row J and column I of what it gives.
    private ArrayOperand HoistTranspose(Expression.Reference call, List<Construct> hoisted, List<string> temporaries, SourceLocation at, SourceStatement plain)
    {
        var arguments = IntrinsicArguments.Match(call, ["MATRIX"], at);
        var matrix = arguments.GetValueOrDefault("MATRIX") ?? throw at.Error("TRANSPOSE is given no MATRIX.");
        var prelude = new List<Statement>();
        var shaped = ToShaped(matrix, "TRANSPOSE", prelude, temporaries, at);
        if (shaped.Axes is not [var first, var second])
        {
            throw at.Error("TRANSPOSE is taken of an array of two dimensions.");
        }

        var rows = ToLoop(first);
        var columns = ToLoop(second);
        var element = ToElement(shaped, [rows, columns], prelude, temporaries, at);
        var type = ResolveType(ToFirstElement(matrix, at), at);
        var result = TakeTemporary(type, [GetCount(columns.Stored, at), GetCount(rows.Stored, at)], "TRANSPOSE", prelude, temporaries, at);

        // The columns innermost: they are the rows of what it gives, whose
        // elements lie one after another.
        Fill([columns, rows], hoisted, prelude, plain, place => [ToSimple(new Statement.Assignment(new Expression.Reference(result.Symbol.Name, [place]), element), plain)]);
        return result;
    }

    // RESHAPE: the elements of what it is given, in the order they lie,
    // laid over the shape it is given in the same order, as many as that
    // holds. An array written out is already its elements in that order,
    // and is what it gives as it is.
    private ArrayOperand HoistReshape(Expression.Reference call, List<Construct> hoisted, List<string> temporaries, SourceLocation at, SourceStatement plain)
    {
        var arguments = IntrinsicArguments.Match(call, IntrinsicArguments.OfReshape, at);
        if (arguments.Keys.FirstOrDefault(keyword => keyword is "PAD" or "ORDER") is { } other)
        {
            throw at.Error($"RESHAPE given {other}= is not handled yet.");
        }

        var source = arguments.GetValueOrDefault("SOURCE") ?? throw at.Error("RESHAPE is given no SOURCE.");
        var shape = arguments.GetValueOrDefault("SHAPE") ?? throw at.Error("RESHAPE is given no SHAPE.");
        var extents = GetShapeExtents(shape, at);
        var type = ResolveType(ToFirstElement(source, at), at);
        var prelude = new List<Statement>();
        var shaped = ToShaped(source, "RESHAPE", prelude, temporaries, at);

        // How many elements the shape holds, and how many more it is given;
        // fewer the language allows only with PAD.
        Expression Holds(List<Expression> kept) =>
            Fold(kept.Aggregate((all, extent) => new Expression.Binary(BinaryOperator.Multiply, all, extent)), at);
        LinearForm ToSpare(Expression given, Expression holds)
        {
            var spare = ToLinear(given, at).Subtract(ToLinear(holds, at));
            return spare is { IsConstant: true, Constant: < 0 }
                ? throw at.Error("RESHAPE is given fewer elements than its shape holds, and no PAD to fill the rest from.")
                : spare;
        }

        if (shaped.Made is { } made && ReferenceEquals(shaped.Found, source))
        {
            var asWritten = KeepExtents(extents, "RESHAPE", prelude, at);
            _ = ToSpare(made.Subscripts[0].Last, Holds(asWritten));
            hoisted.AddRange(prelude.Select(statement => ToSimple(statement, plain)));
            return GiveShape(made, asWritten);
        }

        var (loops, _) = MakeLoops(shaped.Operand);
        var element = ToElement(shaped, loops, prelude, temporaries, at);
        var kept = KeepExtents(extents, "RESHAPE", prelude, at);
        var holds = Holds(kept);
        var given = loops.Select(loop => GetCount(loop.Stored, at)).Aggregate((all, extent) => new Expression.Binary(BinaryOperator.Multiply, all, extent));
        var isExact = ToSpare(Fold(given, at), holds) is { IsConstant: true, Constant: 0 };

        // Elements past those the shape holds are not taken; where it is not
        // known when translating that there are none, each is asked about.
        var result = GiveShape(TakeTemporary(type, holds, prelude, temporaries, at), kept);
        Fill(loops, hoisted, prelude, plain, place =>
        {
            var store = new Statement.Assignment(new Expression.Reference(result.Symbol.Name, [place]), element);
            return [ToSimple(isExact ? store : new Statement.LogicalIf(new Expression.Binary(BinaryOperator.LessOrEqual, place, holds), store), plain)];
        });
        return result;
    }

    // The extents RESHAPE is given its shape by: the values of an array
    // written out, or the elements of an array of one dimension of a size
    // known when translating.
    private List<Expression> GetShapeExtents(Expression shape, SourceLocation at)
    {
        if (shape is Expression.ArrayConstructor constructor && !constructor.Items.Any(HasArray))
        {
            return [.. constructor.Items];
        }

        if (GetOperand(shape, at) is { Subscripts: [{ IsAxis: true } only] } operand
            && ToLinear(GetCount(only, at), at) is { IsConstant: true, Constant: >= 1 and <= 15 } count)
        {
            return
            [
                .. Enumerable.Range(0, (int)count.Constant).Select(Expression (index) => ToElementReference(
                    operand.Symbol,
                    [index == 0 ? only.First : Add(only.First, only.Step is null ? ToNumber(index) : new Expression.Binary(BinaryOperator.Multiply, ToNumber(index), only.Step))])),
            ];
        }

        throw at.Error("RESHAPE is given its shape as an array written out, or as an array of one dimension whose size is known when translating; any other is not handled yet.");
    }

    // The statements before what fills a temporary array, and the loops
    // that fill it, its elements one after another: at each turn the place
    // of the next is counted on, and what the turn does is given it.
    private void Fill(IReadOnlyList<LoopAxis> loops, List<Construct> hoisted, List<Statement> before, SourceStatement plain, Func<Expression, IReadOnlyList<Construct>> turn)
    {
        var place = new Expression.Name(MakeName("I", DataType.Integer));
        hoisted.AddRange(before.Select(statement => ToSimple(statement, plain)));
        hoisted.Add(ToSimple(new Statement.Assignment(place, Zero), plain));
        hoisted.Add(Nest(loops, [ToSimple(new Statement.Assignment(place, Add(place, One)), plain), .. turn(place)], plain));
    }

    private static Construct.Simple ToSimple(Statement statement, SourceStatement plain) => new Construct.Simple(new ParsedStatement(statement, plain));

    // An argument that is an array, as the loops over it see it: the first
    // array in it, which gives its shape, worked out into a temporary array
    // first where it is written out.
    private Shaped ToShaped(Expression argument, string function, List<Statement> prelude, List<string> temporaries, SourceLocation at)
    {
        var found = FindArrayExpression(argument) ?? throw at.Error($"{function} is taken of an array, a section of one or an expression of arrays.");
        var made = IsMade(found) ? Materialize(found, prelude, temporaries, at) : null;
        var operand = made ?? GetOperand(found, at) ?? throw at.Error($"{function} is taken of an expression of arrays whose shape is not known.");
        return new Shaped(argument, operand, found, made);
    }

    // The value of such an argument at one turn of the loops given, one for
    // each of its dimensions in order.
    private Expression ToElement(Shaped shaped, IReadOnlyList<LoopAxis> loops, List<Statement> prelude, List<string> temporaries, SourceLocation at)
    {
        var context = new Context(shaped.Operand, loops, prelude, at) { IsStored = false };
        if (shaped.Made is not null)
        {
            context.Made[shaped.Found] = shaped.Made;
        }

        var element = ToElement(shaped.Argument, context);
        temporaries.AddRange(context.Temporaries);
        return element;
    }

    // An argument that is an array: what it is as written, the array that
    // gives its shape, where that stands in it, and that array worked out
    // where it is written out.
    private sealed record KernelLayout(Expression Left, Expression LeftColumnStride, Expression Right, Expression RightColumnStride);

    private sealed record Shaped(Expression Argument, ArrayOperand Operand, Expression Found, ArrayOperand? Made)
    {
        public IReadOnlyList<Subscript> Axes { get; } = [.. Operand.Subscripts.Where(subscript => subscript.IsAxis)];
    }
}
