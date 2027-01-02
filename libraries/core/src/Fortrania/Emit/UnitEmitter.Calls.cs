using Fortrania.Analysis;
using Fortrania.Syntax;

namespace Fortrania.Emit;

/// <content>
/// Turns calls of subroutines and references to functions, the language's
/// own included, into the program tree.
/// </content>
internal sealed partial class UnitEmitter
{
    // A reference to a function of the program, as a value.
    private Code Call(Symbol function, IReadOnlyList<Expression> arguments)
    {
        // The type is the one the calling unit gives the function; the two
        // agree, or the call would not have passed the check across units.
        var type = function.Type!.Type;
        if (type == DataType.Character)
        {
            return TextCall(function, arguments);
        }

        var invocation = WrapSuspendedCall(InvocationNode(function.Name, arguments));

        return type == DataType.Logical && _options.Convention.ReturnsLogicalAsInteger
            ? new Code(new TreeExpression.Binary(TreeExpression.Operation.NotEqual, invocation, Zero), type)
            : new Code(invocation, type);
    }

    // A call of a procedure of the program. Each argument is an address;
    // where the procedure declares another type than the caller passes,
    // the pointer is cast, which is what passing by address amounts to. A
    // character argument is an address and a length, and the convention
    // says where the length goes.
    private TreeExpression InvocationNode(string name, IReadOnlyList<Expression> arguments, IEnumerable<TreeExpression>? leading = null)
    {
        _callsProcedure = true;

        // A dummy procedure is whatever was passed, and not the procedure
        // of the program that happens to have its name.
        var called = _table.Find(name);
        var through = called is { IsDummyArgument: true };

        // A procedure of the compiler's library is the context's, and takes
        // each length straight after its address whatever the convention.
        // A procedure of a module is known among all procedures by the
        // module's name and its own, whatever the unit calls it.
        var global = called?.GlobalName ?? name;
        var system = through || global != name ? null : SystemMethod(name);
        var procedure = through ? null : system is null ? FindAnywhere(global) : SystemProcedures[name].Interface;

        var addresses = new List<TreeExpression>(leading ?? []);
        var lengths = new List<TreeExpression>();
        var lengthsComeLast = system is null && _options.Convention.TextLengthsComeLast;
        var passes = new List<string>();
        var passesOnArgument = false;

        // An argument of one of the context's procedures given by its
        // name is put in its place, and one left out before the last given
        // is no address, with no length for text.
        if (system is null && arguments.Any(argument => argument is Expression.NamedArgument))
        {
            throw Unsupported($"arguments of {name} given by name, which are taken for the subroutines of the language alone");
        }

        var placed = system is not null ? PlaceArguments(name, arguments) : [.. arguments];
        if (name == "RANDOM_SEED" && system is not null && placed.Count(argument => argument is not null) > 1)
        {
            throw new SourceLocation(_line, null).Error("RANDOM_SEED is given more than one of SIZE, PUT and GET, and takes one at most.");
        }

        // The clock is read into whole numbers of either size, all of
        // one size: the runtime has a method for each, and counts more
        // finely for the wider.
        var isWideClock = false;
        if (name == "SYSTEM_CLOCK" && system is not null)
        {
            _typer ??= new ExpressionTyper(_table);
            var sizes = placed
                .Where(argument => argument is not null)
                .Select(argument => _typer.ResolveArgumentType(argument!, new SourceLocation(_line, null)))
                .Distinct()
                .ToList();
            isWideClock = sizes is [DataType.Integer8];
            if (!isWideClock && sizes.Contains(DataType.Integer8))
            {
                throw Unsupported("SYSTEM_CLOCK given whole numbers of both sizes, which it takes of one size at a time for now");
            }
        }

        for (var index = 0; index < placed.Count; index++)
        {
            var dummy = procedure is not null && index < procedure.Arguments.Count ? procedure.Arguments[index] : null;
            if (placed[index] is not { } argument)
            {
                addresses.Add(new TreeExpression.Null());
                if (dummy?.Type == DataType.Character || dummy?.Kind == DummyArgumentKind.Array)
                {
                    addresses.Add(new TreeExpression.Integer(0));
                }

                continue;
            }

            // The context's procedures take each argument of one type, and
            // an address of another would be written through as that one.
            _typer ??= new ExpressionTyper(_table);
            if (system is not null && !isWideClock && dummy?.Type is { } taken && _typer.ResolveArgumentType(argument, new SourceLocation(_line, null)) is { } given && given != taken)
            {
                throw Unsupported($"{name} given {given} for its argument {index + 1}, which it takes of {taken} alone for now");
            }

            // Those that take a real of either length have a method for
            // each, and nothing else.
            if (system is not null && name is "CPU_TIME" or "RANDOM_NUMBER"
                && _typer.ResolveArgumentType(argument, new SourceLocation(_line, null)) is { } real and not (DataType.Real or DataType.DoublePrecision))
            {
                throw new SourceLocation(_line, null).Error($"{name} is given {real}, and takes a real.");
            }

            if (system is not null && dummy is { Kind: DummyArgumentKind.Array })
            {
                var (array, count) = ToSystemArray(name, index, argument);
                addresses.Add(array);
                addresses.Add(count);
                continue;
            }

            if (argument is Expression.Name named && _table.Find(named.Identifier) is { } passed && IsProcedure(passed))
            {
                if (passed.IsDummyArgument)
                {
                    passesOnArgument = true;
                }
                else
                {
                    passes.Add(passed.GlobalName);
                }

                var (pointer, target) = PassedProcedure(passed, dummy);
                addresses.Add(pointer);
                addresses.Add(target);
                continue;
            }

            if (dummy is { Kind: not (DummyArgumentKind.Variable or DummyArgumentKind.Array) })
            {
                throw Unsupported("a value passed where a procedure is taken");
            }

            // The pointer cast to double lands on a multiple of 4, which
            // only some of the processors .NET runs on read at full speed
            // or at all for an 8-byte value.
            if (dummy?.Type == DataType.DoublePrecision
                && FindPassedVariable(argument) is { Type.Type: DataType.Integer or DataType.Real or DataType.Logical } variable)
            {
                _widened.Add(new WidenedArgument(variable.Name, name, index + 1, _line));
            }

            var (address, length) = ArgumentNode(argument, dummy?.Type);
            addresses.Add(address);
            if (length is not null)
            {
                (lengthsComeLast ? lengths : addresses).Add(length);
            }
        }

        if (through)
        {
            _callsThroughArgument = true;
            return CallThrough(called!, arguments, addresses.Concat(lengths));
        }

        // A subroutine of the language is the runtime's, given the context
        // it reads. A procedure of the compiler's library is the context's,
        // and one that ends the program says who ends it, as STOP does.
        if (system is not null && IsLanguageSubroutine(name))
        {
            return new TreeExpression.Call(Runtime(system), [new TreeExpression.Local("_context"), .. addresses]);
        }

        // EXIT ends the program as STOP does: the runtime gives the
        // exception, having written the files, and the statement throws
        // it.
        if (system is not null && name == "EXIT")
        {
            return new TreeExpression.Call(Runtime(system), [new TreeExpression.Local("_context"), .. FromHere(), .. addresses]);
        }

        if (system is not null)
        {
            return new TreeExpression.Call($"_context.{system}", addresses);
        }

        RecordCall(global, passes, passesOnArgument);

        // A procedure of another class is called on that class's
        // instance: another library's, which this one finds in the
        // context they share, or a module's, which its library holds.
        var plain = called is { Origin: { } origin } && global != name ? origin.Name : name;
        return new TreeExpression.Call($"{GetAccessPath(global)}{_options.Convention.ProcedureName(plain)}", [.. addresses, .. lengths]) { Procedure = global };
    }

    // The instance that has a procedure, as an expression: this class's
    // own where the procedure is of it.
    private TreeExpression.Local GetHolder(string global) =>
        new TreeExpression.Local(GetAccessPath(global).TrimEnd('.') is { Length: > 0 } path ? path : "this");

    // How the instance that has a procedure is reached from the class
    // being written, as what stands before the procedure's name in a
    // call; nothing for a procedure of this class.
    private string GetAccessPath(string global)
    {
        var dot = global.IndexOf('.', StringComparison.Ordinal);
        var module = dot < 0 ? null : global[..dot];
        var holder = module is null ? string.Empty : CSharpEmitter.GetModuleField(module) + ".";

        // From a module, everything but its own is reached through the
        // library it was made with. A module of another library is reached
        // as that library shows it, by the property of its name: the field
        // that holds it is the library's own.
        var library = _options.Module is null ? string.Empty : CSharpEmitter.LibraryField + ".";
        if (FindOwner(global) is { } other)
        {
            return $"{library}{other.Accessor}.{(module is null ? string.Empty : module + ".")}";
        }

        return module == _options.Module ? string.Empty : library + holder;
    }

    // Adds a call to what the method being written calls, joined with the
    // method's other calls of the same procedure.
    private void RecordCall(string name, List<string> passes, bool passesOnArgument)
    {
        if (!_calls.TryGetValue(name, out var known))
        {
            known = (new SortedSet<string>(StringComparer.Ordinal), false);
        }

        known.Passes.UnionWith(passes);
        _calls[name] = (known.Passes, known.PassesOnArgument || passesOnArgument);
    }

    private (TreeExpression Address, TreeExpression? Length) ArgumentNode(Expression argument, DataType? expected)
    {
        switch (argument)
        {
            // A character variable or a whole character array is its own
            // address already, with the length of one element.
            case Expression.Name name when _table.Find(name.Identifier) is { Kind: SymbolKind.Variable, Type.Type: DataType.Character } text:
                return (new TreeExpression.Local(IsOwnArgument(text) ? text.Name.ToCSharpLocal() : Local(text)), GetLengthNode(text));

            // An argument of a statement function is a value of the local
            // function's own, and has an address there.
            case Expression.Name name when _table.Find(name.Identifier) is { Kind: SymbolKind.Variable } own && IsOwnArgument(own):
                if (own.Type!.Type == DataType.Logical)
                {
                    throw Unsupported("a logical argument of a statement function passed on to a procedure");
                }

                return (Cast(new TreeExpression.AddressOf(new TreeExpression.Local(own.Name.ToCSharpLocal())), own.Type.Type, expected), null);

            case Expression.Name name when _table.Find(name.Identifier) is { Kind: SymbolKind.Variable } variable:
                TreeExpression local = new TreeExpression.Local(Local(variable));
                var address = variable.IsArray || variable.IsDummyArgument || IsPlaced(variable) ? local : new TreeExpression.AddressOf(local);
                return (Cast(address, variable.Type!.Type, expected), null);

            case Expression.Name name when _table.Find(name.Identifier)!.Kind != SymbolKind.Constant:
                throw Unsupported("a procedure as an argument");

            case Expression.Reference reference when _table.Find(reference.Identifier) is { Kind: SymbolKind.Variable } array:
                var element = Element(array, reference.Arguments);
                return element.Type == DataType.Character
                    ? (element.Node, element.LengthNode)
                    : (Cast(new TreeExpression.AddressOf(element.Node), element.Type, expected), null);

            // A Hollerith constant where a number or an array of numbers
            // is taken is the address of its characters and no length.
            // Blanks follow them up to a whole number of the largest
            // numbers, since the procedure reads numbers and not
            // characters.
            case Expression.Literal { IsHollerith: true } hollerith when expected is { } type && type != DataType.Character:
                var characters = HollerithValue.PadToWholeNumbers(HollerithValue.GetCharacters(hollerith));
                return (new TreeExpression.Converted($"{type.ToCSharpStorageType()}*", Text(characters).Node), null);

            default:
                var value = Value(argument);
                return value.Type == DataType.Character ? (value.Node, value.LengthNode) : (Passed(value, expected), null);
        }
    }

    // The variable whose own storage an argument passes: a variable named,
    // or the array an element names. Any other argument is a value, passed
    // in a local of the larger of the two types.
    private Symbol? FindPassedVariable(Expression argument) => argument switch
    {
        Expression.Name name => _table.Find(name.Identifier) is { Kind: SymbolKind.Variable } variable ? variable : null,
        Expression.Reference reference => _table.Find(reference.Identifier) is { Kind: SymbolKind.Variable } array ? array : null,
        _ => null,
    };

    private static TreeExpression Cast(TreeExpression address, DataType actual, DataType? expected) =>
        expected is { } type && type != DataType.Character && type.ToCSharpStorageType() != actual.ToCSharpStorageType()
            ? new TreeExpression.Converted($"{type.ToCSharpStorageType()}*", address)
            : address;

    // A value with no address of its own is stored in a local set aside
    // for it and that local's address passed. The local is as large as the
    // larger of what is passed and what the procedure declares, so that
    // the procedure reads and writes inside it whichever it takes it for.
    private TreeExpression Passed(Code value, DataType? expected)
    {
        var actual = value.Type == DataType.Logical ? DataType.Integer : value.Type;
        var declared = expected is null or DataType.Character or DataType.Complex or DataType.DoubleComplex ? actual : expected.Value;
        var slot = TakeSlot(declared.GetStorageSize() > actual.GetStorageSize() ? declared : actual);

        var address = Cast(
            new TreeExpression.AddressOf(new TreeExpression.Local(slot)),
            declared.GetStorageSize() > actual.GetStorageSize() ? declared : actual,
            actual);
        var stored = new TreeExpression.Call(Runtime("Arg"), [address, StoredNode(value, value.Type)]);
        return Cast(stored, actual, declared);
    }

    // A function the language supplies. The generic name and its specific
    // names come to the same call; C# picks the overload by the type of the
    // argument, as the generic name does.
    private Code Intrinsic(Expression.Reference reference)
    {
        // LEN alone takes a whole array, and asks nothing of its value.
        if (reference.Identifier == "LEN")
        {
            // Nor is a concatenation joined to be measured.
            var length = reference.Arguments[0] is Expression.Name name && _table.Find(name.Identifier) is { Kind: SymbolKind.Variable } measured
                ? GetLengthNode(measured)
                : MeasuredLength(reference.Arguments[0]);
            return new Code(Group(length), DataType.Integer);
        }

        if (ArrayInquiry.Contains(reference.Identifier))
        {
            return Inquiry(reference);
        }

        // TRANSFER of one number read as another is the runtime's, which
        // copies its bytes as they lie. The second argument says the type
        // and is not worked out.
        if (reference.Identifier == "TRANSFER")
        {
            _typer ??= new ExpressionTyper(_table);
            var read = Value(reference.Arguments[0]);
            var given = _typer.ResolveType(reference.Arguments[1], new SourceLocation(_line, null));
            return new Code(
                new TreeExpression.Call(Runtime($"Transfer<{read.Type.ToCSharpStorageType()}, {given.ToCSharpStorageType()}>"), [read.Node]),
                given);
        }

        // A function over a section is given where the section's first
        // element lies, and not its value.
        if (Intrinsics.IsOverArray(reference.Identifier))
        {
            var element = Value(reference.Arguments[0]);
            var method = reference.Identifier switch
            {
                "MAXLOC" => "MaxLocation",
                "MINLOC" => "MinLocation",
                "MAXVAL" => "MaxValue",
                _ => "MinValue",
            };
            return Called(
                Runtime(method),
                reference.Identifier is "MAXLOC" or "MINLOC" ? DataType.Integer : element.Type,
                new TreeExpression.AddressOf(element.Node),
                Value(reference.Arguments[1]).Node,
                Value(reference.Arguments[2]).Node);
        }

        // A function that asks about a type is its answer, and its
        // argument, which may be a whole array, is not evaluated.
        if (NumericInquiry.Contains(reference.Identifier))
        {
            var answer = _evaluator.TryEvaluate(reference, _line)!;
            return new Code(new TreeExpression.Number(answer), answer.Type);
        }

        // A function over arrays is worked out before the statement that
        // has it; one still here stands where that cannot be done.
        if (Intrinsics.IsWorkedOutBefore(reference.Identifier))
        {
            throw Unsupported($"{reference.Identifier} where it is not worked out once before its statement: in a declaration, a statement function, or the condition of an ELSE IF or a DO WHILE");
        }

        // What these do with text does not change with the blanks it ends
        // in, so ADJUSTL among their arguments moves nothing.
        Func<Expression, Code> evaluate = reference.Identifier is "TRIM" or "LEN_TRIM" or "LGE" or "LGT" or "LLE" or "LLT" ? PaddedValue : Value;
        var arguments = reference.Arguments.Select(evaluate).ToList();
        var first = arguments[0];
        if (reference.Identifier is "CMPLX" or "DCMPLX")
        {
            return MadeComplex(reference.Identifier, arguments, reference.Identifier == "CMPLX" ? DataType.Complex : DataType.DoubleComplex);
        }

        // COMPLEX is of the precision of its parts.
        if (reference.Identifier == "COMPLEX")
        {
            var isWide = arguments.Exists(argument => argument.Type == DataType.DoublePrecision);
            return MadeComplex(reference.Identifier, arguments, isWide ? DataType.DoubleComplex : DataType.Complex);
        }

        // MERGE is the one of its two values its condition says, of any
        // type the two share. Only that one is worked out, which the
        // language leaves to whoever translates it.
        if (reference.Identifier == "MERGE")
        {
            return new Code(new TreeExpression.Grouped(new TreeExpression.Conditional(arguments[2].Node, first.Node, arguments[1].Node)), first.Type);
        }

        if (first.Type.IsComplex())
        {
            return ComplexIntrinsic(reference.Identifier, first);
        }

        var library = first.Type == DataType.Real ? "MathF" : "Math";
        TreeExpression[] list = [.. arguments.Select(argument => argument.Node)];

        switch (reference.Identifier)
        {
            case "ABS" or "IABS" or "DABS":
                return Called($"{(first.Type.IsInteger() ? "Math" : library)}.Abs", first.Type, list);

            case "SQRT" or "DSQRT":
                return Library("Sqrt");
            case "EXP" or "DEXP":
                return Library("Exp");
            case "LOG" or "ALOG" or "DLOG":
                return Library("Log");
            case "LOG10" or "ALOG10" or "DLOG10":
                return Library("Log10");
            case "SIN" or "DSIN":
                return OwnWhereDouble("Sin");
            case "COS" or "DCOS":
                return OwnWhereDouble("Cos");
            case "TAN" or "DTAN":
                return Library("Tan");
            case "ASIN" or "DASIN":
                return Library("Asin");
            case "ACOS" or "DACOS":
                return Library("Acos");
            case "ATAN" or "DATAN":
                return Library("Atan");
            case "ATAN2" or "DATAN2":
                return Library("Atan2");
            case "SINH" or "DSINH":
                return Library("Sinh");
            case "COSH" or "DCOSH":
                return Library("Cosh");
            case "TANH" or "DTANH":
                return Library("Tanh");
            case "AINT" or "DINT":
                return Library("Truncate");
            case "ANINT" or "DNINT":
                return Called($"{library}.Round", first.Type, first.Node, new TreeExpression.Local("MidpointRounding.AwayFromZero"));

            case "NINT" or "IDNINT":
                return Called(Runtime("Nint"), DataType.Integer, first.Node);
            case "CEILING":
                return Converted(Library("Ceiling"), DataType.Integer);
            case "FLOOR":
                return Converted(Library("Floor"), DataType.Integer);
            case "EXPONENT":
                return Called(Runtime("Exponent"), DataType.Integer, first.Node);

            // Of numbers of two sizes or precisions the result is the
            // wider's, which the target language's own choice of method
            // and of remainder gives.
            case "MAX" or "MAX0" or "AMAX1" or "DMAX1":
                return Extreme("Max", arguments.Max(argument => argument.Type));
            case "MIN" or "MIN0" or "AMIN1" or "DMIN1":
                return Extreme("Min", arguments.Max(argument => argument.Type));
            case "AMAX0":
                return Converted(Extreme("Max", DataType.Integer), DataType.Real);
            case "AMIN0":
                return Converted(Extreme("Min", DataType.Integer), DataType.Real);
            case "MAX1":
                return Converted(Extreme("Max", DataType.Real), DataType.Integer);
            case "MIN1":
                return Converted(Extreme("Min", DataType.Real), DataType.Integer);

            case "MOD" or "AMOD" or "DMOD":
                return new Code(new TreeExpression.Binary(TreeExpression.Operation.Remainder, first.Node, arguments[1].Node), arguments.Max(argument => argument.Type));

            case "SIGN" or "ISIGN" or "DSIGN":
                return first.Type.IsInteger()
                    ? Called(Runtime("Sign"), first.Type, list)
                    : Called($"{library}.CopySign", first.Type, list);

            case "DIM" or "IDIM" or "DDIM":
                return Called(Runtime("Dim"), first.Type, list);

            case "DPROD":
                return new Code(
                    new TreeExpression.Binary(TreeExpression.Operation.Multiply, new TreeExpression.Converted("double", first.Node), arguments[1].Node),
                    DataType.DoublePrecision);

            case "INT" or "IFIX" or "IDINT":
                return Converted(first, DataType.Integer);
            case "INT8":
                return Converted(first, DataType.Integer8);
            case "REAL" or "FLOAT" or "SNGL":
                return Converted(first, DataType.Real);
            case "DBLE":
                return Converted(first, DataType.DoublePrecision);

            case "IAND":
                return Bits(TreeExpression.Operation.BitAnd);
            case "IOR":
                return Bits(TreeExpression.Operation.BitOr);
            case "IEOR":
                return Bits(TreeExpression.Operation.BitXor);
            case "ISHFT":
                // How far is a whole number of the default size to the
                // runtime, whatever the size of what is shifted.
                return Called(Runtime("Ishft"), first.Type, first.Node, Converted(arguments[1], DataType.Integer).Node);
            case "NOT":
                return new Code(new TreeExpression.Unary(TreeExpression.Operation.Complement, first.Node), first.Type);

            // The error function and its complement are the runtime's. In
            // single precision the context's level of accuracy chooses
            // between two routines, so the context is given too.
            case "ERF" or "ERFC":
                var special = Runtime(reference.Identifier == "ERF" ? "Erf" : "Erfc");
                return first.Type == DataType.Real
                    ? new Code(new TreeExpression.Call(special, [new TreeExpression.Local("_context"), first.Node]), DataType.Real)
                    : Called(special, first.Type, first.Node);

            // The gamma function is the runtime's, rounded correctly in
            // both precisions: one result whatever the level of accuracy,
            // so no context is given.
            case "GAMMA":
                return Called(Runtime("Gamma"), first.Type, first.Node);

            // And the logarithm of its size, the same way.
            case "LOG_GAMMA":
                return Called(Runtime("LogGamma"), first.Type, first.Node);

            // A bit tested, set and cleared, and a run of bits taken out
            // and turned round. A place, a length and a count are whole
            // numbers of the default size to the runtime, as how far is to
            // ISHFT; what they give is of the size of the number itself.
            case "BTEST":
                return Called(Runtime("Btest"), DataType.Logical, first.Node, Converted(arguments[1], DataType.Integer).Node);
            case "IBSET":
                return Called(Runtime("Ibset"), first.Type, first.Node, Converted(arguments[1], DataType.Integer).Node);
            case "IBCLR":
                return Called(Runtime("Ibclr"), first.Type, first.Node, Converted(arguments[1], DataType.Integer).Node);
            case "IBITS":
                return Called(Runtime("Ibits"), first.Type, first.Node, Converted(arguments[1], DataType.Integer).Node, Converted(arguments[2], DataType.Integer).Node);
            case "ISHFTC":
                return Called(Runtime("Ishftc"), first.Type, [first.Node, .. arguments.Skip(1).Select(argument => Converted(argument, DataType.Integer).Node)]);

            // The code of a character is its byte, and the character of a
            // code is its place in a table of every byte the runtime keeps
            // in the image. The byte is widened where it is read, so that
            // what takes the code sees an integer whatever it is: C# widens
            // it in arithmetic, and not where it chooses between overloads.
            // The collating sequence is ASCII, so the functions of Fortran
            // 90 that name it are these.
            case "ICHAR" or "IACHAR":
                return new Code(new TreeExpression.Converted("int", new TreeExpression.Indexed(first.Node, Zero)), DataType.Integer);
            case "CHAR" or "ACHAR":
                return new Code(new TreeExpression.Call(Runtime("ToCharacter"), [first.Node]), DataType.Character, One);

            case "LEN_TRIM":
                return Called(Runtime("LenTrim"), DataType.Integer, first.Node, first.LengthNode!);

            // TRIM gives the first part of its argument, and copies
            // nothing: the runtime stores its length in a local of the
            // method, which is read after the address, as a
            // concatenation's is.
            case "TRIM":
                var trimmed = new TreeExpression.Local(TakeSlot(DataType.Integer));
                return new Code(
                    new TreeExpression.Call(Runtime("Trim"), [first.Node, first.LengthNode!, new TreeExpression.AddressOf(trimmed)]),
                    DataType.Character,
                    trimmed);

            case "ADJUSTL":
                return Adjusted("AdjustLeft", reference.Arguments[0], first);
            case "ADJUSTR":
                return Adjusted("AdjustRight", reference.Arguments[0], first);

            case "INDEX" when arguments.Count == 2:
                return Called(Runtime("Index"), DataType.Integer, first.Node, first.LengthNode!, arguments[1].Node, arguments[1].LengthNode!);
            case "INDEX" or "SCAN" or "VERIFY":
                var back = arguments.Count == 3 ? arguments[2].Node : new TreeExpression.Local("false");
                var search = reference.Identifier switch
                {
                    "INDEX" => "Index",
                    "SCAN" => "Scan",
                    _ => "Verify",
                };
                return Called(Runtime(search), DataType.Integer, first.Node, first.LengthNode!, arguments[1].Node, arguments[1].LengthNode!, back);

            // The collating sequence these four ask for is ASCII, which is
            // the order of the bytes.
            case "LGE":
                return Ordered(TreeExpression.Operation.GreaterOrEqual);
            case "LGT":
                return Ordered(TreeExpression.Operation.Greater);
            case "LLE":
                return Ordered(TreeExpression.Operation.LessOrEqual);
            case "LLT":
                return Ordered(TreeExpression.Operation.Less);

            default:
                throw Unsupported($"the intrinsic function {reference.Identifier}");
        }

        Code Library(string method) => Called($"{library}.{method}", first.Type, list);

        // A function that is the runtime's own in double precision, rounded
        // correctly and the same on every system, and still the platform's
        // in single precision.
        Code OwnWhereDouble(string method) =>
            first.Type == DataType.DoublePrecision ? Called(Runtime(method), first.Type, list) : Library(method);

        Code Bits(TreeExpression.Operation operation) =>
            new(new TreeExpression.Grouped(new TreeExpression.Binary(operation, first.Node, arguments[1].Node)), first.Type);

        Code Ordered(TreeExpression.Operation operation) =>
            new(new TreeExpression.Binary(operation, ComparedNode(first, arguments[1]), Zero), DataType.Logical);

        // The greatest or least of two or more, taken a pair at a time.
        Code Extreme(string method, DataType type)
        {
            var extreme = arguments[0].Node;
            foreach (var argument in arguments.Skip(1))
            {
                extreme = new TreeExpression.Call($"Math.{method}", [extreme, argument.Node]);
            }

            return new Code(extreme, type);
        }
    }

    // CMPLX and DCMPLX. One argument is converted, a complex one between
    // the precisions and a number to a real part; two are the parts, each
    // converted to the precision of the result.
    private Code MadeComplex(string name, List<Code> arguments, DataType type)
    {
        if (arguments.Count == 1)
        {
            return Converted(arguments[0], type);
        }

        if (arguments.Exists(argument => argument.Type.IsComplex()))
        {
            throw Fault($"{name} is given a complex value as one of the two parts of a complex value.");
        }

        var part = type == DataType.Complex ? DataType.Real : DataType.DoublePrecision;
        return new Code(
            new TreeExpression.New(type.ToCSharpStorageType(), [StoredNode(arguments[0], part), StoredNode(arguments[1], part)]),
            type);
    }

    // A function of a complex value: its parts, its size and its conjugate.
    // A part and the size are of the value's precision.
    private Code ComplexIntrinsic(string name, Code value)
    {
        var part = value.Type == DataType.Complex ? DataType.Real : DataType.DoublePrecision;
        return name switch
        {
            "ABS" or "CABS" or "CDABS" or "ZABS" => Called(Runtime("Abs"), part, value.Node),
            "AIMAG" or "DIMAG" or "IMAG" => Called(Runtime("Aimag"), part, value.Node),
            "CONJG" or "DCONJG" => Called(Runtime("Conjg"), value.Type, value.Node),
            "REAL" or "DREAL" => Converted(value, part),
            "DBLE" => Converted(value, DataType.DoublePrecision),
            "INT" => Converted(value, DataType.Integer),
            "INT8" => Converted(value, DataType.Integer8),
            "SQRT" or "CSQRT" or "ZSQRT" or "CDSQRT" => Called(Runtime("Sqrt"), value.Type, value.Node),
            "EXP" or "CEXP" or "ZEXP" or "CDEXP" => Called(Runtime("Exp"), value.Type, value.Node),
            "LOG" or "CLOG" or "ZLOG" or "CDLOG" => Called(Runtime("Log"), value.Type, value.Node),
            "SIN" or "CSIN" or "ZSIN" or "CDSIN" => Called(Runtime("Sin"), value.Type, value.Node),
            "COS" or "CCOS" or "ZCOS" or "CDCOS" => Called(Runtime("Cos"), value.Type, value.Node),
            _ => throw Unsupported($"{name} of a complex value"),
        };
    }

    private static Code Called(string method, DataType type, params TreeExpression[] arguments) =>
        new(new TreeExpression.Call(method, arguments), type);

    // A value converted to another numeric type, as INT, REAL and DBLE do.
    // To an integer the fraction is dropped, which is what the cast does.
    private static Code Converted(Code value, DataType type) => value.Type == type
        ? value
        : new Code(new TreeExpression.Converted(type.ToCSharpStorageType(), value.Node), type);
}
