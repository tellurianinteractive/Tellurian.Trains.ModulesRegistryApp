using System.Text.RegularExpressions;

namespace ModulesRegistry.Services.Tests;

/// <summary>
/// Markdown content is only published if App.csproj has a CopyToOutputDirectory entry for it.
/// A missing entry builds fine, but the page shows no content in production.
/// The App project's content files are copied to this test project's output, just as they are to the published app.
/// </summary>
[TestClass]
public partial class PublishedContentTests
{
    [GeneratedRegex(@"ContentName=""(?<name>[^""@]+)""")]
    private static partial Regex ContentNameRegex();

    [TestMethod]
    public void AllContentReferencedByPagesIsCopiedToOutput()
    {
        var appDirectory = Path.Combine(RepositoryRoot().FullName, "SourceCode", "App");
        var contentNames = Directory.EnumerateFiles(appDirectory, "*.razor", SearchOption.AllDirectories)
            .SelectMany(file => ContentNameRegex().Matches(File.ReadAllText(file)).Select(match => match.Groups["name"].Value))
            .Distinct()
            .ToList();
        Assert.IsNotEmpty(contentNames);

        var markdownDirectory = Path.Combine(AppContext.BaseDirectory, "Content", "Markdown");
        var missing = contentNames
            .Where(name => !File.Exists(Path.Combine(markdownDirectory, name.Replace('-', Path.DirectorySeparatorChar) + ".md")))
            .ToList();

        Assert.IsEmpty(missing, $"Add a CopyToOutputDirectory entry in App.csproj for: {string.Join(", ", missing)}");
    }

    /// <summary>
    /// Every content text exists in all fully supported languages and is copied to the output, except the Terms of Use, which
    /// must not be translated.
    /// </summary>
    [TestMethod]
    public void AllContentIsTranslated()
    {
        var markdownDirectory = Path.Combine(AppContext.BaseDirectory, "Content", "Markdown");
        var masters = Directory.EnumerateFiles(Path.Combine(RepositoryRoot().FullName, "SourceCode", "App", "Content", "Markdown"), "*.md", SearchOption.AllDirectories)
            .Where(file => !Path.GetFileNameWithoutExtension(file).Contains('.') && Path.GetFileName(file) != "TermsOfUse.md")
            .Select(file => Path.GetRelativePath(Path.Combine(RepositoryRoot().FullName, "SourceCode", "App", "Content", "Markdown"), file)[..^3])
            .ToList();
        Assert.IsNotEmpty(masters);

        var missing = masters
            .SelectMany(name => (string[])[$"{name}.md", $"{name}.de.md", $"{name}.da.md", $"{name}.sv.md", $"{name}.nb.md"])
            .Where(file => !File.Exists(Path.Combine(markdownDirectory, file)))
            .ToList();

        Assert.IsEmpty(missing, $"Not translated, or without a CopyToOutputDirectory entry in App.csproj: {string.Join(", ", missing)}");
    }

    [GeneratedRegex(@"Content/(?<name>[A-Za-z0-9\-]+)")]
    private static partial Regex ContentLinkRegex();

    /// <summary>
    /// Links are cased as the folders and files, as Linux file systems are case-sensitive; the app finds content whatever
    /// the case, but this keeps the links right. Compared exactly, so it fails on Windows too.
    /// </summary>
    [TestMethod]
    public void ContentLinksAreCasedAsTheirFiles()
    {
        var appDirectory = Path.Combine(RepositoryRoot().FullName, "SourceCode", "App");
        var markdownDirectory = Path.Combine(appDirectory, "Content", "Markdown");
        var contentNames = Directory.EnumerateFiles(markdownDirectory, "*.md", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(markdownDirectory, file).Replace(Path.DirectorySeparatorChar, '-'))
            .Select(name => name[..name.IndexOf('.')])
            .ToHashSet(StringComparer.Ordinal);

        var wrong = Directory.EnumerateFiles(appDirectory, "*.*", SearchOption.AllDirectories)
            .Where(file => file.EndsWith(".md", StringComparison.Ordinal) || file.EndsWith(".razor", StringComparison.Ordinal))
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}") && !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .SelectMany(file => ContentLinkRegex().Matches(File.ReadAllText(file))
                .Select(match => match.Groups["name"].Value)
                .Where(name => name != "Markdown" && !contentNames.Contains(name))
                .Select(name => $"{Path.GetFileName(file)}: {name}"))
            .ToList();

        Assert.IsEmpty(wrong, $"Links not cased as their files: {string.Join(", ", wrong)}");
    }

    private static DirectoryInfo RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Directory.Build.props")))
            directory = directory.Parent;
        return directory ?? throw new InvalidOperationException("Repository root not found.");
    }
}