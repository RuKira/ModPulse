using System.IO;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ModPulse.Configuration;
using ModPulse.Gui.Services;
using ModPulse.Gui.Themes;
using ModPulse.Gui.ViewModels;
using ModPulse.Services;

namespace ModPulse.Gui;

public partial class App : Application
{
    private MainWindow? _window;
    private bool _showingError;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
        ApplyPalette();
    }

    public override void OnFrameworkInitializationCompleted()
    {
        // The GUI keeps its own log so it can run alongside the CLI.
        LoggingOptions.LogFileName = "modpulse-gui.log";

        Dispatcher.UIThread.UnhandledException += OnUnhandledException;

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var settingsStore = new GuiSettingsStore();
            var viewModel = new MainViewModel(
                new ModCheckRunner(),
                settingsStore,
                new DesktopShell(() => _window),
                () =>
                    new IgnoredUpdateStore(
                        Options.Create(new IgnoredUpdateOptions()),
                        NullLogger<IgnoredUpdateStore>.Instance
                    )
            );

            _window = new MainWindow(viewModel, settingsStore);
            desktop.MainWindow = _window;

#if DEBUG
            // Debug-only visual check: ModPulseGUI --snapshot <outDir> <gamePath> renders each screen to PNG and exits.
            var args = desktop.Args ?? [];
            if (args.Length >= 3 && args[0] == "--snapshot")
            {
                _window.Opened += (_, _) => _ = Snapshot.RunAsync(_window, viewModel, args[1], args[2]);
            }
#endif
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>
    /// Adds the palette's colors and brushes, and maps them onto the Fluent theme so the controls ModPulse doesn't
    /// restyle (scroll bars, check boxes, the tree, menus) use the same colors.
    /// </summary>
    private void ApplyPalette()
    {
        Palette.Apply(Resources);
        var colors = Palette.Load();
        Color C(string name, Color fallback)
        {
            return colors.TryGetValue("Color." + name, out var c) ? c : fallback;
        }

        if (Styles.OfType<FluentTheme>().FirstOrDefault() is not { } fluent)
        {
            return;
        }

        var window = C("Window", Color.Parse("#18181B"));
        var surface = C("Surface", Color.Parse("#202024"));
        var surfaceAlt = C("SurfaceAlt", Color.Parse("#27272C"));
        var border = C("Border", Color.Parse("#3A3A42"));
        var control = C("Control", Color.Parse("#33333B"));
        var hover = C("ControlHover", Color.Parse("#3E3E47"));
        var pressed = C("ControlPressed", Color.Parse("#4A4A54"));
        var text = C("Text", Color.Parse("#F2F2F2"));
        var muted = C("TextMuted", Color.Parse("#B4B4BC"));
        var dim = C("TextDim", Color.Parse("#7E7E88"));

        fluent.Palettes[ThemeVariant.Dark] = new ColorPaletteResources
        {
            Accent = C("Accent", Color.Parse("#7FB3E0")),
            RegionColor = window,
            AltHigh = window,
            AltMediumHigh = surface,
            AltMedium = surface,
            AltMediumLow = surfaceAlt,
            AltLow = surfaceAlt,
            BaseHigh = text,
            BaseMediumHigh = muted,
            BaseMedium = muted,
            BaseMediumLow = dim,
            BaseLow = border,
            ChromeAltLow = text,
            ChromeBlackHigh = window,
            ChromeBlackMedium = window,
            ChromeBlackMediumLow = surface,
            ChromeBlackLow = surfaceAlt,
            ChromeDisabledHigh = border,
            ChromeDisabledLow = dim,
            ChromeGray = muted,
            ChromeHigh = pressed,
            ChromeMedium = surfaceAlt,
            ChromeMediumLow = surface,
            ChromeLow = window,
            ChromeWhite = text,
            ListLow = control,
            ListMedium = hover,
            ErrorText = C("Bad", Color.Parse("#F28B9B")),
        };
    }

    private void OnUnhandledException(object? sender, DispatcherUnhandledExceptionEventArgs e)
    {
        // Keep the full details somewhere a bug report can point to.
        var crashLog = Path.Combine(LoggingOptions.LogDirectory, "modpulse-gui-crash.log");
        try
        {
            Directory.CreateDirectory(LoggingOptions.LogDirectory);
            File.AppendAllText(
                crashLog,
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {e.Exception}{Environment.NewLine}{Environment.NewLine}"
            );
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Best effort.
        }

        e.Handled = true;

        // One dialog at a time: a repeating error must not stack dialogs.
        if (_showingError)
        {
            return;
        }

        _showingError = true;
        _ = MessageDialog
            .ShowAsync(
                _window,
                "ModPulse",
                $"Something went wrong:\n\n{e.Exception.Message}\n\nDetails were saved to {crashLog}",
                "OK",
                cancelText: null
            )
            .ContinueWith(_ => _showingError = false, TaskScheduler.FromCurrentSynchronizationContext());
    }
}
