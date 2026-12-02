#if DEBUG
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using ModPulse.Gui.ViewModels;
using ModPulse.Services;

namespace ModPulse.Gui;

/// <summary>
/// Debug-only: renders the window to PNG files so the layout can be checked without anyone at the screen.
/// Not compiled into release builds.
/// </summary>
internal static class Snapshot
{
    public static async Task RunAsync(MainWindow window, MainViewModel viewModel, string outDir, string gamePath)
    {
        Directory.CreateDirectory(outDir);
        window.WindowState = WindowState.Normal;
        window.Width = 1360;
        window.Height = 860;

        await Settle();
        Save(window, Path.Combine(outDir, "0-welcome.png"));

        viewModel.GamePath = gamePath;
        var run = viewModel.CheckCommand.ExecuteAsync(null);
        await Task.Delay(1500);
        await Settle();
        Save(window, Path.Combine(outDir, "1-running.png"));
        await run;

        string[] tabs = ["overview", "updates", "incompatible", "dependencies", "not-on-forge", "install-notes", "all-mods"];
        for (var i = 0; i < tabs.Length; i++)
        {
            viewModel.SelectedTabIndex = i;
            await Settle();
            Save(window, Path.Combine(outDir, $"2-{i}-{tabs[i]}.png"));
        }

        // All mods filtered to addons and bundled plugins.
        viewModel.SelectedTabIndex = 6;
        viewModel.ModFilter = "addon";
        viewModel.SelectedMod = viewModel.AllMods.FirstOrDefault(m => m.IsAddon);
        await Settle();
        Save(window, Path.Combine(outDir, "4-addons.png"));
        viewModel.ModFilter = string.Empty;

        // Details pane on the first incompatible or updatable mod.
        viewModel.SelectedMod =
            viewModel.Incompatible.FirstOrDefault() ?? viewModel.Updates.FirstOrDefault() ?? viewModel.AllMods.FirstOrDefault();
        await Settle();
        Save(window, Path.Combine(outDir, "3-details.png"));

        // Off Forge tab with a GitHub-linked mod selected, when there is one.
        if (viewModel.NotOnForge.FirstOrDefault(m => m.IsGitHubLinked) is { } linked)
        {
            viewModel.SelectedTabIndex = 4;
            viewModel.SelectedMod = linked;
            await Settle();
            Save(window, Path.Combine(outDir, "5-github.png"));
        }

        // The link dialog.
        var dialog = new InputDialog(
            "Link to GitHub",
            "Where is ManimalTerminal published? Paste its GitHub repository (owner/repo) or any github.com link to it. ModPulse checks its releases for updates; it never downloads anything.",
            "owner/repo",
            isSecret: false,
            okText: "Link"
        );
        dialog.Show(window);
        await Settle();
        Save(dialog, Path.Combine(outDir, "6-link-dialog.png"));
        dialog.Close();

        // Dependency tree, fully expanded.
        viewModel.SelectedMod = null;
        viewModel.SelectedTabIndex = 3;
        viewModel.ExpandAllDependenciesCommand.Execute(null);
        await Settle();
        Save(window, Path.Combine(outDir, "7-dependencies-expanded.png"));

        // All mods filtered to headless tags (only when Fika is installed).
        viewModel.SelectedTabIndex = 6;
        viewModel.ModFilter = "headless";
        await Settle();
        Save(window, Path.Combine(outDir, "8-headless.png"));
        viewModel.ModFilter = string.Empty;

        File.WriteAllText(Path.Combine(outDir, "summary.md"), viewModel.BuildSummary());
        File.WriteAllLines(
            Path.Combine(outDir, "support-files.txt"),
            SupportFiles.Find(ModPulse.Utils.SptLayout.Resolve(gamePath)!).Select(f => $"{f.Label}: {f.Path}")
        );

        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.Shutdown();
        }
    }

    private static async Task Settle()
    {
        await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
        await Task.Delay(300);
        await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
    }

    private static void Save(TopLevel window, string path)
    {
        var size = new PixelSize((int)Math.Ceiling(window.Bounds.Width), (int)Math.Ceiling(window.Bounds.Height));
        using var bitmap = new RenderTargetBitmap(size);
        bitmap.Render(window);
        bitmap.Save(path, new PngBitmapEncoderOptions());
    }
}
#endif
