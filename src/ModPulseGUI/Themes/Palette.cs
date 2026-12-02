using System.Xml.Linq;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace ModPulse.Gui.Themes;

/// <summary>
/// Loads the color palette: the personal <c>Colors.local.xaml</c> when it was embedded at build time, otherwise the
/// neutral <c>Colors.default.xaml</c>. Each <c>Color.X</c> becomes a <c>Color.X</c> resource and a frozen
/// <c>Brush.X</c> brush, which every style refers to.
/// </summary>
public static class Palette
{
    private const string LocalResource = "ModPulse.Gui.Colors.local.xaml";
    private const string DefaultResource = "ModPulse.Gui.Colors.default.xaml";

    /// <summary>Adds the palette's colors and brushes to <paramref name="resources"/>.</summary>
    public static void Apply(IResourceDictionary resources)
    {
        foreach (var (key, color) in Load())
        {
            resources[key] = color;
            resources["Brush." + key["Color.".Length..]] = new ImmutableSolidColorBrush(color);
        }
    }

    /// <summary>The palette's colors by key (<c>Color.Window</c>, <c>Color.Accent</c>, ...).</summary>
    public static IReadOnlyDictionary<string, Color> Load()
    {
        var assembly = typeof(Palette).Assembly;
        using var stream =
            assembly.GetManifestResourceStream(LocalResource) ?? assembly.GetManifestResourceStream(DefaultResource);
        return stream is null ? new Dictionary<string, Color>() : Parse(XDocument.Load(stream));
    }

    /// <summary>
    /// Reads <c>&lt;Color x:Key="Color.X"&gt;#AARRGGBB&lt;/Color&gt;</c> elements, whatever XAML namespace the file uses
    /// (the palette files were written for WPF and are kept as they are).
    /// </summary>
    internal static Dictionary<string, Color> Parse(XDocument document)
    {
        var colors = new Dictionary<string, Color>(StringComparer.Ordinal);
        foreach (var element in document.Descendants().Where(e => e.Name.LocalName == "Color"))
        {
            var key = element.Attributes().FirstOrDefault(a => a.Name.LocalName == "Key")?.Value;
            if (
                key is not null
                && key.StartsWith("Color.", StringComparison.Ordinal)
                && Color.TryParse(element.Value.Trim(), out var color)
            )
            {
                colors[key] = color;
            }
        }

        return colors;
    }
}
