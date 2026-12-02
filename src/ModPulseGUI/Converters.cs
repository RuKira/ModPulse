using System.Collections;
using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;
using ModPulse.Gui.Services;
using ModPulse.Gui.ViewModels;

namespace ModPulse.Gui;

/// <summary>True when the bound value's text equals the parameter (e.g. an enum value name).</summary>
public sealed class EqualsConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return string.Equals(value?.ToString(), parameter?.ToString(), StringComparison.Ordinal);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

/// <summary>
/// True when the value has something in it: true, a non-empty string, a non-zero number, a non-empty collection, or any
/// other non-null object. Pass "invert" as the parameter to flip it. Used for <c>IsVisible</c>.
/// </summary>
public sealed class HasValueConverter : IValueConverter
{
    public static bool HasValue(object? value)
    {
        return value switch
        {
            null => false,
            bool b => b,
            string s => !string.IsNullOrWhiteSpace(s),
            int i => i != 0,
            ICollection c => c.Count > 0,
            _ => true,
        };
    }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var has = HasValue(value);
        return string.Equals(parameter?.ToString(), "invert", StringComparison.OrdinalIgnoreCase) ? !has : has;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

/// <summary>Looks up a palette brush by name (<c>Brush.X</c>).</summary>
internal static class Brushes
{
    public static IBrush Get(string name)
    {
        return Application.Current?.Resources.TryGetResource("Brush." + name, null, out var value) == true
            && value is IBrush brush
            ? brush
            : Avalonia.Media.Brushes.Gray;
    }
}

/// <summary>The color of a mod's status pill.</summary>
public sealed class StatusBrushConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return Brushes.Get(
            value switch
            {
                ModStatusKind.Incompatible => "Bad",
                ModStatusKind.Update or ModStatusKind.Blocked => "Update",
                ModStatusKind.UpToDate or ModStatusKind.Newer or ModStatusKind.Bundled => "Ok",
                ModStatusKind.NotOnForge => "Info",
                _ => parameter as string ?? "TextMuted",
            }
        );
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

/// <summary>The dot color of an activity log line.</summary>
public sealed class LogLevelBrushConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return Brushes.Get(
            value switch
            {
                RunLogLevel.Success => "Ok",
                RunLogLevel.Warning => "Update",
                RunLogLevel.Error => "Bad",
                _ => "TextDim",
            }
        );
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

/// <summary>Bad (red) when false, the normal text color when true: dependency tree nodes that aren't installed.</summary>
public sealed class InstalledBrushConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return Brushes.Get(value is false ? "Bad" : "Text");
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
