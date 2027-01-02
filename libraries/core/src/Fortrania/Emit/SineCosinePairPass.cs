namespace Fortrania.Emit;

/// <summary>
/// The pass that has the sine and the cosine of one angle worked out at
/// once. The two share most of their work, the angle reduced and the
/// table read, and the runtime has a function that gives both for little
/// more than one costs; the emitter writes each where the program has it.
/// </summary>
/// <remarks>
/// <para>
/// It looks at runs of assignments that follow one another and call
/// nothing but mathematical functions. Where a run takes the sine and
/// the cosine of the same expression, in either precision, and no
/// statement between the first and the last of them assigns a variable
/// the expression reads, one call is written before the first, its two
/// results kept in a local, and each function is replaced by its result.
/// The two results are the ones the two functions give, bit for bit,
/// since each is rounded correctly; <c>docs/design/emitted-code.md</c>,
/// <em>The sine and the cosine of one angle are worked out at once</em>,
/// has the measurements.
/// </para>
/// <para>
/// The expression is made of the method's own numeric locals and of
/// constants, which nothing reaches but an assignment by name. It is to
/// run after the pass that keeps scalars in locals, which makes an
/// argument such a local.
/// </para>
/// </remarks>
internal static class SineCosinePairPass
{
    private const string Sine = "Sin";
    private const string Cosine = "Cos";
    private const string Both = "SinCos";
    private const string PairName = "sinCos";

    private static readonly string[] NumericTypes = ["double", "float", "int", "long"];
    private static readonly string[] PlatformClasses = ["Math.", "MathF."];

    /// <summary>Rewrites the methods of a file to take the sine and the cosine of one angle at once.</summary>
    /// <param name="file">The file as the passes before this one left it.</param>
    public static TreeFile Apply(TreeFile file)
    {
        // The runtime's functions as a call may name them: bare, by the
        // class in full, or by the name the file gives the class.
        string[] prefixes = file.RuntimeAlias is { } alias
            ? [string.Empty, file.RuntimeClass + ".", alias + "."]
            : [string.Empty, file.RuntimeClass + "."];

        return file with
        {
            Members = [.. file.Members.Select(member => member is TreeMethod method ? new Pairing(method, prefixes).Apply() : member)],
        };
    }

    // The pairing of one method: what it may pair, and the names it has used.
    private sealed class Pairing
    {
        private readonly TreeMethod _method;
        private readonly string[] _prefixes;
        private readonly HashSet<string> _numericLocals = new(StringComparer.Ordinal);
        private readonly HashSet<string> _taken;

        public Pairing(TreeMethod method, string[] prefixes)
        {
            _method = method;
            _prefixes = prefixes;
            _taken = method.CollectDeclaredNames();
            CollectNumericLocals(method.Declarations);
            CollectNumericLocals(method.Body);
        }

        public TreeMethod Apply() => _method with { Body = RewriteBlock(_method.Body) };

        private void CollectNumericLocals(IReadOnlyList<TreeStatement> statements) =>
            TreeRewriter.RewriteStatements(statements, statement =>
            {
                if (statement is TreeStatement.Declare declared && NumericTypes.Contains(declared.Type, StringComparer.Ordinal))
                {
                    _numericLocals.Add(declared.Name);
                }

                return [statement];
            });

        // A list of statements, with each run of quiet assignments in it
        // looked at as a whole and the statements inside the others
        // looked at in their turn.
        private List<TreeStatement> RewriteBlock(IReadOnlyList<TreeStatement> statements)
        {
            var result = new List<TreeStatement>(statements.Count);
            var run = new List<TreeStatement>();
            foreach (var statement in statements)
            {
                if (statement is TreeStatement.Comment or TreeStatement.Note or TreeStatement.Blank || IsQuietAssignment(statement))
                {
                    run.Add(statement);
                    continue;
                }

                result.AddRange(RewriteRun(run));
                run.Clear();
                result.Add(statement switch
                {
                    TreeStatement.TryFinally guarded => new TreeStatement.TryFinally(RewriteBlock(guarded.Body), RewriteBlock(guarded.After)),
                    TreeStatement.If branches => new TreeStatement.If([.. branches.Branches.Select(branch => branch with { Body = RewriteBlock(branch.Body) })]),
                    TreeStatement.While loop => loop with { Body = RewriteBlock(loop.Body) },
                    TreeStatement.For loop => loop with { Body = RewriteBlock(loop.Body) },
                    _ => statement,
                });
            }

            result.AddRange(RewriteRun(run));
            return result;
        }

        // An assignment that can change nothing but what it assigns: it
        // calls only mathematical functions, and hands no address on.
        private bool IsQuietAssignment(TreeStatement statement)
        {
            if (statement is not TreeStatement.Assign)
            {
                return false;
            }

            var isQuiet = true;
            TreeRewriter.Rewrite([statement], node =>
            {
                isQuiet &= node switch
                {
                    TreeExpression.Call call => ReadFunction(call) is not null || PlatformClasses.Any(platform => call.Method.StartsWith(platform, StringComparison.Ordinal)),
                    TreeExpression.MemberCall or TreeExpression.Invoke or TreeExpression.New or TreeExpression.AddressOf or TreeExpression.ByReference => false,
                    _ => true,
                };
                return node;
            });
            return isQuiet;
        }

        private List<TreeStatement> RewriteRun(List<TreeStatement> run)
        {
            // Every sine and cosine of the run that may be paired, by the
            // text of what it is of.
            var usesByAngle = new Dictionary<string, List<Use>>(StringComparer.Ordinal);
            var angles = new List<string>();
            for (var index = 0; index < run.Count; index++)
            {
                var place = index;
                TreeRewriter.Rewrite([run[index]], node =>
                {
                    if (node is TreeExpression.Call { Arguments: [var angle] } call && ReadFunction(call) is { } function && ReadLocals(angle) is { } locals)
                    {
                        var text = CSharpExpressionWriter.Write(angle);
                        if (!usesByAngle.TryGetValue(text, out var uses))
                        {
                            usesByAngle[text] = uses = [];
                            angles.Add(text);
                        }

                        uses.Add(new Use(place, function, call, locals));
                    }

                    return node;
                });
            }

            if (usesByAngle.Count == 0)
            {
                return run;
            }

            // The pairs: where each begins, and which local stands for
            // which angle in which statement.
            var declarations = new Dictionary<int, List<TreeStatement>>();
            var pairs = new Dictionary<(int Place, string Angle), string>();
            foreach (var angle in angles)
            {
                foreach (var span in SplitWhereAssigned(run, usesByAngle[angle]))
                {
                    if (!span.Any(use => use.Function == Sine) || !span.Any(use => use.Function == Cosine))
                    {
                        continue;
                    }

                    var name = PairName.ToFreeName(_taken.Contains);
                    _taken.Add(name);
                    var first = span[0];
                    var both = new TreeExpression.Call(first.Call.Method[..^first.Function.Length] + Both, first.Call.Arguments);
                    if (!declarations.TryGetValue(first.Place, out var before))
                    {
                        declarations[first.Place] = before = [];
                    }

                    before.Add(new TreeStatement.Declare("var", name, both));
                    foreach (var use in span)
                    {
                        pairs[(use.Place, angle)] = name;
                    }
                }
            }

            if (pairs.Count == 0)
            {
                return run;
            }

            var result = new List<TreeStatement>(run.Count + declarations.Count);
            for (var index = 0; index < run.Count; index++)
            {
                var place = index;
                if (declarations.TryGetValue(place, out var before))
                {
                    result.AddRange(before);
                }

                result.AddRange(TreeRewriter.Rewrite([run[place]], node =>
                    node is TreeExpression.Call { Arguments: [var angle] } call
                    && ReadFunction(call) is { } function
                    && pairs.TryGetValue((place, CSharpExpressionWriter.Write(angle)), out var name)
                        ? new TreeExpression.Local(name + "." + function)
                        : node));
            }

            return result;
        }

        // The uses of one angle, split where a statement assigns a
        // variable the angle reads: the statement's own uses read it as
        // it was, and the ones after it as it is then.
        private static IEnumerable<List<Use>> SplitWhereAssigned(List<TreeStatement> run, List<Use> uses)
        {
            var span = new List<Use>();
            var locals = uses[0].Locals;
            for (var index = uses[0].Place; index <= uses[^1].Place; index++)
            {
                span.AddRange(uses.Where(use => use.Place == index));
                if (run[index] is TreeStatement.Assign { Target: TreeExpression.Local target } && locals.Contains(target.Name) && span.Count > 0)
                {
                    yield return span;
                    span = [];
                }
            }

            if (span.Count > 0)
            {
                yield return span;
            }
        }

        // Which of the two a call is, the runtime's sine or cosine, or
        // nothing for any other call.
        private string? ReadFunction(TreeExpression.Call call)
        {
            foreach (var prefix in _prefixes)
            {
                if (call.Method == prefix + Sine)
                {
                    return Sine;
                }

                if (call.Method == prefix + Cosine)
                {
                    return Cosine;
                }
            }

            return null;
        }

        // The locals an expression reads, where it is made of the
        // method's numeric locals, constants and arithmetic alone;
        // nothing where it is made of anything else.
        private HashSet<string>? ReadLocals(TreeExpression angle)
        {
            var locals = new HashSet<string>(StringComparer.Ordinal);
            return HasOnlyLocals(angle, locals) ? locals : null;
        }

        private bool HasOnlyLocals(TreeExpression node, HashSet<string> locals) => node switch
        {
            TreeExpression.Local local => IsNumericLocal(local.Name, locals),
            TreeExpression.Integer or TreeExpression.Number => true,
            TreeExpression.Unary { Operator: TreeExpression.Operation.Negate } unary => HasOnlyLocals(unary.Operand, locals),
            TreeExpression.Binary { Operator: TreeExpression.Operation.Add or TreeExpression.Operation.Subtract or TreeExpression.Operation.Multiply or TreeExpression.Operation.Divide } binary =>
                HasOnlyLocals(binary.Left, locals) && HasOnlyLocals(binary.Right, locals),
            TreeExpression.Sum sum => sum.Terms.All(term => HasOnlyLocals(term.Value, locals)),
            TreeExpression.Product product => product.Factors.All(factor => HasOnlyLocals(factor, locals)),
            TreeExpression.Converted converted => NumericTypes.Contains(converted.Type, StringComparer.Ordinal) && HasOnlyLocals(converted.Operand, locals),
            TreeExpression.Grouped grouped => HasOnlyLocals(grouped.Inner, locals),
            _ => false,
        };

        // Whether a name is one of the method's numeric locals, which it
        // is then counted among.
        private bool IsNumericLocal(string name, HashSet<string> locals)
        {
            if (!_numericLocals.Contains(name))
            {
                return false;
            }

            locals.Add(name);
            return true;
        }

        // One sine or cosine: the statement of the run it is in, which of
        // the two it is, the call, and the locals its angle reads.
        private sealed record Use(int Place, string Function, TreeExpression.Call Call, HashSet<string> Locals);
    }
}
