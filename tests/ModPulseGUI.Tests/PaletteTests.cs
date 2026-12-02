using System.Xml.Linq;
using ModPulse.Gui.Themes;

namespace ModPulse.Gui.Tests;

/// <summary>The palette files keep their WPF format (the release secret holds one), and Avalonia reads them.</summary>
public sealed class PaletteTests
{
    [Fact]
    public void Wpf_palette_colors_are_read()
    {
        var doc = XDocument.Parse(
            """
            <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                                xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                <Color x:Key="Color.Window">#FF18181B</Color>
                <Color x:Key="Color.Accent"> #A9D1F4 </Color>
                <Color x:Key="NotAColor">#FFFFFFFF</Color>
                <Color x:Key="Color.Broken">nope</Color>
            </ResourceDictionary>
            """
        );

        var colors = Palette.Parse(doc);

        Assert.Equal(["Color.Accent", "Color.Window"], colors.Keys.Order());
        Assert.Equal(0xA9, colors["Color.Accent"].R);
        Assert.Equal(0x18, colors["Color.Window"].R);
    }

    [Fact]
    public void Built_in_palette_has_every_color_the_styles_use()
    {
        var colors = Palette.Load();

        foreach (var name in new[] { "Window", "Surface", "SurfaceAlt", "Border", "Control", "ControlHover", "ControlPressed", "Input", "Text", "TextMuted", "TextDim", "Accent", "OnAccent", "Ok", "Update", "Bad", "Legacy", "Info" })
        {
            Assert.True(colors.ContainsKey("Color." + name), $"Color.{name} missing");
        }
    }
}
