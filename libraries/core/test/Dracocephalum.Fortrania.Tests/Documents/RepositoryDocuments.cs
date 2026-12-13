namespace Dracocephalum.Fortrania.Tests.Documents;

/// <summary>Where the repository's own documents are, for the tests that hold them against the code and against one another.</summary>
internal static class RepositoryDocuments
{
    /// <summary>Gets the root of the repository, found above the tests by what lies in it.</summary>
    public static string Root { get; } = FindRoot();

    /// <summary>Gives the full path of a document from its path below the root.</summary>
    /// <param name="path">The path from the root, with forward slashes.</param>
    public static string GetPath(string path) => Path.Combine([Root, .. path.Split('/')]);

    private static string FindRoot()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "FEATURES.md")) && Directory.Exists(Path.Combine(folder.FullName, "libraries")))
            {
                return folder.FullName;
            }
        }

        throw new InvalidOperationException("The root of the repository was not found above the tests.");
    }
}
