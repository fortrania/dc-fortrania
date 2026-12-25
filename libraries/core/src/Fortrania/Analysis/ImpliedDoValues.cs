using Fortrania.Syntax;

namespace Fortrania.Analysis;

/// <summary>
/// The values of an implied <c>DO</c> among those of an array written
/// out, as far as they are worked without knowing what they stand in:
/// its variable written as something else throughout them.
/// </summary>
internal static class ImpliedDoValues
{
    /// <summary>Gives a value with the variable of an implied DO written as something else, wherever it is that variable.</summary>
    /// <param name="value">A value the implied DO gives at each turn.</param>
    /// <param name="variable">The variable, in upper case.</param>
    /// <param name="written">What stands for it.</param>
    /// <returns>The value; an implied DO inside it that has a variable of the same name keeps its own, which hides this one from its values.</returns>
    public static Expression Substitute(Expression value, string variable, Expression written)
    {
        Expression? Replace(Expression part) => part switch
        {
            Expression.Name name when name.Identifier == variable => written,
            Expression.ImpliedDo inner when inner.Variable == variable => inner with
            {
                First = SyntaxRewriter.Rewrite(inner.First, Replace),
                Last = SyntaxRewriter.Rewrite(inner.Last, Replace),
                Step = inner.Step is null ? null : SyntaxRewriter.Rewrite(inner.Step, Replace),
            },
            _ => null,
        };

        return SyntaxRewriter.Rewrite(value, Replace);
    }
}
