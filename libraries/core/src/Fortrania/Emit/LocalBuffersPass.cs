namespace Fortrania.Emit;

/// <summary>
/// The pass that lets a context choose where a method keeps its working
/// buffers. A method that takes buffers from the stack, each by itself,
/// comes out taking them as one piece: from the stack, or from its place
/// in its project's region of the context's arena, by a test on entry.
/// Those too large for the stack are a second piece, which lies in the
/// arena after the first unless the context chose the stack for all.
/// </summary>
/// <remarks>
/// <para>
/// A method with no buffers is left as it is, and so tests nothing; its
/// scalars are ordinary locals in either case. So is a method that has no
/// place, one on a chain of calls that comes back to itself or beneath
/// one, which keeps the stack for all of them, the large ones too, and
/// says why. What a statement function
/// takes is left on the stack too: it is a local function, a few bytes for
/// a value on its way.
/// </para>
/// <para>
/// A method that has buffers and a place is written as three. Its entry,
/// public and of its own name, is what the program and other projects call:
/// it tests whether a copy of the arena is open, which is not so while
/// nothing translated runs, and calls the core, or calls it through the
/// opener, which opens a copy and closes it however the call ends. The core,
/// <c>_NAME_core</c>, takes the buffers and does the work, with the one test
/// of the stack, and calls the cores of the procedures of the project it
/// calls that have one, since a copy is open while it runs. A call from
/// inside a project so tests once, as before copies were opened, and only
/// one from outside a second time; no method that does the work has
/// exception handling, so the compiler treats it as before.
/// </para>
/// <para>
/// <c>docs/design/memory.md</c>, <em>Where a method keeps its local buffers is the
/// context's to say</em>, has the measurements behind the shape: the test
/// costs nothing that can be measured in a method that works, and one
/// piece costs what several do.
/// </para>
/// </remarks>
internal static class LocalBuffersPass
{
    /// <summary>The field of a library that holds its project's region.</summary>
    public const string RegionField = "_region";

    private const string Piece = "__locals";
    private const string LargePiece = "__large";
    private const string OnStack = "__onStack";
    private const string LargeOnStack = "__largeOnStack";
    private const string Mark = "__mark";
    private const string Result = "__result";
    private const string ScopeEntered = "__scope";
    private const string FrameArena = "_context.DynamicLayoutArena";
    private const string StackLeft = "__stackLeft";

    /// <summary>Gives the bytes a method's piece takes: what its buffers take together, up to a multiple of 8.</summary>
    /// <param name="stackBytes">What the method takes from the stack as it is written before the pass.</param>
    public static long PieceBytes(long stackBytes) => (stackBytes + 7) / 8 * 8;

    /// <summary>Gives the methods of a file that the pass splits into an entry and a core: each that has buffers and a place.</summary>
    /// <param name="file">The file as the emitter made it.</param>
    /// <param name="placeOf">Where a procedure's piece starts in its project's region, by the procedure's name; nothing for one that has no place.</param>
    /// <returns>Each such method's procedure, and the name it is called by.</returns>
    public static IEnumerable<(string Procedure, string Name)> FindSplit(TreeFile file, Func<string, long?> placeOf) => file.Members
        .OfType<TreeMethod>()
        .Where(method => method.Procedure is { } procedure && CollectBuffers(method).Count > 0 && placeOf(procedure) is not null && !method.HasUnitDataTransfer)
        .Select(method => (method.Procedure ?? method.Name, method.Name));

    /// <summary>
    /// Rewrites the methods of a file that have buffers and a place into an
    /// entry, a core and an opener, and says why those that have buffers and
    /// no place keep the stack.
    /// </summary>
    /// <param name="file">The file as the emitter made it.</param>
    /// <param name="placeOf">Where a procedure's piece starts in its project's region, by the procedure's name; nothing for one that has no place.</param>
    /// <param name="whyOnStack">Why a procedure that has no place keeps the stack, as lines of a comment, by the procedure's name; nothing where nothing is to be said.</param>
    /// <param name="hasCore">
    /// Whether a call, by what it calls as written, <c>NAME</c> or
    /// <c>_Class.NAME</c>, reaches a procedure of the project that has a
    /// core; a core calls the core of such a one, and not its entry.
    /// </param>
    public static TreeFile Apply(TreeFile file, Func<string, long?> placeOf, Func<string, IReadOnlyList<string>?> whyOnStack, Func<string, bool> hasCore)
    {
        var members = new List<TreeMember>();
        foreach (var member in file.Members)
        {
            var first = members.Count;
            if (member is not TreeMethod { Procedure: { } procedure } method || (CollectBuffers(method).Count == 0 && !TakesFrames(method)))
            {
                members.Add(member);
            }
            else if (CollectBuffers(method).Count > 0 && placeOf(procedure) is { } place)
            {
                var core = BudgetFrames(Apply(method, place, hasCore), GetStackLeft(method));
                if (TakesFrames(method))
                {
                    // A place for what has a size, and frames for what has
                    // none until the call begins: the core lets go of the
                    // frames its body takes.
                    members.Add(MakeFrameEnterMethod(core, ToBodyName(method.Name), ToGuardName(method.Name), FrameArena + ".IsStackOnly"));
                    members.Add(core with { Name = ToBodyName(method.Name), Comments = [new TreeStatement.Comment($"What {method.Name} does, reached from its core, which lets go of the frames it takes.")] });
                    members.Add(MakeFrameGuard(core, ToGuardName(method.Name), ToBodyName(method.Name)));
                }
                else
                {
                    members.Add(core);
                }
            }
            else if (TakesFrames(method) || HasLarge(method) || whyOnStack(procedure) is not null)
            {
                // No place: each call takes frames for what is too large
                // for the stack or of a size the call learns as it
                // begins, and for the rest too in a context that keeps
                // nothing on the stack.
                members.Add(MakeFrameEnterMethod(method, ToCoreName(method.Name), ToGuardName(method.Name), GetKeepsStackCondition(method)));
                members.Add(BudgetFrames(ApplyFrame(method, whyOnStack(procedure) ?? []), GetStackLeft(method)));
                members.Add(MakeFrameGuard(method, ToGuardName(method.Name), ToCoreName(method.Name)));
            }
            else
            {
                members.Add(member);
            }

            if (member is TreeMethod { Procedure: { } scoped } holder && GetCallScopeFeatures(holder, placeOf(scoped) is not null) is { Length: > 0 } features)
            {
                // The name the program calls is the method that asks whether
                // the procedure needs a call scope of its own, and goes on
                // through the one that enters it or straight on. What was written
                // under that name is what it goes on to: the procedure
                // itself, which becomes its core, or the method that sees
                // to its frames. A procedure with a place has its core
                // already.
                var index = members.FindIndex(first, made => made is TreeMethod { Name: var name } && name == holder.Name);
                var inner = ToCoreName(holder.Name);
                if (index >= 0)
                {
                    // A procedure that takes frames and has no place has a
                    // core beside the method of its name, which is the one
                    // that sees to the frames.
                    var named = (TreeMethod)members[index];
                    if (members.Skip(first).Any(made => made is TreeMethod { Name: var name } && name == inner))
                    {
                        inner = ToFramedName(holder.Name);
                    }

                    members[index] = named with
                    {
                        Name = inner,
                        Comments = [new TreeStatement.Comment($"What {holder.Name} does, reached in its call scope.")],
                        IsPublic = false,
                        IsInternal = false,
                    };
                }
                else
                {
                    index = first;
                }

                members.Insert(index, MakeScopeEntryMethod(holder, inner, features));
                members.Add(MakeScopedMethod(holder, inner, features));
            }
        }

        return file with { Members = members };
    }

    // The features of a call scope a procedure needs, as the runtime
    // names them: a copy of the arena where its buffers have a place
    // there, and data transfer where it holds a READ or a WRITE on a
    // unit. Nothing for a procedure that needs none.
    private static string GetCallScopeFeatures(TreeMethod method, bool hasPlace) => string.Join(
        " | ",
        new[]
        {
            CollectBuffers(method).Count > 0 && hasPlace ? "CallScopeFeatures.Arena" : null,
            method.HasUnitDataTransfer ? "CallScopeFeatures.UnitDataTransfer" : null,
        }.OfType<string>());

    // The procedure as the program calls it: where a feature it needs is
    // not open it goes on through the method that enters a call scope, and
    // otherwise straight on. It is small enough to be compiled into its
    // callers. A core calls the core of a procedure whose only feature is
    // the arena's, a copy being open while a core runs, and passes this by;
    // one that transfers data on a unit too is always called by its name,
    // since a core may run in a call scope that does not follow it.
    private static TreeMethod MakeScopeEntryMethod(TreeMethod method, string inner, string features) => new(
        method.Comments,
        method.ReturnType,
        method.Name,
        method.Parameters,
        [],
        [],
        [
            new TreeStatement.If(
            [
                new TreeStatement.Branch(
                    new TreeExpression.Local($"_context.NeedsCallScope({features}, {RegionField})"),
                    method.ForwardTo(ToScopedName(method.Name))),
            ]),
            .. method.ForwardTo(inner, isLast: true),
        ])
    {
        IsInlined = true,
        IsPublic = method.IsPublic,
        IsInternal = method.IsInternal,
    };

    // The method beside it, for the call that finds a feature not open: it
    // enters a call scope, which opens those that are not, and leaves it
    // however the call ends. It is the one place a procedure has a try for what is set
    // right once for a call from outside, whichever features it needs, and a
    // method of its own so that the procedure's loops share none with it.
    // It is kept out of line: the method before it is compiled into every
    // place the procedure is called from, and this one, small as it is,
    // would be compiled in with it, for a call that comes from outside
    // once.
    private static TreeMethod MakeScopedMethod(TreeMethod method, string inner, string features) => new(
        [],
        method.ReturnType,
        ToScopedName(method.Name),
        method.Parameters,
        [],
        [],
        [
            new TreeStatement.Comment($"{method.Name} called with a feature of a call scope it needs not open: a scope is entered, and left however the call ends."),
            new TreeStatement.Declare("var", ScopeEntered, new TreeExpression.Call("_context.EnterCallScope", [new TreeExpression.Local(features), new TreeExpression.Local(RegionField)])),
            new TreeStatement.TryFinally(
                method.ForwardTo(inner, isLast: true),
                [new TreeStatement.Evaluate(new TreeExpression.Call("_context.LeaveCallScope", [new TreeExpression.Local(ScopeEntered)]))]),
        ])
    {
        IsPublic = false,
        IsNeverInlined = true,
    };

    // What the buffers of a known size that keep the stack leave of what
    // one call may take of it, for its buffers sized as it begins: the
    // budget less those that count, and no more than the ceiling less
    // all of them.
    private static long GetStackLeft(TreeMethod method)
    {
        var onStack = CollectBuffers(method)
            .Where(buffer => !((TreeExpression.StackAllocation)buffer.Value).IsLarge)
            .Select(GetBufferBytes)
            .ToList();
        var counted = onStack.Where(bytes => bytes > UnitEmitter.StackExemptBytes).Sum();
        return Math.Max(0, Math.Min(UnitEmitter.StackBudget - counted, UnitEmitter.StackCeiling - onStack.Sum()));
    }

    /// <summary>Gives the bytes of a buffer a method takes from the stack as it is written before the pass.</summary>
    /// <param name="buffer">The declaration of the buffer.</param>
    internal static long GetBufferBytes(TreeStatement.Declare buffer) => ElementBytes(buffer) * ((TreeExpression.StackAllocation)buffer.Value).Count;

    // Writes each buffer of a size the call works out as one that is on
    // the stack where the context and what the call has left of it say
    // so, and a frame otherwise. A pointer may be given what is taken
    // from the stack only where it is declared, so the stack's is a
    // local of the branch that takes it. Whichever is taken, the entry
    // sets the arena back as it does for any frame, and the stack gives
    // its own back as the method returns.
    private static TreeMethod BudgetFrames(TreeMethod method, long stackLeft)
    {
        if (!TakesFrames(method))
        {
            return method;
        }

        var declarations = new List<TreeStatement>();
        var names = method.CollectDeclaredNames();
        var isFirst = true;
        foreach (var declaration in method.Declarations)
        {
            if (declaration is not TreeStatement.Declare { Value: TreeExpression.FrameAllocation taken } buffer)
            {
                declarations.Add(declaration);
                continue;
            }

            if (isFirst)
            {
                declarations.Add(new TreeStatement.Declare("long", StackLeft, new TreeExpression.Integer(stackLeft)));
                isFirst = false;
            }

            var bytes = new TreeExpression.Local($"{buffer.Name}_bytes".ToFreeName(names.Contains));
            var onStack = $"{buffer.Name}_onStack".ToFreeName(names.Contains);
            names.Add(bytes.Name);
            names.Add(onStack);
            var pointer = new TreeExpression.Local(buffer.Name);
            declarations.Add(new TreeStatement.Declare("long", bytes.Name, new TreeExpression.Product([taken.Count, new TreeExpression.Integer(taken.ElementBytes)])));
            declarations.Add(new TreeStatement.Declare(buffer.Type, buffer.Name, new TreeExpression.Local("null")));
            declarations.Add(new TreeStatement.If(
            [
                new TreeStatement.Branch(
                    new TreeExpression.Call(FrameArena + ".TryTakeFromStack", [bytes, new TreeExpression.Local("ref " + StackLeft)]),
                    [
                        new TreeStatement.Declare("byte*", onStack, new TreeExpression.Local($"stackalloc byte[(int){bytes.Name}]")),
                        new TreeStatement.Assign(pointer, new TreeExpression.Converted(buffer.Type, new TreeExpression.Local(onStack))),
                    ]),
                new TreeStatement.Branch(
                    null,
                    [new TreeStatement.Assign(pointer, new TreeExpression.Converted(buffer.Type, new TreeExpression.Call(FrameArena + ".Take", [bytes])))]),
            ]));
        }

        return method with { Declarations = declarations };
    }

    // What holds where a method without a place takes no frame: the
    // region says the stack of its buffers of a known size, of the first
    // to ask for the arenas among them, since a context that keeps those
    // on the stack keeps the rest there; and the arena of frames says it
    // of those sized as the call begins, which the context chooses apart.
    private static string GetKeepsStackCondition(TreeMethod method)
    {
        var conditions = new List<string>();
        if (CollectBuffers(method).Count > 0)
        {
            conditions.Add($"{RegionField}.{(HasLarge(method) ? "LargeSource" : "SmallSource")} == BufferSource.Stack");
        }

        if (TakesFrames(method))
        {
            conditions.Add(FrameArena + ".IsStackOnly");
        }

        return string.Join(" && ", conditions);
    }

    private static bool HasLarge(TreeMethod method) => CollectBuffers(method).Any(buffer => ((TreeExpression.StackAllocation)buffer.Value).IsLarge);

    // Whether a method takes a frame of a size it works out: a local
    // array whose size an argument gives.
    private static bool TakesFrames(TreeMethod method) =>
        method.Declarations.Any(declared => declared is TreeStatement.Declare { Value: TreeExpression.FrameAllocation });

    private static List<TreeStatement.Declare> CollectBuffers(TreeMethod method) =>
    [
        .. method.Declarations
            .OfType<TreeStatement.Declare>()
            .Where(declared => declared.Value is TreeExpression.StackAllocation),
    ];

    // The names of the methods written beside a procedure's entry: a name
    // no FORTRAN procedure can have under any convention, starting with an
    // underscore. A name that starts with one already, a variant's, is not
    // given a second: C# keeps names with two in a row for itself.
    private static string ToCoreName(string name) => $"{Underscored(name)}_core";

    private static string ToGuardName(string name) => $"{Underscored(name)}_with_frames";

    private static string ToScopedName(string name) => $"{Underscored(name)}_scoped";

    private static string ToFramedName(string name) => $"{Underscored(name)}_framed";

    private static string ToBodyName(string name) => $"{Underscored(name)}_body";

    private static string Underscored(string name) => name.StartsWith('_') ? name : "_" + name;

    // The entry of a procedure that has no place and takes a frame. In a
    // context that chose the stack for everything it calls the core and
    // no more. Where no frame is taken yet, this call is the first to
    // take one, and it calls the core through the guard, which lets go of
    // every frame however the call ends. Otherwise it notes where the
    // arena of frames stands, calls the core, which takes the frame, and
    // sets the arena back: a throw is then the business of the call that
    // found the arena empty, which no procedure between has to see to.
    private static TreeMethod MakeFrameEnterMethod(TreeMethod method, string body, string guard, string keepsStack)
    {
        var mark = new TreeExpression.Local(Mark);
        var core = method.MakeCallOf(body);
        var release = new TreeStatement.Evaluate(new TreeExpression.Call(FrameArena + ".Release", [mark]));
        List<TreeStatement> framed = method.ReturnType == "void"
            ? [new TreeStatement.Evaluate(core), release]
            : [new TreeStatement.Declare("var", Result, core), release, new TreeStatement.Return(new TreeExpression.Local(Result))];

        // Where the context keeps on the stack all the method would take
        // a frame for, it takes none and goes straight on.
        var statements = new List<TreeStatement>();
        statements.Add(new TreeStatement.If(
        [
            new TreeStatement.Branch(
                new TreeExpression.Local(keepsStack),
                method.ForwardTo(body)),
        ]));

        statements.Add(new TreeStatement.If(
        [
            new TreeStatement.Branch(
                new TreeExpression.Local(FrameArena + ".IsEmpty"),
                method.ForwardTo(guard)),
        ]));
        statements.Add(new TreeStatement.Declare("var", Mark, new TreeExpression.Call(FrameArena + ".GetMark", [])));
        statements.AddRange(framed);

        return new(
            method.Comments,
            method.ReturnType,
            method.Name,
            method.Parameters,
            [],
            [],
            statements)
        {
            IsPublic = method.IsPublic,
            IsInternal = method.IsInternal,
        };
    }

    // The core of a procedure that has no place. Its buffers that are too
    // large for the stack are one frame, taken as the call begins, or one
    // piece of the stack in a context that chose the stack for all. Those
    // that fit the stack are one piece of it, and a frame in a context
    // that chose the arenas for all, which is then kept to.
    private static TreeMethod ApplyFrame(TreeMethod method, IReadOnlyList<string> why)
    {
        var buffers = CollectBuffers(method);
        var offsets = new Dictionary<TreeStatement.Declare, long>();
        long size = 0;
        long largeSize = 0;
        foreach (var buffer in buffers.OrderByDescending(ElementBytes))
        {
            if (((TreeExpression.StackAllocation)buffer.Value).IsLarge)
            {
                offsets[buffer] = largeSize;
                largeSize += GetBufferBytes(buffer);
            }
            else
            {
                offsets[buffer] = size;
                size += GetBufferBytes(buffer);
            }
        }

        var declarations = new List<TreeStatement>([.. why.Select(line => new TreeStatement.Comment(line))]);
        foreach (var declaration in method.Declarations)
        {
            if (declaration is not TreeStatement.Declare { Value: TreeExpression.StackAllocation taken } buffer)
            {
                declarations.Add(declaration);
                continue;
            }

            if (buffer == buffers[0])
            {
                // A pointer may be given what is taken from the stack only
                // where it is declared, so the frame is not taken where
                // the region says the stack, and the stack is.
                if (size > 0)
                {
                    declarations.AddRange(TakeStackOrFrame(Piece, OnStack, "SmallSource", PieceBytes(size)));
                }

                if (largeSize > 0)
                {
                    declarations.AddRange(TakeStackOrFrame(LargePiece, LargeOnStack, "LargeSource", PieceBytes(largeSize)));
                }
            }

            var address = At(new TreeExpression.Local(taken.IsLarge ? LargePiece : Piece), offsets[buffer]);
            declarations.Add(buffer with
            {
                Value = taken.Type == "byte" ? address : new TreeExpression.Converted(buffer.Type, Group(address)),
            });

            // What was to be zero when taken is set so, since neither the
            // piece nor a frame is.
            if (taken.IsZeroed)
            {
                for (long element = 0; element < taken.Count; element++)
                {
                    declarations.Add(new TreeStatement.Assign(
                        new TreeExpression.Indexed(new TreeExpression.Local(buffer.Name), new TreeExpression.Integer(element)),
                        new TreeExpression.Integer(0)));
                }
            }
        }

        return method with
        {
            Comments = [new TreeStatement.Comment($"What {method.Name} does, reached from its entry, which lets go of the frame it takes.")],
            Name = ToCoreName(method.Name),
            IsPublic = false,
            IsInternal = true,
            Declarations = declarations,
        };
    }

    // A piece of so many bytes: of the stack where the region says so of
    // such buffers, and a frame otherwise.
    private static TreeStatement[] TakeStackOrFrame(string piece, string onStack, string source, long bytes) =>
    [
        new TreeStatement.Declare("byte*", piece, new TreeExpression.Local("null")),
        new TreeStatement.If(
        [
            new TreeStatement.Branch(
                new TreeExpression.Local($"{RegionField}.{source} == BufferSource.Stack"),
                [
                    new TreeStatement.Declare("byte*", onStack, new TreeExpression.StackAllocation("byte", bytes)),
                    new TreeStatement.Assign(new TreeExpression.Local(piece), new TreeExpression.Local(onStack)),
                ]),
            new TreeStatement.Branch(
                null,
                [new TreeStatement.Assign(new TreeExpression.Local(piece), new TreeExpression.Call(FrameArena + ".Take", [new TreeExpression.Integer(bytes)]))]),
        ]),
    ];

    private static TreeMethod Apply(TreeMethod method, long place, Func<string, bool> hasCore)
    {
        var buffers = CollectBuffers(method);

        // The widest elements first, so that each lies at a multiple of
        // its own size with nothing left empty between them; what is too
        // large for the stack in a piece of its own.
        var offsets = new Dictionary<TreeStatement.Declare, long>();
        long size = 0;
        long largeSize = 0;
        foreach (var buffer in buffers.OrderByDescending(ElementBytes))
        {
            var taken = (TreeExpression.StackAllocation)buffer.Value;
            if (taken.IsLarge)
            {
                offsets[buffer] = largeSize;
                largeSize += ElementBytes(buffer) * taken.Count;
            }
            else
            {
                offsets[buffer] = size;
                size += ElementBytes(buffer) * taken.Count;
            }
        }

        var piece = new TreeExpression.Local(Piece);
        var largePiece = new TreeExpression.Local(LargePiece);
        var onStack = new TreeExpression.Local(OnStack);
        var region = new TreeExpression.Local(RegionField + ".Start");
        var declarations = new List<TreeStatement>();
        foreach (var declaration in method.Declarations)
        {
            if (declaration is not TreeStatement.Declare { Value: TreeExpression.StackAllocation taken } buffer)
            {
                declarations.Add(declaration);
                continue;
            }

            if (buffer == buffers[0])
            {
                if (size > 0)
                {
                    // The place in the open copy of the arena first, and
                    // the stack in its stead where the region says so: a
                    // pointer may be given what is taken from the stack
                    // only where it is declared. A core is reached only
                    // with a copy open or the stack chosen, its entry
                    // having seen to it.
                    declarations.Add(new TreeStatement.Declare("byte*", Piece, At(region, place)));
                    declarations.Add(new TreeStatement.If(
                    [
                        new TreeStatement.Branch(
                            new TreeExpression.Local($"{RegionField}.CurrentSource == BufferSource.Stack"),
                            [
                                new TreeStatement.Declare("byte*", OnStack, new TreeExpression.StackAllocation("byte", PieceBytes(size))),
                                new TreeStatement.Assign(piece, onStack),
                            ]),
                    ]));
                }

                if (largeSize > 0)
                {
                    // What is too large for the stack, after the place of
                    // the rest in the arena, which has it for a context
                    // that places nothing itself too.
                    declarations.Add(new TreeStatement.Declare("byte*", LargePiece, At(region, place + PieceBytes(size))));

                    // And the stack for it too in a context that chose
                    // the stack for everything, which the region says.
                    declarations.Add(new TreeStatement.If(
                    [
                        new TreeStatement.Branch(
                            new TreeExpression.Local($"{RegionField}.LargeSource == BufferSource.Stack"),
                            [
                                new TreeStatement.Declare("byte*", LargeOnStack, new TreeExpression.StackAllocation("byte", PieceBytes(largeSize))),
                                new TreeStatement.Assign(largePiece, new TreeExpression.Local(LargeOnStack)),
                            ]),
                    ]));
                }
            }

            var address = At(taken.IsLarge ? largePiece : piece, offsets[buffer]);
            declarations.Add(buffer with
            {
                Value = taken.Type == "byte" ? address : new TreeExpression.Converted(buffer.Type, Group(address)),
            });

            // What was to be zero when taken is set so, since neither the
            // piece nor the arena is.
            if (taken.IsZeroed)
            {
                for (long element = 0; element < taken.Count; element++)
                {
                    declarations.Add(new TreeStatement.Assign(
                        new TreeExpression.Indexed(new TreeExpression.Local(buffer.Name), new TreeExpression.Integer(element)),
                        new TreeExpression.Integer(0)));
                }
            }
        }

        // A call of a procedure of the project that has a core reaches the
        // core: this one runs, so a copy is open or the stack chosen.
        TreeExpression CallCore(TreeExpression expression)
        {
            if (expression is not TreeExpression.Call call || !hasCore(call.Method))
            {
                return expression;
            }

            var dot = call.Method.LastIndexOf('.');
            return call with { Method = call.Method[..(dot + 1)] + ToCoreName(call.Method[(dot + 1)..]) };
        }

        return method with
        {
            Comments = [new TreeStatement.Comment($"What {method.Name} does, reached from its entry and from the cores of the project that call it.")],
            Name = ToCoreName(method.Name),
            IsPublic = false,
            IsInternal = true,
            Declarations = TreeRewriter.Rewrite(declarations, CallCore),
            Body = TreeRewriter.Rewrite(method.Body, CallCore),
        };
    }

    // The method beside the entry of a procedure that takes a frame, for
    // the call that finds no frame taken: it calls the core, and lets go
    // of every frame however the call ends.
    private static TreeMethod MakeFrameGuard(TreeMethod method, string guard, string body) => new(
        [],
        method.ReturnType,
        guard,
        method.Parameters,
        [],
        [],
        [
            new TreeStatement.Comment($"{method.Name} called while no frame is taken: every frame taken beneath it is let go of however the call ends."),
            new TreeStatement.TryFinally(
                method.ForwardTo(body, isLast: true),
                [new TreeStatement.Evaluate(new TreeExpression.Call(FrameArena + ".Clear", []))]),
        ])
    {
        IsPublic = false,
    };

    private static TreeExpression At(TreeExpression start, long offset) => offset == 0
        ? start
        : new TreeExpression.Sum([new(start), new(new TreeExpression.Integer(offset))]);

    private static TreeExpression Group(TreeExpression address) => address is TreeExpression.Sum ? new TreeExpression.Grouped(address) : address;

    // The bytes of one element, by the type it is declared with: a complex
    // value is twice its parts, and what is left is double precision.
    private static long ElementBytes(TreeStatement.Declare buffer) => ((TreeExpression.StackAllocation)buffer.Value).Type switch
    {
        "byte" => 1,
        "int" or "float" => 4,
        "FortranDoubleComplex" => 16,
        _ => 8,
    };
}
