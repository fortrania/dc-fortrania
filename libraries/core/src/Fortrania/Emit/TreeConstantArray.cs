namespace Fortrania.Emit;

/// <summary>
/// The elements of a named constant that is an array of numbers or of
/// logicals, as a property of the class that gives them from the
/// assembly's image: a method takes their address once and reads them
/// there, as it does a character constant's.
/// </summary>
/// <param name="ElementType">The type of what the span holds, as the target language names it: a number of the target language, two to each complex element.</param>
/// <param name="Name">The property's name.</param>
/// <param name="Values">The numbers, in the order they lie in memory.</param>
/// <param name="PerLine">How many of them go on one line: a column of the array, where it has more than one dimension.</param>
/// <param name="Comments">The lines of the comment above it, which say what it is the elements of.</param>
internal sealed record TreeConstantArray(
    string ElementType,
    string Name,
    IReadOnlyList<TreeExpression> Values,
    int PerLine,
    IReadOnlyList<string> Comments) : TreeMember;
