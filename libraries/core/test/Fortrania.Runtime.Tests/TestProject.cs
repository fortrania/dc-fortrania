using System.Collections.Concurrent;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// A project for a test to register regions and declare common blocks
/// by, and for a library a test writes to give as its own. A context
/// tells projects apart by the object, so a test of several asks for
/// each by a name, which is the test's alone.
/// </summary>
internal sealed class TestProject : IFortranProject
{
    private static readonly ConcurrentDictionary<string, TestProject> Named = new(StringComparer.Ordinal);

    /// <summary>Gets the project of the libraries a test writes.</summary>
    public static TestProject Value { get; } = new();

    public IReadOnlyList<IFortranProject> References { get; init; } = [];

    public BufferPlacement TranslatedLocalBufferPlacement { get; init; } = BufferPlacement.Balanced;

    public bool HasLargeBuffers { get; init; }

    /// <summary>Gives the project a test calls by a name, the same each time.</summary>
    public static TestProject Get(string name) => Named.GetOrAdd(name, static _ => new TestProject());
}
