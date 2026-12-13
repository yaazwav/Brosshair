using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Brosshair.App.Tests;

/// <summary>
/// Guards the XAML theme dictionaries: light and dark must expose the same keys and every
/// DynamicResource/StaticResource reference must point at something that exists.
/// </summary>
public class XamlResourceTests
{
    private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2006/xaml";

    private static string AppSourceDirectory()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "src", "Brosshair.App");
            if (Directory.Exists(candidate)) return candidate;
        }

        throw new DirectoryNotFoundException("src/Brosshair.App bulunamadı; testler kaynak ağacından çalıştırılmalı.");
    }

    private static string[] XamlFiles()
    {
        var separator = Path.DirectorySeparatorChar;
        return Directory
            .EnumerateFiles(AppSourceDirectory(), "*.xaml", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{separator}obj{separator}") && !path.Contains($"{separator}bin{separator}"))
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToArray();
    }

    private static HashSet<string> Keys(string file) =>
        XDocument.Load(file).Descendants()
            .Attributes(Xaml + "Key")
            .Select(attribute => attribute.Value)
            .ToHashSet(StringComparer.Ordinal);

    [Fact]
    public void LightAndDarkThemesDefineTheSameKeys()
    {
        var app = AppSourceDirectory();
        var light = Keys(Path.Combine(app, "Themes", "Light.xaml"));
        var dark = Keys(Path.Combine(app, "Themes", "Dark.xaml"));

        Assert.Equal(light.OrderBy(key => key, StringComparer.Ordinal), dark.OrderBy(key => key, StringComparer.Ordinal));
    }

    [Fact]
    public void EveryResourceReferenceHasADefinition()
    {
        var documents = XamlFiles().Select(path => (Path: path, Document: XDocument.Load(path))).ToArray();
        var defined = documents
            .SelectMany(entry => entry.Document.Descendants().Attributes(Xaml + "Key"))
            .Select(attribute => attribute.Value)
            .ToHashSet(StringComparer.Ordinal);

        var missing = new List<string>();
        foreach (var (path, document) in documents)
        {
            foreach (var attribute in document.Descendants().Attributes())
            {
                foreach (Match match in Regex.Matches(attribute.Value, @"\{(?:DynamicResource|StaticResource)\s+([^}\s]+)\}"))
                {
                    var key = match.Groups[1].Value;
                    if (!defined.Contains(key)) missing.Add($"{Path.GetFileName(path)}: {key}");
                }
            }
        }

        Assert.Empty(missing.Distinct());
    }
}
