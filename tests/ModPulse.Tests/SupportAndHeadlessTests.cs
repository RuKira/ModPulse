using System.Text;
using ModPulse.Models;
using ModPulse.Services;
using ModPulse.Utils;

namespace ModPulse.Tests;

/// <summary>2.0.0 support helpers: support files, VOID Support, and the headless list.</summary>
public sealed class SupportAndHeadlessTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "modpulse-support-tests", Guid.NewGuid().ToString("N"));

    public SupportAndHeadlessTests()
    {
        Directory.CreateDirectory(_root);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
            // Best effort.
        }
    }

    private string Touch(string relative, DateTime? written = null)
    {
        var path = Path.Combine(_root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "x");
        if (written is { } time)
        {
            File.SetLastWriteTimeUtc(path, time);
        }

        return path;
    }

    // ----- Support files -----

    [Fact]
    public void Support_files_are_the_newest_of_each_kind()
    {
        var day1 = new DateTime(2026, 11, 20, 0, 0, 0, DateTimeKind.Utc);
        var day2 = day1.AddDays(1);
        Touch(@"SPT_Runtime\user\logs\spt\spt20261120.log", day1);
        var serverLog = Touch(@"SPT_Runtime\user\logs\spt\spt20261121.log", day2);
        Touch(@"SPT_Runtime\user\profiles\aaa.json", day1);
        var profile = Touch(@"SPT_Runtime\user\profiles\bbb.json", day2);
        var bepInEx = Touch(@"BepInEx\LogOutput.log");
        var oldSession = Path.GetDirectoryName(Touch(@"Logs\log_2026.11.19_1-00-00_0.16.9\2026.11.19_1-00-00_0.16.9 traces.log"))!;
        var client = Touch(@"Logs\log_2026.11.21_1-00-00_0.16.9\2026.11.21_1-00-00_0.16.9 traces.log");
        Touch(@"Logs\log_2026.11.21_1-00-00_0.16.9\2026.11.21_1-00-00_0.16.9 errors.log");
        Directory.SetLastWriteTimeUtc(oldSession, day1);
        Directory.SetLastWriteTimeUtc(Path.GetDirectoryName(client)!, day2);

        var files = SupportFiles.Find(new SptInstallation(_root, Path.Combine(_root, "SPT_Runtime"), SptServerKind.DotNet));

        Assert.Equal(["Server log", "Profile", "BepInEx log", "Client log"], files.Select(f => f.Label));
        Assert.Equal([serverLog, profile, bepInEx, client], files.Select(f => f.Path));
    }

    [Fact]
    public void Missing_support_files_are_left_out_and_folder_case_is_ignored()
    {
        var bepInEx = Touch(@"bepinex\LogOutput.log");

        var files = SupportFiles.Find(new SptInstallation(_root, Path.Combine(_root, "SPT"), SptServerKind.DotNet));

        var only = Assert.Single(files);
        Assert.Equal("BepInEx log", only.Label);
        Assert.Equal(bepInEx, only.Path, ignoreCase: true);
    }

    // ----- VOID Support -----

    private static Mod Local(string name, string guid)
    {
        return new Mod
        {
            Guid = guid,
            FilePath = $@"F:\SPT\BepInEx\plugins\{name}.dll",
            IsServerMod = false,
            LocalName = name,
            LocalAuthor = "Author",
            LocalVersion = "1.0.0",
        };
    }

    private static Mod OnForge(string name)
    {
        var mod = Local(name, "com.forge." + name);
        mod.UpdateFromApiMatch(new ModSearchResult(1, null, name, name, null, null, 0, null, "https://sp-mod.com/mod/1", null, []));
        return mod;
    }

    private static ModCheckResult Result(SemanticVersioning.Version spt, params Mod[] mods)
    {
        return new ModCheckResult { SptVersion = spt, Mods = mods };
    }

    [Fact]
    public void Off_forge_mods_void_support_on_spt_4()
    {
        var result = Result(new(4, 1, 6), OnForge("Forge Mod"), Local("Zeta Local", "z"), Local("alpha local", "a"));

        Assert.Equal(["alpha local", "Zeta Local"], SupportPolicy.VoidSupportMods(result).Select(m => m.DisplayName));
        Assert.Contains("2 mods aren't from the Forge", SupportPolicy.VoidSupportSentence(2));
        Assert.Contains("1 mod isn't from the Forge", SupportPolicy.VoidSupportSentence(1));
    }

    [Fact]
    public void Spt_3_installs_never_show_void_support()
    {
        Assert.Empty(SupportPolicy.VoidSupportMods(Result(new(3, 11, 5), Local("Local", "l"))));
        Assert.False(SupportPolicy.IsSupportedSpt(new(3, 11, 5)));
        Assert.True(SupportPolicy.IsSupportedSpt(new(4, 0, 14)));
    }

    // ----- Headless list -----

    private static IReadOnlyDictionary<string, HeadlessEntry> Parse(string json)
    {
        return HeadlessList.Parse(new MemoryStream(Encoding.UTF8.GetBytes(json)));
    }

    [Fact]
    public void Headless_entries_are_found_by_any_of_a_mods_guids()
    {
        var entries = Parse(
            """{"schemaVersion":1,"mods":[{"guid":"me.sol.sain","name":"SAIN","role":"Required"},{"guid":"com.ui.thing","role":"NotNeeded"}]}"""
        );
        var sain = Local("SAIN", "ME.SOL.SAIN");
        var ui = Local("UI Thing", "com.ui.thing.client");
        ui.AlternateGuids.Add("com.ui.thing");

        Assert.Equal(HeadlessRole.Required, HeadlessList.Find(sain, entries)!.Role);
        Assert.Equal(HeadlessRole.NotNeeded, HeadlessList.Find(ui, entries)!.Role);
        Assert.Null(HeadlessList.Find(Local("Other", "com.other"), entries));
    }

    [Fact]
    public void Fika_is_detected_by_its_client_plugin()
    {
        Assert.True(HeadlessList.IsFikaInstalled([Local("Fika", "com.fika.core")]));
        Assert.False(HeadlessList.IsFikaInstalled([Local("Other", "com.other")]));
    }

    [Fact]
    public void Built_in_headless_list_loads()
    {
        Assert.Equal(HeadlessRole.Required, HeadlessList.Entries["me.sol.sain"].Role);
    }
}
