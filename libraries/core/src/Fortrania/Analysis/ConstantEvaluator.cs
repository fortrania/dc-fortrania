using System.Globalization;
using Dracocephalum.Numerics;
using Fortrania.Syntax;

namespace Fortrania.Analysis;

/// <summary>
/// Evaluates the constant expressions of one program unit: the values of
/// its named constants, and whatever is built from constants alone, such as
/// an array bound or a character length.
/// </summary>
/// <remarks>
/// It computes as the language does: a real is single precision until
/// something widens it, so <c>PARAMETER ( PI = 3.14159265358979 )</c> gives a
/// double precision <c>PI</c> only seven good digits, and an integer is 32
/// bits, with anything that does not fit an error and never a wrap.
/// </remarks>
internal sealed class ConstantEvaluator
{
    private readonly SymbolTable _table;
    private readonly Dictionary<string, Constant> _values = new(StringComparer.Ordinal);
    private readonly HashSet<string> _inProgress = new(StringComparer.Ordinal);
    private ExpressionTyper? _typer;

    /// <summary>Initializes a new instance of the <see cref="ConstantEvaluator"/> class.</summary>
    /// <param name="table">The names of the program unit the expressions belong to.</param>
    public ConstantEvaluator(SymbolTable table)
    {
        ArgumentNullException.ThrowIfNull(table);
        _table = table;
    }

    /// <summary>Evaluates <paramref name="expression"/> if it is a constant expression.</summary>
    /// <param name="expression">An expression of the program unit.</param>
    /// <param name="line">The line its statement starts on, for an error message.</param>
    /// <param name="includeFile">The include file that line is in, or <see langword="null"/>.</param>
    /// <returns>
    /// The value, or <see langword="null"/> when the expression is not
    /// constant: it reads a variable or an array element, or references a
    /// function.
    /// </returns>
    /// <exception cref="FortranAnalysisException">
    /// The expression is constant and has no value: it overflows, divides by
    /// zero, combines types that do not combine, or depends on itself.
    /// </exception>
    public Constant? TryEvaluate(Expression expression, int line, string? includeFile = null)
    {
        ArgumentNullException.ThrowIfNull(expression);
        return Evaluate(expression, new SourceLocation(line, includeFile));
    }

    /// <summary>Gives the value of a named constant, converted to the constant's own type and length.</summary>
    /// <param name="constant">A symbol of the program unit whose kind is <see cref="SymbolKind.Constant"/>.</param>
    /// <returns>The value.</returns>
    /// <exception cref="FortranAnalysisException">
    /// The expression that defines it is not constant, has no value, or has
    /// a type the constant cannot take.
    /// </exception>
    public Constant GetValue(Symbol constant)
    {
        ArgumentNullException.ThrowIfNull(constant);

        if (constant.ConstantValue is null || !ReferenceEquals(_table.Find(constant.Name), constant))
        {
            throw new ArgumentException("The symbol is not a named constant of this program unit.", nameof(constant));
        }

        if (_values.TryGetValue(constant.Name, out var known))
        {
            return known;
        }

        var at = new SourceLocation(constant.Line, constant.IncludeFile);
        if (!_inProgress.Add(constant.Name))
        {
            throw at.Error($"The value of {constant.Name} depends on itself.");
        }

        var value = Evaluate(constant.ConstantValue, at)
            ?? throw at.Error($"The value of {constant.Name} is not a constant expression.");

        var converted = Convert(value, constant, at);
        _inProgress.Remove(constant.Name);
        _values.Add(constant.Name, converted);
        return converted;
    }

    /// <summary>
    /// Gives the elements of a named constant that is an array, in the
    /// order they lie in memory, each converted to the array's type and
    /// length.
    /// </summary>
    /// <param name="array">A symbol of the program unit that is a named constant and an array.</param>
    /// <returns>As many values as the array has elements.</returns>
    /// <exception cref="FortranAnalysisException">
    /// A bound of the array is not a constant integer, or its value is not
    /// constant, has a type the array cannot take, or gives another number
    /// of elements than the array has.
    /// </exception>
    public IReadOnlyList<Constant> GetElements(Symbol array)
    {
        ArgumentNullException.ThrowIfNull(array);

        if (array.ConstantArrayValue is not { } value || !ReferenceEquals(_table.Find(array.Name), array))
        {
            throw new ArgumentException("The symbol is not a named constant of this program unit that is an array.", nameof(array));
        }

        var at = new SourceLocation(array.Line, array.IncludeFile);
        long count = 1;
        foreach (var bound in array.Dimensions)
        {
            var upper = bound.Upper is { } given ? Evaluate(given, at) as Constant.Integer : null;
            var lower = bound.Lower is { } first ? Evaluate(first, at) as Constant.Integer : new Constant.Integer(1);
            if (upper is null || lower is null)
            {
                throw at.Error($"{array.Name} is a named constant, and a bound of it is not a constant integer.");
            }

            count *= Math.Max(0, upper.Value - lower.Value + 1);
        }

        // An array written out gives its elements one after another, an
        // array written out inside it its own in their place; a single
        // value is that of every element.
        var elements = new List<Constant>();
        void Add(Expression item)
        {
            if (item is Expression.ArrayConstructor inner)
            {
                foreach (var part in inner.Items)
                {
                    Add(part);
                }

                return;
            }

            // An implied DO gives its values once for each value of its
            // variable, which are known here.
            if (item is Expression.ImpliedDo)
            {
                foreach (var part in Expand(item, at))
                {
                    Add(part);
                }

                return;
            }

            var element = Evaluate(item, at)
                ?? throw at.Error($"The value of {array.Name} is not a constant expression, or is one this translation cannot work out yet.");
            elements.Add(Convert(element, array, at));
        }

        var extents = array.Dimensions.Select(bound =>
            ((Constant.Integer)Evaluate(bound.Upper!, at)!).Value - (bound.Lower is { } first ? ((Constant.Integer)Evaluate(first, at)!).Value : 1) + 1).ToList();
        switch (value)
        {
            // An array written out has one dimension, and is given as it is
            // to an array of one.
            case Expression.ArrayConstructor when extents.Count > 1:
                throw at.Error($"{array.Name} has {extents.Count} dimensions, and its value is an array of one: RESHAPE gives it their shape.");

            case Expression.ArrayConstructor:
                Add(value);
                break;

            // RESHAPE lays the elements of an array written out over the
            // shape it is given, in the order they lie in memory, and takes
            // as many as the shape holds.
            case Expression.Reference { Identifier: "RESHAPE" } reshape:
                var arguments = IntrinsicArguments.Match(reshape, IntrinsicArguments.OfReshape, at);
                if (arguments.Count != 2
                    || arguments.GetValueOrDefault("SOURCE") is not Expression.ArrayConstructor source
                    || arguments.GetValueOrDefault("SHAPE") is not Expression.ArrayConstructor shape)
                {
                    throw at.Error($"The value of {array.Name} is RESHAPE of something else than an array written out and its shape, which is not translated yet.");
                }

                var asked = shape.Items.Select(item => Evaluate(item, at) as Constant.Integer).ToList();
                if (asked.Any(extent => extent is null) || !asked.Select(extent => extent!.Value).SequenceEqual(extents.Select(extent => Math.Max(0, extent))))
                {
                    throw at.Error($"The shape RESHAPE gives the value of {array.Name} is not the array's own.");
                }

                Add(source);
                if (elements.Count < count)
                {
                    throw at.Error($"{array.Name} has {count} elements, and RESHAPE is given {elements.Count}.");
                }

                elements.RemoveRange((int)count, elements.Count - (int)count);
                break;

            default:
                Add(value);
                elements.AddRange(Enumerable.Repeat(elements[0], (int)Math.Max(0, count - 1)));
                break;
        }

        if (elements.Count != count)
        {
            throw at.Error($"{array.Name} has {count} elements, and its value gives {elements.Count}.");
        }

        // A length taken from the value is the same for every element.
        if (elements.OfType<Constant.Character>().Select(text => text.Value.Length).Distinct().Skip(1).Any())
        {
            throw at.Error($"The values of {array.Name} are of different lengths, and an array's elements are of one.");
        }

        return elements;
    }

    /// <summary>
    /// Gives the values an implied DO among those of an array written out
    /// comes to, where its variable takes values known when translating:
    /// each value it gives, once for each of them, with the variable
    /// written as the number it is at that turn. Any other value is given
    /// as it is.
    /// </summary>
    /// <param name="value">A value of an array written out.</param>
    /// <param name="at">Where it stands.</param>
    /// <returns>The values, in the order the array has them.</returns>
    /// <exception cref="FortranAnalysisException">The first value, the last or the step of the variable is no whole number known when translating, or the step is nothing.</exception>
    public IReadOnlyList<Expression> Expand(Expression value, SourceLocation at)
    {
        if (value is not Expression.ImpliedDo loop)
        {
            return [value];
        }

        long Get(Expression bound) => Evaluate(bound, at) switch
        {
            Constant.Integer whole => whole.Value,
            Constant.Integer8 whole => whole.Value,
            _ => throw at.Error($"The values {loop.Variable} takes in an implied DO are whole numbers known when translating, where the array it stands in is a constant or a first value."),
        };

        var first = Get(loop.First);
        var last = Get(loop.Last);
        var step = loop.Step is null ? 1 : Get(loop.Step);
        if (step == 0)
        {
            throw at.Error($"The step of {loop.Variable} in an implied DO is nothing.");
        }

        var values = new List<Expression>();
        for (var turn = first; step > 0 ? turn <= last : turn >= last; turn += step)
        {
            // A number below nothing is written with its sign, in
            // parentheses, so that it stands in any expression.
            var size = new Expression.Literal(DataType.Integer, Math.Abs(turn).ToString(CultureInfo.InvariantCulture));
            Expression written = turn < 0 ? new Expression.Parenthesized(new Expression.Unary(UnaryOperator.Minus, size)) : size;
            foreach (var given in loop.Items)
            {
                values.AddRange(Expand(ImpliedDoValues.Substitute(given, loop.Variable, written), at));
            }
        }

        return values;
    }

    private static Constant ParseLiteral(Expression.Literal literal, SourceLocation at)
    {
        var text = literal.Text;
        switch (literal.Type)
        {
            case DataType.Integer:
                return new Constant.Integer(ToInteger(ParseInteger(text, at), at));

            case DataType.Integer8:
                return new Constant.Integer8(ParseInteger(text, at));

            case DataType.Real:
                var single = float.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
                return float.IsFinite(single) ? new Constant.Real(single) : throw at.Error($"{text} is too large for a real.");

            case DataType.DoublePrecision:
                var wide = double.Parse(text.Replace('D', 'E'), NumberStyles.Float, CultureInfo.InvariantCulture);
                return double.IsFinite(wide) ? new Constant.DoublePrecision(wide) : throw at.Error($"{text} is too large for a double precision value.");

            case DataType.Logical:
                return new Constant.Logical(text is ".TRUE.");

            case DataType.Character:
                // The delimiter is doubled to stand for itself inside.
                var delimiter = text[..1];
                return new Constant.Character(text[1..^1].Replace(delimiter + delimiter, delimiter, StringComparison.Ordinal)) { IsHollerith = literal.IsHollerith };

            default:
                throw at.Error($"A constant of type {literal.Type} is not supported yet.");
        }
    }

    private static long ParseInteger(string text, SourceLocation at) =>
        long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
            ? value
            : throw at.Error($"{text} is too large for an integer.");

    private static int ToInteger(long value, SourceLocation at) =>
        value is >= int.MinValue and <= int.MaxValue
            ? (int)value
            : throw at.Error($"{value.ToString(CultureInfo.InvariantCulture)} does not fit in an integer.");

    // Conversion to integer drops the fraction, toward zero.
    private static int ToInteger(double value, SourceLocation at)
    {
        var truncated = Math.Truncate(value);
        return truncated is >= int.MinValue and <= int.MaxValue
            ? (int)truncated
            : throw at.Error($"{value.ToString(CultureInfo.InvariantCulture)} does not fit in an integer.");
    }

    private static double ToDouble(Constant value) => value switch
    {
        Constant.Integer integer => integer.Value,
        Constant.Integer8 integer => integer.Value,
        Constant.Real real => real.Value,
        Constant.DoublePrecision wide => wide.Value,
        _ => throw new ArgumentOutOfRangeException(nameof(value)),
    };

    // A whole number of either size as one of 64 bits, and nothing for
    // any other value.
    private static long? ToWhole(Constant value) => value switch
    {
        Constant.Integer integer => integer.Value,
        Constant.Integer8 integer => integer.Value,
        _ => null,
    };

    private static bool IsNumeric(Constant value) => value is Constant.Integer or Constant.Integer8 or Constant.Real or Constant.DoublePrecision;

    private static bool IsComplex(Constant value) => value is Constant.Complex or Constant.DoubleComplex;

    private static Constant Negate(Constant value, SourceLocation at) => value switch
    {
        Constant.Integer integer => new Constant.Integer(ToInteger(-(long)integer.Value, at)),
        Constant.Integer8 integer => new Constant.Integer8(ToInteger8(-(Int128)integer.Value, at)),
        Constant.Real real => new Constant.Real(-real.Value),
        Constant.DoublePrecision wide => new Constant.DoublePrecision(-wide.Value),
        Constant.Complex complex => new Constant.Complex(-complex.RealPart, -complex.ImaginaryPart),
        Constant.DoubleComplex complex => new Constant.DoubleComplex(-complex.RealPart, -complex.ImaginaryPart),
        _ => throw at.Error($"A sign is applied to a value of type {value.Type}."),
    };

    private static Constant Arithmetic(BinaryOperator op, Constant left, Constant right, SourceLocation at)
    {
        if (left is Constant.Integer a && right is Constant.Integer b)
        {
            return new Constant.Integer(ToInteger(IntegerArithmetic(op, a.Value, b.Value, at), at));
        }

        // Two whole numbers of which one is of 64 bits give one of 64.
        if (ToWhole(left) is { } wideLeft && ToWhole(right) is { } wideRight)
        {
            return new Constant.Integer8(ToInteger8(WideArithmetic(op, wideLeft, wideRight, at), at));
        }

        if (left is Constant.DoublePrecision || right is Constant.DoublePrecision)
        {
            var x = ToDouble(left);
            var y = ToDouble(right);
            var result = op switch
            {
                BinaryOperator.Add => x + y,
                BinaryOperator.Subtract => x - y,
                BinaryOperator.Multiply => x * y,
                BinaryOperator.Divide => y != 0 ? x / y : throw at.Error("A constant expression divides by zero."),
                _ => Math.Pow(x, y),
            };
            return double.IsFinite(result)
                ? new Constant.DoublePrecision(result)
                : throw at.Error("A constant expression has no double precision value: it overflows or is undefined.");
        }
        else
        {
            // Single precision, computed in single precision. A power is the
            // exception: it is worked out wider and rounded once.
            var x = (float)ToDouble(left);
            var y = (float)ToDouble(right);
            var result = op switch
            {
                BinaryOperator.Add => x + y,
                BinaryOperator.Subtract => x - y,
                BinaryOperator.Multiply => x * y,
                BinaryOperator.Divide => y != 0 ? x / y : throw at.Error("A constant expression divides by zero."),
                _ => (float)Math.Pow(x, y),
            };
            return float.IsFinite(result)
                ? new Constant.Real(result)
                : throw at.Error("A constant expression has no real value: it overflows or is undefined.");
        }
    }

    private static long ToInteger8(Int128 value, SourceLocation at) =>
        value >= long.MinValue && value <= long.MaxValue
            ? (long)value
            : throw at.Error($"{value.ToString(CultureInfo.InvariantCulture)} does not fit in an integer of 64 bits.");

    // The arithmetic of whole numbers of 64 bits, worked out wider so
    // that what does not fit is seen.
    private static Int128 WideArithmetic(BinaryOperator op, long left, long right, SourceLocation at)
    {
        switch (op)
        {
            case BinaryOperator.Add:
                return (Int128)left + right;
            case BinaryOperator.Subtract:
                return (Int128)left - right;
            case BinaryOperator.Multiply:
                return (Int128)left * right;
            case BinaryOperator.Divide:
                return right != 0 ? (Int128)left / right : throw at.Error("A constant expression divides by zero.");
        }

        if (right < 0)
        {
            return left switch
            {
                0 => throw at.Error("A constant expression raises zero to a negative power."),
                1 => 1,
                -1 => right % 2 == 0 ? 1 : -1,
                _ => 0,
            };
        }

        Int128 power = 1;
        for (var count = 0L; count < right; count++)
        {
            power *= left;
            if (power > long.MaxValue || power < long.MinValue)
            {
                throw at.Error("A constant expression has no value of 64 bits: it overflows.");
            }
        }

        return power;
    }

    private static long IntegerArithmetic(BinaryOperator op, int left, int right, SourceLocation at)
    {
        switch (op)
        {
            case BinaryOperator.Add:
                return (long)left + right;
            case BinaryOperator.Subtract:
                return (long)left - right;
            case BinaryOperator.Multiply:
                return (long)left * right;
            case BinaryOperator.Divide:
                // Integer division drops the remainder, toward zero.
                return right != 0 ? (long)left / right : throw at.Error("A constant expression divides by zero.");
        }

        // A negative power of an integer is the reciprocal with its fraction
        // dropped: zero, unless the base is one or minus one.
        if (right < 0)
        {
            return left switch
            {
                0 => throw at.Error("A constant expression raises zero to a negative power."),
                1 => 1,
                -1 => right % 2 == 0 ? 1 : -1,
                _ => 0,
            };
        }

        long power = 1;
        for (var count = 0; count < right; count++)
        {
            power *= left;
            if (power is < int.MinValue or > int.MaxValue)
            {
                throw at.Error($"{left.ToString(CultureInfo.InvariantCulture)} ** {right.ToString(CultureInfo.InvariantCulture)} does not fit in an integer.");
            }
        }

        return power;
    }

    private static bool Compare(BinaryOperator op, Constant left, Constant right, SourceLocation at)
    {
        int order;
        if (left is Constant.Character a && right is Constant.Character b)
        {
            // The shorter one counts as padded with blanks.
            var length = Math.Max(a.Value.Length, b.Value.Length);
            order = string.CompareOrdinal(a.Value.PadRight(length), b.Value.PadRight(length));
        }
        else if (IsNumeric(left) && IsNumeric(right))
        {
            order = left is Constant.Integer x && right is Constant.Integer y
                ? x.Value.CompareTo(y.Value)
                : left is Constant.DoublePrecision || right is Constant.DoublePrecision
                    ? ToDouble(left).CompareTo(ToDouble(right))
                    : ((float)ToDouble(left)).CompareTo((float)ToDouble(right));
        }
        else
        {
            throw Mismatch(op, left, right, at);
        }

        return op switch
        {
            BinaryOperator.Equal => order == 0,
            BinaryOperator.NotEqual => order != 0,
            BinaryOperator.LessThan => order < 0,
            BinaryOperator.LessOrEqual => order <= 0,
            BinaryOperator.GreaterThan => order > 0,
            _ => order >= 0,
        };
    }

    private static FortranAnalysisException Mismatch(BinaryOperator op, Constant left, Constant right, SourceLocation at) =>
        at.Error($"{op} cannot combine a value of type {left.Type} with one of type {right.Type}.");

    private Constant? Evaluate(Expression expression, SourceLocation at)
    {
        switch (expression)
        {
            case Expression.Literal literal:
                return ParseLiteral(literal, at);

            case Expression.ComplexLiteral complex:
                var real = Evaluate(complex.Real, at)!;
                var imaginary = Evaluate(complex.Imaginary, at)!;
                return real is Constant.DoublePrecision || imaginary is Constant.DoublePrecision
                    ? new Constant.DoubleComplex(ToDouble(real), ToDouble(imaginary))
                    : new Constant.Complex((float)ToDouble(real), (float)ToDouble(imaginary));

            case Expression.Name name:
                return _table.Find(name.Identifier) is { Kind: SymbolKind.Constant } symbol ? GetValue(symbol) : null;

            case Expression.Parenthesized parenthesized:
                return Evaluate(parenthesized.Inner, at);

            // The most negative integer has no positive counterpart, so its
            // digits are read together with the sign.
            case Expression.Unary { Operator: UnaryOperator.Minus, Operand: Expression.Literal { Type: DataType.Integer } digits }:
                return new Constant.Integer(ToInteger(-ParseInteger(digits.Text, at), at));

            case Expression.Unary unary:
                return Evaluate(unary.Operand, at) switch
                {
                    null => null,
                    var operand when unary.Operator == UnaryOperator.Minus => Negate(operand, at),
                    var operand when unary.Operator == UnaryOperator.Plus && (IsNumeric(operand) || IsComplex(operand)) => operand,
                    Constant.Logical logical when unary.Operator == UnaryOperator.Not => new Constant.Logical(!logical.Value),
                    var operand => throw at.Error($"{unary.Operator} is applied to a value of type {operand.Type}."),
                };

            case Expression.Binary binary:
                var left = Evaluate(binary.Left, at);
                var right = Evaluate(binary.Right, at);

                // Complex arithmetic is the runtime's, held to the reference
                // compiler's bits, and is not done a second time here: an
                // expression that has it is worked out when the program runs.
                return left is null || right is null || IsComplex(left) || IsComplex(right)
                    ? null
                    : Combine(binary.Operator, left, right, at);

            // A function that asks about a type has an answer without its
            // argument's value. The typer checks the reference first, so
            // that a type the function does not take is its error to give.
            case Expression.Reference reference when NumericInquiry.Contains(reference.Identifier)
                && _table.Find(reference.Identifier) is { Kind: SymbolKind.IntrinsicFunction }:
                _typer ??= new ExpressionTyper(_table);
                _typer.ResolveType(reference, at);
                return NumericInquiry.Evaluate(reference.Identifier, _typer.ResolveType(reference.Arguments[0], at));

            // A function of the language over constants is a constant,
            // as Fortran 90 has it, for the functions whose value here is
            // the one a compiler works out: conversions, rounding to a
            // whole number, the square root, and the largest and smallest.
            case Expression.Reference reference when _table.Find(reference.Identifier) is { Kind: SymbolKind.IntrinsicFunction }:
                var arguments = new List<Constant>();
                foreach (var argument in reference.Arguments)
                {
                    if (Evaluate(argument, at) is not { } value || !IsNumeric(value))
                    {
                        return null;
                    }

                    arguments.Add(value);
                }

                return Fold(reference.Identifier, arguments, at);

            default:
                // An array element, a substring or any other function
                // reference.
                return null;
        }
    }

    // What a function of the language gives for constants, or nothing for
    // a function that is not worked out here.
    private static Constant? Fold(string name, List<Constant> arguments, SourceLocation at)
    {
        if (arguments.Count == 0)
        {
            return null;
        }

        var first = arguments[0];
        switch (name, arguments.Count)
        {
            case ("REAL" or "FLOAT" or "SNGL", 1):
                return new Constant.Real((float)ToDouble(first));
            case ("DBLE", 1):
                return new Constant.DoublePrecision(ToDouble(first));
            case ("INT" or "IFIX" or "IDINT", 1):
                return new Constant.Integer(ToInteger((long)Math.Truncate(ToDouble(first)), at));

            // The character at a place in ASCII, the collating sequence
            // here; one outside it has no constant.
            case ("CHAR" or "ACHAR", 1) when first is Constant.Integer { Value: >= 0 and <= 127 } place:
                return new Constant.Character(((char)place.Value).ToString());
            case ("FLOOR", 1):
                return new Constant.Integer(ToInteger((long)Math.Floor(ToDouble(first)), at));
            case ("CEILING", 1):
                return new Constant.Integer(ToInteger((long)Math.Ceiling(ToDouble(first)), at));
            case ("SQRT" or "DSQRT", 1):
                return first switch
                {
                    Constant.Real real => new Constant.Real(MathF.Sqrt(real.Value)),
                    Constant.DoublePrecision wide => new Constant.DoublePrecision(Math.Sqrt(wide.Value)),
                    _ => null,
                };

            // The sine and the cosine in double precision are the
            // runtime's own, rounded correctly: worked out here by the
            // routine the program would call, a constant is the bits the
            // program would have, on every system. In single precision
            // they are each system's, and are not worked out here.
            case ("SIN" or "DSIN", 1) when first is Constant.DoublePrecision angle:
                return new Constant.DoublePrecision(ElementaryFunctions.Sin(angle.Value));
            case ("COS" or "DCOS", 1) when first is Constant.DoublePrecision angle:
                return new Constant.DoublePrecision(ElementaryFunctions.Cos(angle.Value));
            case ("SIN", 1) when first is Constant.Real angle:
                return new Constant.Real(ElementaryFunctionsF.Sin(angle.Value));
            case ("COS", 1) when first is Constant.Real angle:
                return new Constant.Real(ElementaryFunctionsF.Cos(angle.Value));
            case ("TAN", 1) when first is Constant.Real angle && float.IsFinite(ElementaryFunctionsF.Tan(angle.Value)):
                return new Constant.Real(ElementaryFunctionsF.Tan(angle.Value));

            // The gamma function is rounded correctly in both precisions,
            // so it is worked out here too. Where it has no number to
            // give, at nothing, at a whole number below, and past the
            // largest number, it is no constant.
            case ("GAMMA", 1) when first is Constant.DoublePrecision wide && double.IsFinite(SpecialFunctions.Gamma(wide.Value)):
                return new Constant.DoublePrecision(SpecialFunctions.Gamma(wide.Value));
            case ("GAMMA", 1) when first is Constant.Real real && float.IsFinite(SpecialFunctionsF.Gamma(real.Value)):
                return new Constant.Real(SpecialFunctionsF.Gamma(real.Value));

            // And so is the logarithm of its size, which has no number
            // to give at nothing and at a whole number below.
            case ("LOG_GAMMA", 1) when first is Constant.DoublePrecision wide && double.IsFinite(SpecialFunctions.LogGamma(wide.Value)):
                return new Constant.DoublePrecision(SpecialFunctions.LogGamma(wide.Value));
            case ("LOG_GAMMA", 1) when first is Constant.Real real && float.IsFinite(SpecialFunctionsF.LogGamma(real.Value)):
                return new Constant.Real(SpecialFunctionsF.LogGamma(real.Value));

            // And so are the error function and its complement, which
            // have a number to give of every number.
            case ("ERF", 1) when first is Constant.DoublePrecision wide:
                return new Constant.DoublePrecision(SpecialFunctions.Erf(wide.Value));
            case ("ERF", 1) when first is Constant.Real real:
                return new Constant.Real(SpecialFunctionsF.Erf(real.Value));
            case ("ERFC", 1) when first is Constant.DoublePrecision wide:
                return new Constant.DoublePrecision(SpecialFunctions.Erfc(wide.Value));
            case ("ERFC", 1) when first is Constant.Real real:
                return new Constant.Real(SpecialFunctionsF.Erfc(real.Value));
            case ("ABS", 1):
                return first switch
                {
                    Constant.Integer integer => new Constant.Integer(ToInteger(Math.Abs((long)integer.Value), at)),
                    Constant.Real real => new Constant.Real(MathF.Abs(real.Value)),
                    Constant.DoublePrecision wide => new Constant.DoublePrecision(Math.Abs(wide.Value)),
                    _ => null,
                };
            case ("MAX" or "MIN", >= 2):
                // The arguments of one type, as the function requires.
                if (arguments.Exists(argument => argument.Type != first.Type))
                {
                    return null;
                }

                var isMax = name == "MAX";
                return first switch
                {
                    Constant.Integer => new Constant.Integer(isMax
                        ? arguments.Max(argument => ((Constant.Integer)argument).Value)
                        : arguments.Min(argument => ((Constant.Integer)argument).Value)),
                    Constant.Real => new Constant.Real(isMax
                        ? arguments.Max(argument => ((Constant.Real)argument).Value)
                        : arguments.Min(argument => ((Constant.Real)argument).Value)),
                    _ => new Constant.DoublePrecision(isMax
                        ? arguments.Max(argument => ((Constant.DoublePrecision)argument).Value)
                        : arguments.Min(argument => ((Constant.DoublePrecision)argument).Value)),
                };
            default:
                return null;
        }
    }

    private static Constant Combine(BinaryOperator op, Constant left, Constant right, SourceLocation at)
    {
        switch (op)
        {
            case BinaryOperator.Add or BinaryOperator.Subtract or BinaryOperator.Multiply or BinaryOperator.Divide or BinaryOperator.Power:
                return IsNumeric(left) && IsNumeric(right) ? Arithmetic(op, left, right, at) : throw Mismatch(op, left, right, at);

            case BinaryOperator.Concatenate:
                return left is Constant.Character a && right is Constant.Character b
                    ? new Constant.Character(a.Value + b.Value)
                    : throw Mismatch(op, left, right, at);

            case BinaryOperator.And or BinaryOperator.Or or BinaryOperator.Equivalent or BinaryOperator.NotEquivalent:
                if (left is not Constant.Logical p || right is not Constant.Logical q)
                {
                    throw Mismatch(op, left, right, at);
                }

                return new Constant.Logical(op switch
                {
                    BinaryOperator.And => p.Value && q.Value,
                    BinaryOperator.Or => p.Value || q.Value,
                    BinaryOperator.Equivalent => p.Value == q.Value,
                    _ => p.Value != q.Value,
                });

            default:
                return new Constant.Logical(Compare(op, left, right, at));
        }
    }

    // What assignment does: a number takes the constant's numeric type, and
    // a character value is cut or padded with blanks to the constant's length.
    private Constant Convert(Constant value, Symbol constant, SourceLocation at)
    {
        var type = constant.Type!;

        // A complex value given to a number that is not complex is its
        // real part.
        if (type.Type is DataType.Integer or DataType.Integer8 or DataType.Real or DataType.DoublePrecision)
        {
            value = value switch
            {
                Constant.Complex complex => new Constant.Real(complex.RealPart),
                Constant.DoubleComplex complex => new Constant.DoublePrecision(complex.RealPart),
                _ => value,
            };
        }

        switch (type.Type)
        {
            case DataType.Integer when IsNumeric(value):
                return value switch
                {
                    Constant.Integer => value,
                    Constant.Integer8 wide => new Constant.Integer(ToInteger(wide.Value, at)),
                    _ => new Constant.Integer(ToInteger(ToDouble(value), at)),
                };

            case DataType.Integer8 when IsNumeric(value):
                return ToWhole(value) is { } whole
                    ? new Constant.Integer8(whole)
                    : new Constant.Integer8(ToInteger8((Int128)Math.Truncate(ToDouble(value)), at));

            case DataType.Real when IsNumeric(value):
                var single = (float)ToDouble(value);
                return float.IsFinite(single) ? new Constant.Real(single) : throw at.Error($"The value of {constant.Name} is too large for a real.");

            case DataType.DoublePrecision when IsNumeric(value):
                return new Constant.DoublePrecision(ToDouble(value));

            case DataType.Complex when IsNumeric(value):
                return new Constant.Complex((float)ToDouble(value), 0f);

            case DataType.Complex when IsComplex(value):
                return value is Constant.DoubleComplex narrowed
                    ? new Constant.Complex((float)narrowed.RealPart, (float)narrowed.ImaginaryPart)
                    : value;

            case DataType.DoubleComplex when IsNumeric(value):
                return new Constant.DoubleComplex(ToDouble(value), 0.0);

            case DataType.DoubleComplex when IsComplex(value):
                return value is Constant.Complex widened
                    ? new Constant.DoubleComplex(widened.RealPart, widened.ImaginaryPart)
                    : value;

            case DataType.Logical when value is Constant.Logical:
                return value;

            case DataType.Character when value is Constant.Character text:
                var length = GetLength(constant, text, at);
                return text.Value.Length == length
                    ? text
                    : new Constant.Character(text.Value.Length > length ? text.Value[..length] : text.Value.PadRight(length));

            default:
                throw at.Error($"{constant.Name} is of type {type.Type}, and its value is of type {value.Type}.");
        }
    }

    private int GetLength(Symbol constant, Constant.Character value, SourceLocation at)
    {
        switch (constant.Type!.Length)
        {
            // No length given means one character.
            case null:
                return 1;

            // An asterisk takes the length of the value.
            case { IsAssumed: true }:
                return value.Value.Length;

            case var given:
                var length = Evaluate(given.Value!, at) as Constant.Integer
                    ?? throw at.Error($"The length of {constant.Name} is not a constant integer.");
                return length.Value > 0
                    ? length.Value
                    : throw at.Error($"The length of {constant.Name} is not positive.");
        }
    }
}
