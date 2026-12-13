using System.Text.RegularExpressions;
using Shouldly;

namespace Dracocephalum.Fortrania.Tests.Documents;

/// <summary>
/// Follows every link of the repository's own documents to a file of the
/// repository: the file is to be there, and where the link names a
/// heading, the file is to have it. The documents cite one another by
/// such links, and a heading that is reworded would otherwise leave them
/// pointing at nothing. It also holds each part of the design, and of
/// what is planned, to a size that is read in one piece.
/// </summary>
public sealed partial class DocumentLinkTests
{
    // The most a document of the design or of what is planned may come to,
    // in bytes.
    private const int MostBytes = 80 * 1024;

    private static readonly string Root = FindRoot();

    /// <summary>Gets the documents whose links are followed, each by its path from the root.</summary>
    public static TheoryData<string> Documents
    {
        get
        {
            var documents = new TheoryData<string>();
            foreach (var path in Directory.GetFiles(Root, "*.md")
                .Concat(Directory.GetFiles(Path.Combine(Root, "docs"), "*.md", SearchOption.AllDirectories))
                .Concat(Directory.GetFiles(Path.Combine(Root, "libraries"), "README.md", SearchOption.AllDirectories))
                .Concat(Directory.GetFiles(Path.Combine(Root, "tools"), "README.md", SearchOption.AllDirectories))
                .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                    && !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)))
            {
                documents.Add(Path.GetRelativePath(Root, path).Replace(Path.DirectorySeparatorChar, '/'));
            }

            return documents;
        }
    }

    [Theory]
    [MemberData(nameof(Documents))]
    public void Links_WhenTheyLeadToAFileOfTheRepository_ShouldFindTheFileAndTheHeading(string document)
    {
        // Arrange
        var path = Path.Combine(Root, document);
        var text = File.ReadAllText(path);

        // Act: the links written in line and those given by reference.
        var targets = InlineLink().Matches(text).Select(match => match.Groups[1].Value)
            .Concat(ReferenceDefinition().Matches(text).Select(match => match.Groups[1].Value))
            .Where(target => !target.Contains("://", StringComparison.Ordinal) && !target.StartsWith("mailto:", StringComparison.Ordinal))
            .Distinct(StringComparer.Ordinal);
        var broken = targets.Where(target => !IsThere(path, target)).ToList();

        // Assert
        broken.ShouldBeEmpty($"{document} has links that lead nowhere");
    }

    [Fact]
    public void DesignAndPlans_ShouldBeInPartsThatAreEachReadInOnePiece()
    {
        // Act
        var sizes = Directory.GetFiles(Path.Combine(Root, "docs", "design"), "*.md")
            .Concat(Directory.GetFiles(Path.Combine(Root, "docs", "pending"), "*.md"))
            .Append(Path.Combine(Root, "DESIGN.md"))
            .Append(Path.Combine(Root, "PENDING.md"))
            .Select(path => (Name: Path.GetFileName(path), Bytes: new FileInfo(path).Length))
            .ToList();

        // Assert
        sizes.Count.ShouldBeGreaterThan(2);
        sizes.Where(size => size.Bytes > MostBytes).ShouldBeEmpty();
    }

    // Whether what a link of a document names is there: a file or a
    // folder, and the heading where one is named.
    private static bool IsThere(string document, string target)
    {
        var parts = target.Split('#', 2);
        var file = parts[0].Length == 0 ? document : Path.GetFullPath(Path.Combine(Path.GetDirectoryName(document) ?? Root, parts[0]));
        if (parts.Length == 1 || parts[1].Length == 0)
        {
            return File.Exists(file) || Directory.Exists(file);
        }

        return File.Exists(file) && GetAnchors(File.ReadAllLines(file)).Contains(parts[1]);
    }

    // The anchors the host makes of a document's headings: the heading
    // in lower case, with nothing kept but letters, digits, hyphens and
    // underscores, a hyphen for each blank, and a number after one that
    // came before.
    private static HashSet<string> GetAnchors(IEnumerable<string> lines)
    {
        var anchors = new HashSet<string>(StringComparer.Ordinal);
        var isCode = false;
        foreach (var line in lines)
        {
            if (line.StartsWith("```", StringComparison.Ordinal))
            {
                isCode = !isCode;
            }

            if (isCode || !Heading().IsMatch(line))
            {
                continue;
            }

            var anchor = string.Concat(Heading().Replace(line, string.Empty).Trim().ToLowerInvariant()
                .Where(letter => char.IsLetterOrDigit(letter) || letter is ' ' or '-' or '_')
                .Select(letter => letter == ' ' ? '-' : letter));
            var unique = anchor;
            for (var count = 1; !anchors.Add(unique); count++)
            {
                unique = $"{anchor}-{count}";
            }
        }

        return anchors;
    }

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

    [GeneratedRegex(@"\]\(([^)\s]+)\)")]
    private static partial Regex InlineLink();

    [GeneratedRegex(@"^\[[^\]]+\]:\s*(\S+)\s*$", RegexOptions.Multiline)]
    private static partial Regex ReferenceDefinition();

    [GeneratedRegex(@"^#{1,6}\s+")]
    private static partial Regex Heading();
}
