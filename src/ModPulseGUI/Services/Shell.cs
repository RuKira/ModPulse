using System.Diagnostics;
using System.IO;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Platform.Storage;

namespace ModPulse.Gui.Services;

/// <summary>Operating-system actions the view models need (kept behind an interface so they can be tested).</summary>
public interface IShell
{
    /// <summary>Opens an http(s) link in the default browser.</summary>
    void OpenUrl(string url);

    /// <summary>Opens a folder in the file manager (selecting the file on Windows).</summary>
    void OpenInExplorer(string path);

    /// <summary>Asks the user for a folder; null when cancelled.</summary>
    Task<string?> PickFolderAsync(string? startPath);

    /// <summary>Puts text on the clipboard.</summary>
    Task CopyTextAsync(string text);

    /// <summary>Puts files on the clipboard (paste them into Discord or a folder); false when that isn't possible.</summary>
    Task<bool> CopyFilesAsync(IReadOnlyList<string> paths);

    /// <summary>Asks a yes/no question.</summary>
    Task<bool> ConfirmAsync(string title, string message);

    /// <summary>Shows a message with an OK button.</summary>
    Task InformAsync(string title, string message);

    /// <summary>Asks for one line of text (masked when <paramref name="isSecret"/>); null when cancelled.</summary>
    Task<string?> AskAsync(string title, string message, string? initial = null, bool isSecret = false, string okText = "OK");
}

/// <summary>The real implementation for Windows and Linux. Dialogs are owned by the main window.</summary>
public sealed class DesktopShell(Func<Window?> mainWindow) : IShell
{
    public void OpenUrl(string url)
    {
        if (
            !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            && !url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
        )
        {
            return;
        }

        OpenWithSystem(url);
    }

    public void OpenInExplorer(string path)
    {
        if (OperatingSystem.IsWindows())
        {
            if (File.Exists(path))
            {
                TryStart(new ProcessStartInfo("explorer.exe", $"/select,\"{path}\"") { UseShellExecute = true });
            }
            else if (Directory.Exists(path))
            {
                TryStart(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = true });
            }

            return;
        }

        // Linux file managers don't agree on "select this file"; open its folder.
        var folder = File.Exists(path) ? Path.GetDirectoryName(path) : path;
        if (folder is not null && Directory.Exists(folder))
        {
            OpenWithSystem(folder);
        }
    }

    public async Task<string?> PickFolderAsync(string? startPath)
    {
        if (mainWindow()?.StorageProvider is not { CanPickFolder: true } storage)
        {
            return null;
        }

        var options = new FolderPickerOpenOptions { Title = "Choose your SPT folder (the game root)" };
        if (!string.IsNullOrWhiteSpace(startPath) && Directory.Exists(startPath))
        {
            options.SuggestedStartLocation = await storage.TryGetFolderFromPathAsync(startPath);
        }

        var picked = await storage.OpenFolderPickerAsync(options);
        return picked.Count > 0 ? picked[0].TryGetLocalPath() : null;
    }

    public async Task CopyTextAsync(string text)
    {
        if (mainWindow()?.Clipboard is { } clipboard)
        {
            await clipboard.SetTextAsync(text);
        }
    }

    public async Task<bool> CopyFilesAsync(IReadOnlyList<string> paths)
    {
        if (mainWindow() is not { Clipboard: { } clipboard, StorageProvider: { } storage })
        {
            return false;
        }

        try
        {
            var files = new List<IStorageItem>();
            foreach (var path in paths)
            {
                if (await storage.TryGetFileFromPathAsync(path) is { } file)
                {
                    files.Add(file);
                }
            }

            if (files.Count == 0)
            {
                return false;
            }

            await clipboard.SetFilesAsync(files);
            return true;
        }
        catch (Exception ex) when (ex is NotSupportedException or InvalidOperationException or PlatformNotSupportedException)
        {
            return false;
        }
    }

    public async Task<bool> ConfirmAsync(string title, string message)
    {
        return await MessageDialog.ShowAsync(mainWindow(), title, message, "Yes", "No") == true;
    }

    public async Task InformAsync(string title, string message)
    {
        await MessageDialog.ShowAsync(mainWindow(), title, message, "OK", cancelText: null);
    }

    public Task<string?> AskAsync(string title, string message, string? initial = null, bool isSecret = false, string okText = "OK")
    {
        return InputDialog.AskAsync(mainWindow(), title, message, initial, isSecret, okText);
    }

    private static void OpenWithSystem(string target)
    {
        if (OperatingSystem.IsWindows())
        {
            TryStart(new ProcessStartInfo(target) { UseShellExecute = true });
        }
        else if (OperatingSystem.IsMacOS())
        {
            TryStart(new ProcessStartInfo("open", [target]));
        }
        else
        {
            TryStart(new ProcessStartInfo("xdg-open", [target]));
        }
    }

    private static void TryStart(ProcessStartInfo info)
    {
        try
        {
            Process.Start(info)?.Dispose();
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            // Nothing useful to do if the system refuses.
        }
    }
}
