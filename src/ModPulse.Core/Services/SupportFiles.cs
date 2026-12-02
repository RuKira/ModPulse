using ModPulse.Utils;

namespace ModPulse.Services;

/// <summary>A file a supporter asks for.</summary>
/// <param name="Label">What it is ("Server log", "Profile", ...).</param>
/// <param name="Path">Where it is.</param>
public sealed record SupportFile(string Label, string Path);

/// <summary>
/// Finds the files SPT support asks for (SPT 4.0 and 4.1): the newest server log, the most recently played profile, the
/// BepInEx log and the newest client traces log. Lookups ignore case, so they also work on Linux file systems.
/// </summary>
public static class SupportFiles
{
    /// <summary>The support files that exist for this install, in the order supporters read them.</summary>
    public static List<SupportFile> Find(SptInstallation install)
    {
        var files = new List<SupportFile>();

        void Add(string label, string? path)
        {
            if (path is not null)
            {
                files.Add(new SupportFile(label, path));
            }
        }

        // <server>/user/logs/spt/spt<yyyymmdd>.log
        Add("Server log", Newest(Dir(install.ServerRoot, "user", "logs", "spt"), "spt*.log"));

        // <server>/user/profiles/<id>.json
        Add("Profile", Newest(Dir(install.ServerRoot, "user", "profiles"), "*.json"));

        // <game>/BepInEx/LogOutput.log
        Add("BepInEx log", FileIn(Dir(install.GameRoot, "BepInEx"), "LogOutput.log"));

        // <game>/Logs/log_<date>_<version>/<date>_<version> traces.log
        var clientLogs = Dir(install.GameRoot, "Logs");
        var newestSession = clientLogs is null
            ? null
            : SafeEnumerate(() => Directory.EnumerateDirectories(clientLogs, "log_*"))
                .OrderByDescending(Directory.GetLastWriteTimeUtc)
                .FirstOrDefault();
        Add("Client log", newestSession is null ? null : Newest(newestSession, "* traces.log"));

        return files;
    }

    /// <summary>The newest file in <paramref name="directory"/> matching <paramref name="pattern"/>, or null.</summary>
    private static string? Newest(string? directory, string pattern)
    {
        if (directory is null)
        {
            return null;
        }

        return SafeEnumerate(() => Directory.EnumerateFiles(directory, pattern, CaseInsensitive))
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .FirstOrDefault();
    }

    private static string? FileIn(string? directory, string name)
    {
        return directory is null
            ? null
            : SafeEnumerate(() => Directory.EnumerateFiles(directory, name, CaseInsensitive)).FirstOrDefault();
    }

    /// <summary>Walks down from <paramref name="root"/>, matching each folder name regardless of case.</summary>
    internal static string? Dir(string root, params string[] names)
    {
        var current = root;
        foreach (var name in names)
        {
            if (!Directory.Exists(current))
            {
                return null;
            }

            var exact = Path.Combine(current, name);
            if (Directory.Exists(exact))
            {
                current = exact;
                continue;
            }

            var match = SafeEnumerate(() => Directory.EnumerateDirectories(current, name, CaseInsensitive)).FirstOrDefault();
            if (match is null)
            {
                return null;
            }

            current = match;
        }

        return Directory.Exists(current) ? current : null;
    }

    private static readonly EnumerationOptions CaseInsensitive = new()
    {
        MatchCasing = MatchCasing.CaseInsensitive,
        IgnoreInaccessible = true,
    };

    private static IEnumerable<string> SafeEnumerate(Func<IEnumerable<string>> enumerate)
    {
        try
        {
            return enumerate().ToList();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }
}
