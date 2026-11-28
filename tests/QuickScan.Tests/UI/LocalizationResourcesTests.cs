using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace QuickScan.Tests.UI;

public sealed class LocalizationResourcesTests
{
    private static readonly XNamespace XamlNs = "http://schemas.microsoft.com/winfx/2006/xaml";

    [Fact]
    public void GermanAndEnglishDictionaries_HaveIdenticalKeySetsAndNonEmptyValues()
    {
        // Arrange
        var repoRoot = FindRepoRoot();
        var dePath = Path.Combine(repoRoot, "src", "QuickScan.UI", "Resources", "Strings.de.axaml");
        var enPath = Path.Combine(repoRoot, "src", "QuickScan.UI", "Resources", "Strings.en.axaml");

        var deEntries = LoadKeys(dePath);
        var enEntries = LoadKeys(enPath);

        // Assert
        Assert.NotEmpty(deEntries);
        Assert.Equal(enEntries.Keys.OrderBy(k => k), deEntries.Keys.OrderBy(k => k));

        foreach (var (key, value) in deEntries)
        {
            Assert.False(string.IsNullOrWhiteSpace(value), $"German resource '{key}' must not be empty.");
        }

        foreach (var (key, value) in enEntries)
        {
            Assert.False(string.IsNullOrWhiteSpace(value), $"English resource '{key}' must not be empty.");
        }
    }

    private static Dictionary<string, string> LoadKeys(string filePath)
    {
        var doc = XDocument.Load(filePath);
        return doc.Root!
            .Elements()
            .ToDictionary(
                el => el.Attribute(XamlNs + "Key")!.Value,
                el => el.Value);
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "QuickScan.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new DirectoryNotFoundException("Could not locate QuickScan.slnx.");
    }
}
