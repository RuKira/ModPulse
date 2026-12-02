using ModPulse.Models;

namespace ModPulse.Services;

/// <summary>
/// What official SPT support covers. Support is only given for SPT 4.0 and newer, and only for setups made of Forge
/// mods: a mod that isn't on the Forge voids support ("VOID Support").
/// </summary>
public static class SupportPolicy
{
    /// <summary>The label shown when an install has mods that aren't from the Forge.</summary>
    public const string VoidSupportLabel = "VOID Support";

    /// <summary>Whether official support is given for this SPT version (4.0 and newer).</summary>
    public static bool IsSupportedSpt(SemanticVersioning.Version? sptVersion)
    {
        return sptVersion is { Major: >= 4 };
    }

    /// <summary>
    /// The mods that void support: on SPT 4.0+, every mod that isn't on the Forge (GitHub-linked ones included).
    /// Addons and bundled parts belong to Forge mods and don't count. Empty for older SPT, which isn't supported anyway.
    /// </summary>
    public static IReadOnlyList<Mod> VoidSupportMods(ModCheckResult result)
    {
        if (!IsSupportedSpt(result.SptVersion))
        {
            return [];
        }

        return result.Mods.Where(m => !m.IsMatched && !m.BelongsToAnotherMod)
            .OrderBy(m => m.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>One sentence explaining the VOID Support warning for <paramref name="count"/> mods.</summary>
    public static string VoidSupportSentence(int count)
    {
        var mods = count == 1 ? "1 mod isn't" : $"{count} mods aren't";
        return $"{mods} from the Forge, so official SPT support can't help with this setup. Remove them, or ask their authors for help.";
    }
}
