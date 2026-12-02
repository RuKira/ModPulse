using System.Text.Json;
using System.Text.Json.Serialization;
using ModPulse.Models;

namespace ModPulse.Services;

/// <summary>What a mod means for a Fika headless client.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<HeadlessRole>))]
public enum HeadlessRole
{
    /// <summary>Must also be installed on the headless client (e.g. AI mods: the headless client runs the AI).</summary>
    Required,

    /// <summary>Not needed on the headless client (e.g. UI, audio or visual-only mods).</summary>
    NotNeeded,
}

/// <summary>An entry of the community headless list.</summary>
public sealed record HeadlessEntry(
    [property: JsonPropertyName("guid")] string Guid,
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("role")] HeadlessRole Role,
    [property: JsonPropertyName("forgeUrl")] string? ForgeUrl = null
);

/// <summary>The headless list document.</summary>
public sealed record HeadlessListFile(
    [property: JsonPropertyName("schemaVersion")] int SchemaVersion,
    [property: JsonPropertyName("mods")] List<HeadlessEntry> Mods
);

/// <summary>
/// The community list of mods that are required (or not needed) on a Fika headless client, embedded from
/// <c>community/headless-mods.json</c>. It only matters when Fika is installed.
/// </summary>
public static class HeadlessList
{
    /// <summary>The Fika client's plugin GUID; its presence means Fika is installed.</summary>
    public const string FikaCoreGuid = "com.fika.core";

    private const string ResourceName = "ModPulse.Community.headless-mods.json";

    private static readonly Lazy<IReadOnlyDictionary<string, HeadlessEntry>> _entries = new(Read);

    /// <summary>The embedded entries by GUID (case-insensitive).</summary>
    public static IReadOnlyDictionary<string, HeadlessEntry> Entries
    {
        get { return _entries.Value; }
    }

    /// <summary>Whether Fika is installed (its client plugin is among the mods).</summary>
    public static bool IsFikaInstalled(IEnumerable<Mod> mods)
    {
        return mods.Any(m =>
            string.Equals(m.Guid, FikaCoreGuid, StringComparison.OrdinalIgnoreCase)
            || m.AlternateGuids.Contains(FikaCoreGuid, StringComparer.OrdinalIgnoreCase)
        );
    }

    /// <summary>The entry for a mod (by its GUID, alternate GUIDs or Forge GUID), or null.</summary>
    public static HeadlessEntry? Find(Mod mod)
    {
        return Find(mod, Entries);
    }

    internal static HeadlessEntry? Find(Mod mod, IReadOnlyDictionary<string, HeadlessEntry> entries)
    {
        foreach (var guid in new[] { mod.Guid, mod.ApiGuid }.Concat(mod.AlternateGuids))
        {
            if (!string.IsNullOrWhiteSpace(guid) && entries.TryGetValue(guid, out var entry))
            {
                return entry;
            }
        }

        return null;
    }

    internal static IReadOnlyDictionary<string, HeadlessEntry> Parse(Stream json)
    {
        var file = JsonSerializer.Deserialize<HeadlessListFile>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        var result = new Dictionary<string, HeadlessEntry>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in file?.Mods ?? [])
        {
            if (!string.IsNullOrWhiteSpace(entry.Guid))
            {
                result[entry.Guid.Trim()] = entry;
            }
        }

        return result;
    }

    private static IReadOnlyDictionary<string, HeadlessEntry> Read()
    {
        try
        {
            using var stream = typeof(HeadlessList).Assembly.GetManifestResourceStream(ResourceName);
            return stream is null ? new Dictionary<string, HeadlessEntry>() : Parse(stream);
        }
        catch (JsonException)
        {
            return new Dictionary<string, HeadlessEntry>();
        }
    }
}
