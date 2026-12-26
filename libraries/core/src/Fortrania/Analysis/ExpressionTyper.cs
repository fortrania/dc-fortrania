using Fortrania.Syntax;

namespace Fortrania.Analysis;

/// <summary>
/// Works out the type of an expression of one program unit, checking on the
/// way that every operator and function is given operands it can take.
/// </summary>
internal sealed class ExpressionTyper
{
    private readonly SymbolTable _table;
    private readonly Dictionary<string, int> _statementFunctionArguments;

    /// <summary>Initializes a new instance of the <see cref="ExpressionTyper"/> class.</summary>
    /// <param name="table">The names of the program unit the expressions belong to.</param>
    public ExpressionTyper(SymbolTable table)
    {
        ArgumentNullException.ThrowIfNull(table);

        _table = table;
        _statementFunctionArguments = table.StatementFunctions
            .Select(function => (Expression.Reference)((Statement.Assignment)function.Statement).Target)
            .ToDictionary(target => target.Identifier, target => target.Arguments.Count, StringComparer.Ordinal);
    }

    /// <summary>Works out the type of <paramref name="expression"/>.</summary>
    /// <param name="expression">An expression of the program unit.</param>
    /// <param name="line">The line its statement starts on, for an error message.</param>
    /// <param name="includeFile">The include file that line is in, or <see langword="null"/>.</param>
    /// <returns>The type of the expression's value.</returns>
    /// <exception cref="FortranAnalysisException">
    /// An operand has a type its operator or function cannot take, a name is
    /// not a value, or an array or function is given the wrong number of
    /// subscripts or arguments.
    /// </exception>
    public DataType ResolveType(Expression expression, int line, string? includeFile = null)
    {
        ArgumentNullException.ThrowIfNull(expression);
        return ResolveType(expression, new SourceLocation(line, includeFile));
    }

    internal DataType ResolveType(Expression expression, SourceLocation at) => expression switch
    {
        Expression.Literal { Kind: { } kind } => throw at.Error($"A number of the kind {kind} stands where a kind is not handled yet."),
        Expression.Literal literal => literal.Type,
        Expression.ComplexLiteral complex => ResolveComplexLiteralType(complex, at),
        Expression.Name name => ResolveNameType(name, at),
        Expression.Reference reference => ResolveReferenceType(reference, at),
        Expression.Substring substring => ResolveSubstringType(substring, at),
        Expression.Unary unary => ResolveUnaryType(unary, at),
        Expression.Binary binary => ResolveBinaryType(binary, at),
        Expression.Parenthesized parenthesized => ResolveType(parenthesized.Inner, at),
        Expression.NamedArgument named => throw at.Error($"An argument given by name, {named.Keyword}=, is not handled yet, but for the kind of a conversion."),
        Expression.Range => throw at.Error("A section of an array stands where it is not handled yet."),
        Expression.ImpliedDo => throw at.Error("An implied DO stands where it is not handled yet; it is taken among the values of an array constructor."),
        Expression.ArrayConstructor => throw at.Error("An array constructor stands where it is not handled yet; it is taken in an assignment over arrays and as an argument of a CALL."),
        _ => throw new ArgumentOutOfRangeException(nameof(expression)),
    };

    /// <summary>
    /// Types an actual argument, which unlike any other expression may be the
    /// bare name of a procedure; that has no type and gives <see langword="null"/>.
    /// It may also be a section of an array of one dimension, going by
    /// ones, where a procedure the language supplies takes an array: that
    /// has the type of its elements. Every other section given to a
    /// procedure is written as FORTRAN 77 has it before anything is typed.
    /// </summary>
    internal DataType? ResolveArgumentType(Expression argument, SourceLocation at)
    {
        var sectioned = argument switch
        {
            Expression.Substring { Target: Expression.Name of } => of.Identifier,
            Expression.Reference { Arguments: [Expression.Range] } reference => reference.Identifier,
            _ => null,
        };
        if (sectioned is not null && _table.Find(sectioned) is { Kind: SymbolKind.Variable, Dimensions.Count: 1, Type: { } elements })
        {
            return elements.Type;
        }

        if (argument is Expression.Name name
            && Find(name.Identifier, at).Kind is not (SymbolKind.Variable or SymbolKind.Constant or SymbolKind.StatementFunction))
        {
            return null;
        }

        return ResolveType(argument, at);
    }

    private static string Describe(DataType type) => type switch
    {
        DataType.Integer => "an integer",
        DataType.Integer8 => "an integer of 64 bits",
        DataType.Real => "a real",
        DataType.DoublePrecision => "a double precision value",
        DataType.Complex => "a complex value",
        DataType.DoubleComplex => "a double precision complex value",
        DataType.Logical => "a logical value",
        _ => "a character value",
    };

    private Symbol Find(string name, SourceLocation at) =>
        _table.Find(name) ?? throw at.Error($"{name} is not a name of this program unit.");

    private DataType ResolveNameType(Expression.Name name, SourceLocation at)
    {
        var symbol = Find(name.Identifier, at);
        if (symbol.Kind is not (SymbolKind.Variable or SymbolKind.Constant))
        {
            throw at.Error($"{symbol.Name} is used as a value, and it is not a variable or a constant.");
        }

        return symbol.Type!.Type;
    }

    private DataType ResolveReferenceType(Expression.Reference reference, SourceLocation at)
    {
        var symbol = Find(reference.Identifier, at);
        var count = reference.Arguments.Count;

        switch (symbol.Kind)
        {
            case SymbolKind.Variable when symbol.IsArray:
                if (count != symbol.Dimensions.Count)
                {
                    throw at.Error($"{symbol.Name} has {symbol.Dimensions.Count} dimensions and is given {count} subscripts.");
                }

                foreach (var subscript in reference.Arguments)
                {
                    ExpectWhole(subscript, $"A subscript of {symbol.Name}", at);
                }

                return symbol.Type!.Type;

            case SymbolKind.StatementFunction:
                if (count != _statementFunctionArguments[symbol.Name])
                {
                    throw at.Error($"{symbol.Name} takes {_statementFunctionArguments[symbol.Name]} arguments and is given {count}.");
                }

                foreach (var argument in reference.Arguments)
                {
                    ResolveType(argument, at);
                }

                return symbol.Type!.Type;

            case SymbolKind.ExternalFunction:
                foreach (var argument in reference.Arguments)
                {
                    ResolveArgumentType(argument, at);
                }

                return symbol.Type!.Type;

            case SymbolKind.IntrinsicFunction:
                return ResolveIntrinsicType(reference, at);

            default:
                throw at.Error($"{symbol.Name} is given arguments or subscripts, and it is neither an array nor a function.");
        }
    }

    private DataType ResolveIntrinsicType(Expression.Reference reference, SourceLocation at)
    {
        var intrinsic = Intrinsics.Find(reference.Identifier)!;
        var count = reference.Arguments.Count;

        // MAXVAL and its like stand here only as the runtime takes them,
        // every other form worked out before the statement; one given no
        // array was not.
        if (Intrinsics.IsOverArray(intrinsic.Name) && count != intrinsic.MinimumArguments)
        {
            throw at.Error($"{intrinsic.Name} is taken of an array, a section of one or an expression of arrays.");
        }

        if (count < intrinsic.MinimumArguments || count > intrinsic.MaximumArguments)
        {
            throw at.Error($"{intrinsic.Name} is given {count} arguments, which it cannot take.");
        }

        // A function over arrays is worked out before the statement that
        // has it, as the loops over its argument. One still standing here
        // is given the type of what it gives, and refused where it is
        // written: a unit of FORTRAN 77 may mean a procedure of its own by
        // the name, which the translation then asks it to say.
        if (Intrinsics.IsWorkedOutBefore(intrinsic.Name))
        {
            return intrinsic.Result ?? ResolveType(reference.Arguments[0] is Expression.NamedArgument named ? named.Value : reference.Arguments[0], at);
        }

        // What it gives is an array, which is taken only where a
        // statement over arrays has room for one.
        if (intrinsic.Name == "TRANSFER")
        {
            // Of one value read as another it gives one value, of the
            // type of its second argument, whose value is not looked at.
            if (count == 2
                && !(reference.Arguments[0] is Expression.Name whole && _table.Find(whole.Identifier) is { IsArray: true })
                && ResolveType(reference.Arguments[0], at) is var read
                && ResolveType(reference.Arguments[1], at) is var given
                && read.IsNumeric()
                && given.IsNumeric())
            {
                return given;
            }

            throw at.Error("TRANSFER stands where it is not handled yet; it is taken of one number read as another, in an assignment over arrays and as an argument of a CALL.");
        }

        // One that asks about an array takes it whole, of any type.
        if (ArrayInquiry.Contains(intrinsic.Name))
        {
            return ResolveInquiryType(reference, at);
        }

        var first = ResolveType(reference.Arguments[0], at);
        if (Array.IndexOf(intrinsic.Accepts, first) < 0)
        {
            throw at.Error($"{intrinsic.Name} is given {Describe(first)}, which it cannot take.");
        }

        // A function over a section has the section's first element,
        // and after it two whole numbers that say where the rest lie.
        if (Intrinsics.IsOverArray(intrinsic.Name))
        {
            Expect(reference.Arguments[1], DataType.Integer, $"The number of elements {intrinsic.Name} looks at", at);
            Expect(reference.Arguments[2], DataType.Integer, $"The distance between the elements {intrinsic.Name} looks at", at);
            return intrinsic.Result ?? first;
        }

        // The third argument of a search through text says whether it
        // goes from the back.
        if (intrinsic.Name is "INDEX" or "SCAN" or "VERIFY" && count == 3)
        {
            Expect(reference.Arguments[2], DataType.Logical, $"Whether {intrinsic.Name} searches from the back", at);
            count = 2;
        }

        // The third argument of MERGE says which of the two it gives.
        if (intrinsic.Name == "MERGE")
        {
            Expect(reference.Arguments[2], DataType.Logical, "What MERGE chooses by", at);
            count = 2;
        }

        // A place among the bits, or how many, is a whole number of
        // either size whatever the number the bits are of.
        var takesPlaces = intrinsic.Name is "ISHFT" or "ISHFTC" or "IBITS" or "BTEST" or "IBSET" or "IBCLR";

        // The two parts of a complex value are each converted to the
        // precision of what is made, so they need not be of one type.
        var makesComplex = intrinsic.Name is "CMPLX" or "DCMPLX" or "COMPLEX";
        var isWide = first == DataType.DoublePrecision;

        // The generic MAX, MIN and MOD take whole numbers of two sizes,
        // or reals of two precisions, and give the wider: an extension
        // in wide use, which the language's own rule of one kind forbids.
        var widens = intrinsic.Name is "MAX" or "MIN" or "MOD";
        var widest = first;
        for (var index = 1; index < count; index++)
        {
            var next = ResolveType(reference.Arguments[index], at);
            isWide |= next == DataType.DoublePrecision;
            var isPart = makesComplex && !first.IsComplex() && !next.IsComplex() && Array.IndexOf(intrinsic.Accepts, next) >= 0;
            var isOtherKind = widens && Array.IndexOf(intrinsic.Accepts, next) >= 0 && next.IsInteger() == first.IsInteger();
            if (next != first && !(takesPlaces && next.IsInteger()) && !isPart && !isOtherKind)
            {
                throw at.Error($"The arguments of {intrinsic.Name} differ in type: {Describe(first)} and {Describe(next)}.");
            }

            if (isOtherKind && next > widest)
            {
                widest = next;
            }
        }

        if (widens)
        {
            return widest;
        }

        // COMPLEX, an extension in wide use, gives a complex value of the
        // precision of its parts: of double precision where either is.
        if (intrinsic.Name == "COMPLEX")
        {
            return isWide ? DataType.DoubleComplex : DataType.Complex;
        }

        // The generic functions that give a part of a complex value, or its
        // size, give it in the precision of that value.
        if (first.IsComplex() && intrinsic.Name is "ABS" or "AIMAG" or "IMAG" or "REAL")
        {
            return first == DataType.Complex ? DataType.Real : DataType.DoublePrecision;
        }

        return intrinsic.Result ?? first;
    }

    // ALLOCATED is a logical value, and the rest whole numbers. The
    // statements over arrays have SHAPE, and a bound with no dimension,
    // written out before this is asked, where an array has room.
    private DataType ResolveInquiryType(Expression.Reference reference, SourceLocation at)
    {
        var name = reference.Identifier;
        var (array, dimension) = ArrayInquiry.GetArguments(reference, at);
        var symbol = ArrayInquiry.FindArray(_table, array, name, at);
        if (name == "ALLOCATED")
        {
            return symbol.IsAllocatable ? DataType.Logical : throw at.Error($"ALLOCATED is asked of {symbol.Name}, which is not an allocatable array.");
        }

        if (!ArrayInquiry.GivesOneValue(reference))
        {
            throw at.Error($"{name} with no dimension gives an array, which stands where an array is not handled yet; it is taken in an assignment over arrays and as an argument of a CALL.");
        }

        if (dimension is null)
        {
            return symbol.Dimensions[^1].Upper is null && name == "SIZE"
                ? throw at.Error($"SIZE is asked of {symbol.Name} whole, and the language gives no size to an array whose last dimension is *.")
                : DataType.Integer;
        }

        Expect(dimension, DataType.Integer, $"The dimension {name} is asked of", at);
        if (dimension is Expression.Literal literal && int.TryParse(literal.Text, out var number))
        {
            if (number < 1 || number > symbol.Dimensions.Count)
            {
                throw at.Error($"{name} is asked of dimension {number} of {symbol.Name}, which has {symbol.Dimensions.Count}.");
            }

            if (name != "LBOUND" && number == symbol.Dimensions.Count && symbol.Dimensions[^1].Upper is null)
            {
                throw at.Error($"{name} is asked of the last dimension of {symbol.Name}, which is *, and the language gives it no upper bound.");
            }
        }

        return DataType.Integer;
    }

    private DataType ResolveSubstringType(Expression.Substring substring, SourceLocation at)
    {
        Expect(substring.Target, DataType.Character, "What a substring is taken of", at);

        if (substring.First is not null)
        {
            Expect(substring.First, DataType.Integer, "The start of a substring", at);
        }

        if (substring.Last is not null)
        {
            Expect(substring.Last, DataType.Integer, "The end of a substring", at);
        }

        return DataType.Character;
    }

    private DataType ResolveUnaryType(Expression.Unary unary, SourceLocation at)
    {
        var operand = ResolveType(unary.Operand, at);

        if (unary.Operator == UnaryOperator.Not)
        {
            return operand == DataType.Logical
                ? DataType.Logical
                : throw at.Error($".NOT. is applied to {Describe(operand)}.");
        }

        return operand.IsNumeric()
            ? operand
            : throw at.Error($"A sign is applied to {Describe(operand)}.");
    }

    private DataType ResolveBinaryType(Expression.Binary binary, SourceLocation at)
    {
        var left = ResolveType(binary.Left, at);
        var right = ResolveType(binary.Right, at);

        FortranAnalysisException Mismatch() =>
            at.Error($"{binary.Operator} cannot combine {Describe(left)} with {Describe(right)}.");

        switch (binary.Operator)
        {
            case BinaryOperator.Add or BinaryOperator.Subtract or BinaryOperator.Multiply or BinaryOperator.Divide or BinaryOperator.Power:
                return Promote(left, right) ?? throw Mismatch();

            case BinaryOperator.Concatenate:
                return left == DataType.Character && right == DataType.Character ? DataType.Character : throw Mismatch();

            case BinaryOperator.Equal or BinaryOperator.NotEqual:
                return (left == DataType.Character && right == DataType.Character) || Promote(left, right) is not null
                    ? DataType.Logical
                    : throw Mismatch();

            case BinaryOperator.LessThan or BinaryOperator.LessOrEqual or BinaryOperator.GreaterThan or BinaryOperator.GreaterOrEqual:
                var ordered = (left == DataType.Character && right == DataType.Character)
                    || (Promote(left, right) is { } common && !common.IsComplex());
                return ordered ? DataType.Logical : throw Mismatch();

            default:
                return left == DataType.Logical && right == DataType.Logical ? DataType.Logical : throw Mismatch();
        }
    }

    // The type two numeric operands are brought to, or null when they cannot
    // be combined: the later of the two as the types are listed, but that a
    // complex value and one of double precision meet as a complex value of
    // double precision, which loses nothing of either.
    private static DataType? Promote(DataType left, DataType right)
    {
        if (!left.IsNumeric() || !right.IsNumeric())
        {
            return null;
        }

        var wider = left > right ? left : right;
        var narrower = left > right ? right : left;
        return wider == DataType.Complex && narrower == DataType.DoublePrecision ? DataType.DoubleComplex : wider;
    }

    // A complex constant is of double precision where either of its parts
    // is written so, which the compilers that have that type agree on.
    private DataType ResolveComplexLiteralType(Expression.ComplexLiteral complex, SourceLocation at)
    {
        // A part that is a name is a named constant that is a number.
        bool IsDouble(Expression part) => part switch
        {
            Expression.Unary signed => IsDouble(signed.Operand),
            Expression.Name name => Find(name.Identifier, at) is { Kind: SymbolKind.Constant, Type.Type: DataType.Integer or DataType.Real or DataType.DoublePrecision } constant
                ? constant.Type.Type == DataType.DoublePrecision
                : throw at.Error($"{name.Identifier} is a part of a complex constant, and is not a named constant that is a number."),
            _ => part is Expression.Literal { Type: DataType.DoublePrecision },
        };

        return IsDouble(complex.Real) || IsDouble(complex.Imaginary) ? DataType.DoubleComplex : DataType.Complex;
    }

    // A whole number of either size, where the language takes any.
    private void ExpectWhole(Expression expression, string what, SourceLocation at)
    {
        var actual = ResolveType(expression, at);
        if (!actual.IsInteger())
        {
            throw at.Error($"{what} is {Describe(actual)}, and {Describe(DataType.Integer)} is needed.");
        }
    }

    private void Expect(Expression expression, DataType expected, string what, SourceLocation at)
    {
        var actual = ResolveType(expression, at);
        if (actual != expected)
        {
            throw at.Error($"{what} is {Describe(actual)}, and {Describe(expected)} is needed.");
        }
    }
}
