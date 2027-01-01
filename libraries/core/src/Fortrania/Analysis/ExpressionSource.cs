using Fortrania.Syntax;

namespace Fortrania.Analysis;

/// <summary>
/// Writes an expression as a program might have written it, on one line:
/// what is put beside a value the translator worked out of an expression,
/// so that whoever reads the translation sees what the value is of. It is
/// for reading and is not the source: the spacing is its own, and a name
/// is as the lexer made it.
/// </summary>
internal static class ExpressionSource
{
    /// <summary>Gives the text of an expression.</summary>
    /// <param name="expression">The expression.</param>
    public static string Of(Expression expression) => expression switch
    {
        Expression.Literal literal => literal.Kind is null ? literal.Text : $"{literal.Text}_{literal.Kind}",
        Expression.ComplexLiteral complex => $"({Of(complex.Real)}, {Of(complex.Imaginary)})",
        Expression.Name name => name.Identifier,
        Expression.Reference reference => $"{reference.Identifier}({string.Join(", ", reference.Arguments.Select(Of))})",
        Expression.NamedArgument named => $"{named.Keyword} = {Of(named.Value)}",
        Expression.Unary unary => Spell(unary.Operator) + Of(unary.Operand),
        Expression.Binary binary => $"{Of(binary.Left)} {Spell(binary.Operator)} {Of(binary.Right)}",
        Expression.Parenthesized inner => $"({Of(inner.Inner)})",

        // What a constant is seldom made of is written as the key of an
        // expression writes it.
        _ => ExpressionKey.Of(expression),
    };

    /// <summary>Tells whether an expression is a constant written outright: a literal, with a sign or without.</summary>
    /// <param name="expression">The expression.</param>
    /// <returns>Whether nothing had to be worked out to have its value.</returns>
    public static bool IsWrittenOutright(Expression expression) => expression switch
    {
        Expression.Literal or Expression.ComplexLiteral => true,
        Expression.Unary { Operator: UnaryOperator.Plus or UnaryOperator.Minus, Operand: Expression.Literal } => true,
        Expression.Parenthesized inner => IsWrittenOutright(inner.Inner),
        _ => false,
    };

    private static string Spell(UnaryOperator operation) => operation switch
    {
        UnaryOperator.Plus => "+",
        UnaryOperator.Minus => "-",
        _ => ".NOT. ",
    };

    private static string Spell(BinaryOperator operation) => operation switch
    {
        BinaryOperator.Add => "+",
        BinaryOperator.Subtract => "-",
        BinaryOperator.Multiply => "*",
        BinaryOperator.Divide => "/",
        BinaryOperator.Power => "**",
        BinaryOperator.Concatenate => "//",
        BinaryOperator.Equal => ".EQ.",
        BinaryOperator.NotEqual => ".NE.",
        BinaryOperator.LessThan => ".LT.",
        BinaryOperator.LessOrEqual => ".LE.",
        BinaryOperator.GreaterThan => ".GT.",
        BinaryOperator.GreaterOrEqual => ".GE.",
        BinaryOperator.And => ".AND.",
        BinaryOperator.Or => ".OR.",
        BinaryOperator.Equivalent => ".EQV.",
        _ => ".NEQV.",
    };
}
