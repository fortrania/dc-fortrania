namespace Fortrania.Emit;

/// <summary>
/// A named constant that is an array of text, as the block of a library's
/// character constants holds it: its elements end to end under a name of
/// the class, which says how far into the block they begin, with every
/// element written out above the name.
/// </summary>
/// <param name="Name">The name of the class's constant that holds where the elements begin.</param>
/// <param name="Comments">The lines of the comment above it: what it is the elements of, and each element with its subscripts.</param>
internal sealed record TextConstantArray(string Name, IReadOnlyList<string> Comments);
