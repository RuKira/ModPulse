using System.IO;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ModPulse.Configuration;
using ModPulse.Gui.Services;
using ModPulse.Gui.ViewModels;
using ModPulse.Models;
using ModPulse.Services;
using ModPulse.Services.Interfaces;
using ModPulse.Utils;

namespace ModPulse.Gui.Tests;

/// <summary>2.0.0 GUI features: VOID Support, headless tags, expand/collapse all, and Copy for support.</summary>
public sealed class SupportGuiTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "modpulse-gui-support", Guid.NewGuid().ToString("N"));
    private readonly Shell _shell = new();

    public SupportGuiTests()
    {
        Directory.CreateDirectory(_dir);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_dir, recursive: true);
        }
        catch (IOException)
        {
            // Best effort.
        }
    }

    private MainViewModel Create()
    {
        IIgnoredUpdateStore NewIgnoreStore()
        {
            return new IgnoredUpdateStore(
                Options.Create(new IgnoredUpdateOptions { FilePath = Path.Combine(_dir, "ignored.json"), RemoteUrl = null }),
                NullLogger<IgnoredUpdateStore>.Instance
            );
        }

        return new MainViewModel(new NoRunner(), new MemorySettings(), _shell, NewIgnoreStore, () => new DateTime(2026, 11, 26, 12, 0, 0));
    }

    private ModCheckResult Result(SemanticVersioning.Version spt, params Mod[] mods)
    {
        return new ModCheckResult
        {
            GamePath = _dir,
            Installation = new SptInstallation(_dir, Path.Combine(_dir, "SPT_Runtime"), SptServerKind.DotNet),
            SptVersion = spt,
            ForgeSptVersion = spt,
            Mods = mods,
        };
    }

    [Fact]
    public void Off_forge_mods_on_spt_4_show_void_support()
    {
        var vm = Create();

        vm.ShowResult(Result(new(4, 1, 6), TestMods.UpToDate("On Forge"), TestMods.Local("Local Mod")));

        Assert.Equal("VOID Support", vm.VoidSupportText);
        Assert.Contains("Local Mod", vm.VoidSupportDetail);
        Assert.StartsWith("**VOID Support**", vm.BuildSummary());
        Assert.True(vm.CanCopySupportFiles);
    }

    [Fact]
    public void Spt_3_has_no_void_support_or_support_files()
    {
        var vm = Create();

        vm.ShowResult(Result(new(3, 11, 5), TestMods.Local("Local Mod")));

        Assert.Null(vm.VoidSupportText);
        Assert.False(vm.CanCopySupportFiles);
    }

    [Fact]
    public void Headless_tags_only_appear_when_fika_is_installed()
    {
        var withFika = Create();
        withFika.ShowResult(
            Result(new(4, 1, 6), TestMods.Local("Fika", guid: "com.fika.core"), TestMods.Local("SAIN", guid: "me.sol.sain"))
        );
        Assert.Equal("Headless", withFika.AllMods.Single(r => r.Name == "SAIN").HeadlessTag);

        var withoutFika = Create();
        withoutFika.ShowResult(Result(new(4, 1, 6), TestMods.Local("SAIN", guid: "me.sol.sain")));
        Assert.Null(withoutFika.AllMods.Single().HeadlessTag);
    }

    [Fact]
    public void Expand_and_collapse_all_reach_every_node()
    {
        var vm = Create();
        var leaf = new DependencyNodeItem { Name = "Leaf", Version = "1" };
        var root = new DependencyNodeItem
        {
            Name = "Root",
            Version = "1",
            Children = [new DependencyNodeItem { Name = "Mid", Version = "1", Children = [leaf] }],
        };
        vm.DependencyTree.Add(root);

        vm.ExpandAllDependenciesCommand.Execute(null);
        Assert.All(root.SelfAndDescendants(), n => Assert.True(n.IsExpanded));

        vm.CollapseAllDependenciesCommand.Execute(null);
        Assert.All(root.SelfAndDescendants(), n => Assert.False(n.IsExpanded));
    }

    [Fact]
    public async Task Copy_for_support_copies_the_found_files_and_a_summary()
    {
        var log = Path.Combine(_dir, "BepInEx", "LogOutput.log");
        Directory.CreateDirectory(Path.GetDirectoryName(log)!);
        await File.WriteAllTextAsync(log, "bepinex log");
        var vm = Create();
        vm.ShowResult(Result(new(4, 1, 6), TestMods.UpToDate("On Forge")));

        await vm.CopySupportFilesCommand.ExecuteAsync(null);

        Assert.Equal(["LogOutput.log", "modpulse-summary.txt"], _shell.CopiedFiles.Select(Path.GetFileName));
        Assert.Equal("bepinex log", await File.ReadAllTextAsync(_shell.CopiedFiles[0]));
        Assert.Contains("Not found: Server log, Profile, Client log.", vm.Activity.Last().Text);

        Directory.Delete(Path.GetDirectoryName(_shell.CopiedFiles[0])!, recursive: true);
    }

    // ----- Fakes -----

    private sealed class Shell : IShell
    {
        public List<string> CopiedFiles { get; } = [];

        public void OpenUrl(string url) { }

        public void OpenInExplorer(string path) { }

        public Task<string?> PickFolderAsync(string? startPath)
        {
            return Task.FromResult<string?>(null);
        }

        public Task CopyTextAsync(string text)
        {
            return Task.CompletedTask;
        }

        public Task<bool> CopyFilesAsync(IReadOnlyList<string> paths)
        {
            CopiedFiles.AddRange(paths);
            return Task.FromResult(true);
        }

        public Task<bool> ConfirmAsync(string title, string message)
        {
            return Task.FromResult(true);
        }

        public Task InformAsync(string title, string message)
        {
            return Task.CompletedTask;
        }

        public Task<string?> AskAsync(string title, string message, string? initial = null, bool isSecret = false, string okText = "OK")
        {
            return Task.FromResult<string?>(null);
        }
    }

    private sealed class MemorySettings : IGuiSettingsStore
    {
        private GuiSettings _settings = new();

        public GuiSettings Load()
        {
            return _settings;
        }

        public void Save(GuiSettings settings)
        {
            _settings = settings;
        }
    }

    private sealed class NoRunner : IModCheckRunner
    {
        public Task<ModCheckResult> RunAsync(
            string gamePath,
            ModCheckRunOptions options,
            IProgress<RunUpdate> updates,
            CancellationToken cancellationToken
        )
        {
            return Task.FromResult(new ModCheckResult());
        }
    }
}
