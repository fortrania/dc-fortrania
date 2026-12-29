using System.Globalization;
using Fortrania.Analysis;
using Fortrania.Syntax;

namespace Fortrania.Emit;

/// <content>
/// Turns expressions, and the variables and array elements they are made
/// of, into the program tree.
/// </content>
internal sealed partial class UnitEmitter
{
    private static readonly TreeExpression Zero = new TreeExpression.Integer(0);
    private static readonly TreeExpression One = new TreeExpression.Integer(1);

    // The type two numbers are brought to before an operator joins them:
    // the later of the two as the types are listed, but that a complex
    // value and one of double precision meet as a complex value of double
    // precision.
    private static DataType Wider(DataType left, DataType right)
    {
        var (wider, narrower) = left > right ? (left, right) : (right, left);
        return wider == DataType.Complex && narrower == DataType.DoublePrecision ? DataType.DoubleComplex : wider;
    }

    // What a variable of the type holds before anything is stored in it.
    // A complex value is no number C# can write, so it is its type's default.
    private static TreeExpression ZeroOf(DataType type) => type.IsComplex() ? new TreeExpression.Local("default") : Zero;

    // A length or a position is put in parentheses before it joins an
    // expression, unless it is a single name or number.

    private static TreeExpression Group(TreeExpression node) => node is TreeExpression.Local or TreeExpression.Integer { Value: >= 0 }
        ? node
        : new TreeExpression.Grouped(node);

    private static TreeExpression AtLeast(TreeExpression node, Level needed) =>
        CSharpExpressionWriter.GetLevel(node) >= needed ? node : new TreeExpression.Grouped(node);

    // The number a length is, where it is known when translating.
    private static int? KnownNumber(TreeExpression? node) =>
        node is TreeExpression.Integer { Value: >= 0 and <= int.MaxValue } integer ? (int)integer.Value : null;

    private static TreeExpression.Sum Add(params TreeExpression.Term[] terms) => new TreeExpression.Sum(terms);

    private static TreeExpression.Term Plus(TreeExpression value) => new(value);

    private static TreeExpression.Term Minus(TreeExpression value) => new(value, IsSubtracted: true);

    // The value of an expression. A logical value is a C# bool here; it
    // becomes an integer only where it is stored. A character value is
    // the address of its first byte, with its length beside it.
    private Code Value(Expression expression)
    {
        switch (expression)
        {
            case Expression.Literal literal:
                return LiteralValue(literal);

            case Expression.Name name:
                var symbol = _table.Find(name.Identifier)!;
                if (symbol.Kind == SymbolKind.Constant)
                {
                    return Named(symbol);
                }

                // A logical argument of a statement function is a bool
                // already: it was passed as a value, not stored.
                return IsOwnArgument(symbol) ? Variable(symbol) : Loaded(Variable(symbol));

            case Expression.Reference reference:
                var referenced = _table.Find(reference.Identifier)!;
                return referenced.Kind switch
                {
                    SymbolKind.Variable => Loaded(Element(referenced, reference.Arguments)),
                    SymbolKind.IntrinsicFunction => Intrinsic(reference),
                    SymbolKind.ExternalFunction => Call(referenced, reference.Arguments),
                    _ => StatementFunctionCall(referenced, reference.Arguments),
                };

            case Expression.Substring substring:
                return Substring(substring);

            case Expression.ComplexLiteral complex:
                var constant = _evaluator.TryEvaluate(complex, _line)!;
                return new Code(new TreeExpression.Number(constant), constant.Type);

            case Expression.Parenthesized parenthesized:
                var inner = Value(parenthesized.Inner);
                return new Code(new TreeExpression.Grouped(inner.Node), inner.Type, inner.LengthNode);

            case Expression.Unary unary:
                return Unary(unary);

            case Expression.Binary binary:
                return Binary(binary);

            default:
                throw new ArgumentOutOfRangeException(nameof(expression));
        }
    }

    private Code LiteralValue(Expression.Literal literal)
    {
        return _evaluator.TryEvaluate(literal, _line)! switch
        {
            Constant.Character text => Text(text.Value),
            Constant.Integer integer => new Code(new TreeExpression.Integer(integer.Value), literal.Type),
            var value => new Code(new TreeExpression.Number(value), literal.Type),
        };
    }

    private Code Named(Symbol constant)
    {
        // A character constant is written out where it is used: its bytes
        // lie in the assembly once, however often they are named. Where
        // the settings ask, one of a module is the module's own bytes,
        // reached by its name.
        var member = GetMemberNamed(constant);
        if (_evaluator.GetValue(constant) is Constant.Character text)
        {
            return member is null
                ? Text(text.Value, GetNote(constant))
                : new Code(
                    new TreeExpression.Call(Runtime("AddrOf"), [new TreeExpression.Local(member)]),
                    DataType.Character,
                    new TreeExpression.Integer(text.Value.Length));
        }

        // So is a complex one, which C# cannot declare as a constant: it is
        // two numbers given to a constructor that is inlined, with the
        // name beside them. One of a module may be its member instead, a
        // property that builds the same value and is inlined to it.
        if (constant.Type!.Type.IsComplex())
        {
            return new Code(
                member is null
                    ? new TreeExpression.Noted(new TreeExpression.Number(_evaluator.GetValue(constant)), GetNote(constant))
                    : new TreeExpression.Local(member),
                constant.Type.Type);
        }

        if (!_constantsUsed.Contains(constant))
        {
            _constantsUsed.Add(constant);
        }

        return new Code(new TreeExpression.Local(constant.Name.ToCSharpLocal()), constant.Type.Type);
    }

    // How a named constant is known where it is written out: by the
    // module's name and its own where it was brought in from one.
    private static string GetNote(Symbol constant) =>
        constant.Origin is { } origin ? $"{origin.Module}.{origin.Name}" : constant.Name;

    // The member a constant C# has no constant for is reached through,
    // where the settings ask for constants by their names; nothing where
    // it is written out, as it is unless they ask.
    private string? GetMemberNamed(Symbol constant) =>
        _options.UseConstantNames ? GetModuleMember(constant) : null;

    // The member of its module that holds a constant brought in by a
    // USE; nothing for one of the unit's own.
    private string? GetModuleMember(Symbol constant) =>
        constant.Origin is { Owner: { } owner } origin
            ? $"{(owner == $"{_options.Namespace}.{_options.ClassName}" ? string.Empty : owner + ".")}{CSharpEmitter.ModulesClass}.{origin.Module}.{origin.Name}"
            : null;

    // A character constant: the address of a literal the compiler keeps in
    // the assembly, and the number of its bytes; with the name of the
    // constant where it is the value of one.
    private Code Text(string value, string? constantName = null)
    {
        if (value.Any(character => character > '\u007f'))
        {
            throw Unsupported("a character constant with a character outside ASCII");
        }

        return new Code(
            new TreeExpression.Call(Runtime("AddrOf"), [new TreeExpression.Utf8(value, constantName)]),
            DataType.Character,
            new TreeExpression.Integer(value.Length));
    }

    // Where a variable that is not an array is kept: a local of the method,
    // or behind the pointer the caller passed. A character variable is the
    // pointer itself, wherever it is kept.
    private Code Variable(Symbol symbol)
    {
        if (symbol.Kind != SymbolKind.Variable || symbol.IsArray)
        {
            throw Unsupported("a whole array or a procedure used as a value");
        }

        if (IsOwnArgument(symbol))
        {
            var length = symbol.Type!.Type == DataType.Character ? GetLengthNode(symbol) : null;
            return new Code(new TreeExpression.Local(symbol.Name.ToCSharpLocal()), symbol.Type.Type, length);
        }

        var name = new TreeExpression.Local(Local(symbol));
        if (symbol.Type!.Type == DataType.Character)
        {
            return new Code(name, DataType.Character, GetLengthNode(symbol));
        }

        return symbol.IsDummyArgument || IsPlaced(symbol)
            ? new Code(new TreeExpression.Dereference(name), symbol.Type.Type)
            : new Code(name, symbol.Type.Type);
    }

    private Code Element(Symbol array, IReadOnlyList<Expression> subscripts)
    {
        var name = new TreeExpression.Local(Local(array));
        var offset = Offset(array, subscripts);

        if (array.Type!.Type != DataType.Character)
        {
            return new Code(new TreeExpression.Indexed(name, offset), array.Type.Type);
        }

        // Elements of a character array lie end to end, each of the
        // array's length.
        var length = GetLengthNode(array);
        if (offset is TreeExpression.Integer { Value: 0 })
        {
            return new Code(name, DataType.Character, length);
        }

        var distance = length is TreeExpression.Integer { Value: 1 }
            ? Group(offset)
            : new TreeExpression.Product([Group(offset), Group(length)]);
        return new Code(Add(Plus(name), Plus(distance)), DataType.Character, length);
    }

    // The length of a character variable or array element: the one its
    // declaration gives, or for a dummy argument of assumed length, the one
    // the caller passed.
    private long GetConstantLength(Symbol symbol) => GetLengthNode(symbol) is TreeExpression.Integer known
        ? known.Value
        : throw Unsupported("a CHARACTER length that is not constant");

    private TreeExpression GetLengthNode(Symbol symbol)
    {
        var length = symbol.Type!.Length;
        if (length is null)
        {
            return One;
        }

        // A named constant that is an array takes the length of its
        // values, which is one for all of them.
        if (length.IsAssumed && symbol.IsConstantArray)
        {
            return new TreeExpression.Integer(_evaluator.GetElements(symbol) is [Constant.Character first, ..] ? first.Value.Length : 0);
        }

        if (length.IsAssumed)
        {
            // Of assumed length are a dummy argument and, inside a character
            // function, its result; the caller passes the length of both.
            return symbol.IsDummyArgument || symbol.IsEntryPoint
                ? new TreeExpression.Local(LengthName(symbol))
                : throw Unsupported("a CHARACTER length that is not constant");
        }

        if (_evaluator.TryEvaluate(length.Value!, _line) is Constant.Integer constant)
        {
            return new TreeExpression.Integer(constant.Value);
        }

        // A temporary array of text, which a statement was given to keep
        // a value in, is as long as the value was measured to be: its
        // length is a variable made with it, set before memory is taken.
        if (symbol is { IsDummyArgument: false, Dimensions: [{ Upper: null }] } && length.Value is Expression.Name measured)
        {
            return Value(measured).Node;
        }

        // A local whose length is worked out as the call begins has it
        // in a variable set then, which what the length was worked out
        // from may change after without changing it.
        return HasLengthSetOnEntry(symbol)
            ? new TreeExpression.Local(LengthName(symbol))
            : throw Unsupported("a CHARACTER length that is not constant");
    }

    // Whether a character variable is a local of a length known only as
    // the call begins, CHARACTER ( LEN = LEN ( S ) ) T: automatic, as an
    // array whose size an argument gives is. A dummy argument has the
    // length the caller passes, and one kept between calls or placed in
    // shared storage has to have its size known when translating.
    private bool HasLengthSetOnEntry(Symbol symbol) =>
        symbol is { Kind: SymbolKind.Variable, IsDummyArgument: false, IsEntryPoint: false, IsAllocatable: false, Type: { Type: DataType.Character, Length: { IsAssumed: false, Value: { } length } } }
        && !IsPlaced(symbol)
        && _evaluator.TryEvaluate(length, _line) is not Constant.Integer;

    // Names the argument that carries the length of a character dummy
    // argument. The underscore inside it is in no FORTRAN 77 name; where
    // the unit has such a name all the same, a number after it keeps the
    // two apart.
    private string LengthName(Symbol dummy)
    {
        dummy = Use(dummy);
        return (dummy.Name.ToLowerInvariant() + "_len").ToFreeName(IsNameOfUnit);
    }

    // Names where the arena of frames stood before a temporary array took
    // its memory, after the array.
    private string GetMarkName(string temporary) => (temporary + TemporaryMark).ToFreeName(IsNameOfUnit);

    // Whether a name is one of the unit's, as a local of it is spelled.
    private bool IsNameOfUnit(string name) =>
        (_spelledNames ??= [.. _table.Symbols.Select(symbol => symbol.Name.ToCSharpLocal())]).Contains(name);

    // Part of a character value, from one position to another, both counted
    // from one and both included.
    private Code Substring(Expression.Substring substring)
    {
        var whole = Value(substring.Target);
        var first = substring.First is null ? One : Value(substring.First).Node;
        var last = substring.Last is null ? Group(whole.LengthNode!) : Value(substring.Last).Node;

        // Where the positions are known when translating, the address and
        // the length come out as plain numbers.
        var firstKnown = substring.First is null ? 1 : Known(substring.First);
        var lastKnown = substring.Last is not null ? Known(substring.Last) : KnownNumber(whole.LengthNode);

        var address = firstKnown switch
        {
            1 => whole.Node,
            { } position => Add(Plus(whole.Node), Plus(new TreeExpression.Integer(position - 1))),
            null => Add(Plus(whole.Node), Plus(first), Minus(One)),
        };

        TreeExpression length;
        if (firstKnown is { } start && lastKnown is { } end)
        {
            length = new TreeExpression.Integer(end - start + 1);
        }
        else if (firstKnown == 1)
        {
            length = last;
        }
        else if (firstKnown is { } known)
        {
            length = Add(Plus(last), Minus(new TreeExpression.Integer(known - 1)));
        }
        else if (substring.Last is not null && ExpressionKey.Of(substring.First!) == ExpressionKey.Of(substring.Last))
        {
            // One position written twice, TEXT(I:I), is one character,
            // wherever it is: which lets what is done with it be done
            // with a byte.
            length = One;
        }
        else
        {
            length = Add(Plus(last), Minus(first), Plus(One));
        }

        return new Code(address, DataType.Character, length);
    }

    private int? Known(Expression expression) => (_evaluator.TryEvaluate(expression, _line) as Constant.Integer)?.Value;

    // What a stored value is in an expression: itself, or for a logical
    // one, whether it is not zero.
    private static Code Loaded(Code storage) => storage.Type == DataType.Logical
        ? new Code(new TreeExpression.Binary(TreeExpression.Operation.NotEqual, storage.Node, Zero), DataType.Logical)
        : storage;

    // The variable, array element or substring an assignment stores into.
    private Code Target(Expression target) => target switch
    {
        Expression.Name name => Variable(_table.Find(name.Identifier)!),
        Expression.Reference reference => Element(_table.Find(reference.Identifier)!, reference.Arguments),
        Expression.Substring substring => Substring(substring),
        _ => throw new ArgumentOutOfRangeException(nameof(target)),
    };

    // A value as it is stored in a place of the given type. Numbers convert
    // as assignment converts them, a real value to an integer by dropping
    // its fraction, which is what the cast does.

    private static TreeExpression StoredNode(Code value, DataType type)
    {
        if (type == DataType.Logical)
        {
            return value.Node is TreeExpression.Number { Value: Constant.Logical known }
                ? (known.Value ? One : Zero)
                : new TreeExpression.Conditional(value.Node, One, Zero);
        }

        // A number takes a wider type without being told to. To and from a
        // complex value it is told: the complex types convert by name only.
        var isSilent = value.Type == type || (value.Type < type && !type.IsComplex());
        return isSilent ? value.Node : new TreeExpression.Converted(type.ToCSharpStorageType(), value.Node);
    }

    // The position of an element counted from the array's first, with the
    // first subscript running fastest, as the language lays arrays out.
    private TreeExpression Offset(Symbol array, IReadOnlyList<Expression> subscripts)
    {
        long constant = 0;
        var terms = new List<TreeExpression.Term>();
        long stride = 1;
        List<TreeExpression>? strideFactors = null;

        for (var dimension = 0; dimension < subscripts.Count; dimension++)
        {
            var bound = array.Dimensions[dimension];
            var lower = ConstantBound(bound.Lower, 1);
            var subscript = _evaluator.TryEvaluate(subscripts[dimension], _line) as Constant.Integer;

            if (strideFactors is null && lower is { } low && subscript is not null)
            {
                constant += (subscript.Value - low) * stride;
            }
            else
            {
                var position = Value(subscripts[dimension]).Node;

                if (lower is null)
                {
                    position = Add(Plus(position), Minus(Value(bound.Lower!).Node));
                }
                else if (strideFactors is null)
                {
                    // A constant lower bound joins the one constant term.
                    constant -= (long)lower.Value * stride;
                }
                else if (lower.Value != 0)
                {
                    var shift = new TreeExpression.Integer(Math.Abs((long)lower.Value));
                    position = Add(Plus(position), lower.Value > 0 ? Minus(shift) : Plus(shift));
                }

                if (strideFactors is not null)
                {
                    terms.Add(Plus(new TreeExpression.Product([position, .. strideFactors])));
                }
                else if (stride != 1)
                {
                    terms.Add(Plus(new TreeExpression.Product([position, new TreeExpression.Integer(stride)])));
                }
                else
                {
                    terms.Add(Plus(position));
                }
            }

            // The stride of the next dimension; it is not needed after the
            // last, whose extent an assumed size leaves unknown.
            if (dimension == subscripts.Count - 1)
            {
                break;
            }

            if (strideFactors is null && ConstantExtent(bound) is { } extent)
            {
                stride *= extent;
            }
            else
            {
                var size = Extent(bound);
                strideFactors = strideFactors is null
                    ? (stride == 1 ? [size] : [new TreeExpression.Integer(stride), size])
                    : [.. strideFactors, size];
            }
        }

        if (terms.Count == 0)
        {
            return new TreeExpression.Integer(constant);
        }

        switch (constant)
        {
            case 0:
                break;
            case > 0:
                terms.Add(Plus(new TreeExpression.Integer(constant)));
                break;
            default:
                terms.Add(Minus(new TreeExpression.Integer(-constant)));
                break;
        }

        return terms.Count == 1 ? AtLeast(terms[0].Value, Level.Additive) : new TreeExpression.Sum(terms);
    }

    // The number of elements along a dimension whose bounds are not both
    // constant, which only a dummy argument's array can have.
    private TreeExpression Extent(DimensionBound bound)
    {
        var upper = Value(bound.Upper ?? throw Unsupported("an assumed size in a dimension that is not the last")).Node;
        return ConstantBound(bound.Lower, 1) switch
        {
            1 => AtLeast(upper, Level.Primary),
            { } lower => new TreeExpression.Grouped(Add(Plus(upper), Minus(new TreeExpression.Integer(lower)), Plus(One))),
            null => new TreeExpression.Grouped(Add(Plus(upper), Minus(Value(bound.Lower!).Node), Plus(One))),
        };
    }

    private Code Unary(Expression.Unary unary)
    {
        var operand = Value(unary.Operand);
        return unary.Operator switch
        {
            UnaryOperator.Plus => operand,
            UnaryOperator.Not => new Code(new TreeExpression.Unary(TreeExpression.Operation.Not, operand.Node), DataType.Logical),
            _ => new Code(new TreeExpression.Unary(TreeExpression.Operation.Negate, operand.Node), operand.Type),
        };
    }

    private Code Binary(Expression.Binary binary)
    {
        if (binary.Operator == BinaryOperator.Power)
        {
            return Power(binary);
        }

        if (binary.Operator == BinaryOperator.Concatenate)
        {
            return Joined(binary);
        }

        // Two character values compared are taken as followed by blanks to
        // the longer's length, so ADJUSTL of either moves nothing.
        var isComparison = binary.Operator is BinaryOperator.Equal or BinaryOperator.NotEqual or BinaryOperator.LessThan
            or BinaryOperator.LessOrEqual or BinaryOperator.GreaterThan or BinaryOperator.GreaterOrEqual;
        var left = isComparison ? PaddedValue(binary.Left) : Value(binary.Left);
        var right = isComparison ? PaddedValue(binary.Right) : Value(binary.Right);

        var (@operator, isLogical) = binary.Operator switch
        {
            BinaryOperator.Add => (TreeExpression.Operation.Add, false),
            BinaryOperator.Subtract => (TreeExpression.Operation.Subtract, false),
            BinaryOperator.Multiply => (TreeExpression.Operation.Multiply, false),
            BinaryOperator.Divide => (TreeExpression.Operation.Divide, false),
            BinaryOperator.Equal => (TreeExpression.Operation.Equal, true),
            BinaryOperator.NotEqual => (TreeExpression.Operation.NotEqual, true),
            BinaryOperator.LessThan => (TreeExpression.Operation.Less, true),
            BinaryOperator.LessOrEqual => (TreeExpression.Operation.LessOrEqual, true),
            BinaryOperator.GreaterThan => (TreeExpression.Operation.Greater, true),
            BinaryOperator.GreaterOrEqual => (TreeExpression.Operation.GreaterOrEqual, true),
            BinaryOperator.And => (TreeExpression.Operation.And, true),
            BinaryOperator.Or => (TreeExpression.Operation.Or, true),
            BinaryOperator.Equivalent => (TreeExpression.Operation.Equal, true),
            _ => (TreeExpression.Operation.NotEqual, true),
        };

        // A complex value and one of another type are both brought to the
        // type they meet as, and the conversion is written out: the
        // reference compiler makes a complex value of a number and then
        // works with the two as complex values, and so does this.
        if ((left.Type.IsComplex() || right.Type.IsComplex()) && left.Type != right.Type)
        {
            var common = Wider(left.Type, right.Type);
            left = new Code(StoredNode(left, common), common);
            right = new Code(StoredNode(right, common), common);
        }

        // Character values are set in order by the runtime, and the
        // operator then asks how that came out.
        if (left.Type == DataType.Character)
        {
            return new Code(new TreeExpression.Binary(@operator, ComparedNode(left, right), Zero), DataType.Logical);
        }

        return new Code(
            new TreeExpression.Binary(@operator, left.Node, right.Node),
            isLogical ? DataType.Logical : Wider(left.Type, right.Type));
    }

    private TreeExpression.Call ComparedNode(Code left, Code right) =>
        new TreeExpression.Call(Runtime("Compare"), [left.Node, left.LengthNode!, right.Node, right.LengthNode!]);

    // An integer exponent multiplies; any other is a call to the library.
    private Code Power(Expression.Binary power)
    {
        var value = Value(power.Left);
        var exponent = Value(power.Right);

        // A complex value to an integer power is the runtime's, which
        // multiplies as the reference compiler's library does. A square
        // is not written out as it is for a real value: that library gives
        // another sign to a part that is zero.
        if (value.Type.IsComplex() && exponent.Type == DataType.Integer)
        {
            return new Code(new TreeExpression.Call(Runtime("Pow"), [value.Node, exponent.Node]), value.Type);
        }

        // Any other power with a complex value is the runtime's too: both
        // are made complex values of the type they meet as, and the power
        // is e to the exponent times the logarithm of the base, which is
        // what the reference compiler's library works out.
        if (value.Type.IsComplex() || exponent.Type.IsComplex())
        {
            var common = Wider(value.Type, exponent.Type);
            return new Code(
                new TreeExpression.Call(Runtime("Pow"), [StoredNode(value, common), StoredNode(exponent, common)]),
                common);
        }

        // Two whole numbers of which one is of 64 bits give one of 64,
        // by the runtime's power of that size.
        if (value.Type.IsInteger() && exponent.Type.IsInteger() && Wider(value.Type, exponent.Type) == DataType.Integer8)
        {
            return new Code(
                new TreeExpression.Call(Runtime("Pow"), [Converted(value, DataType.Integer8).Node, Converted(exponent, DataType.Integer8).Node]),
                DataType.Integer8);
        }

        if (exponent.Type != DataType.Integer)
        {
            var type = Wider(value.Type, exponent.Type);
            var library = type == DataType.Real ? "MathF" : "Math";
            return new Code(new TreeExpression.Call($"{library}.Pow", [value.Node, exponent.Node]), type);
        }

        var isSquare = _evaluator.TryEvaluate(power.Right, _line) is Constant.Integer { Value: 2 };
        var isSimple = power.Left is Expression.Literal
            || (power.Left is Expression.Name name && _table.Find(name.Identifier) is { IsArray: false });
        if (isSquare && isSimple)
        {
            return new Code(new TreeExpression.Binary(TreeExpression.Operation.Multiply, value.Node, value.Node), value.Type);
        }

        return new Code(new TreeExpression.Call(Runtime("Pow"), [value.Node, exponent.Node]), value.Type);
    }
}
