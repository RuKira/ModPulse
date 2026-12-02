using System.Security.Cryptography;
using System.Text;

namespace ModPulse.Gui.Services;

/// <summary>
/// Keeps the GitHub token out of plain text in the settings file. On Windows it's encrypted with DPAPI (readable only by
/// the same Windows user on the same PC). Elsewhere there's no DPAPI: the token is stored encoded, and the settings file
/// is readable only by the user (see <see cref="GuiSettingsStore"/>).
/// </summary>
public static class TokenProtector
{
    private const string PlainPrefix = "plain:";

    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("ModPulse.GitHubToken");

    /// <summary>The token protected for the current user, as text; null for an empty token.</summary>
    public static string? Protect(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        var bytes = Encoding.UTF8.GetBytes(token.Trim());
        if (!OperatingSystem.IsWindows())
        {
            return PlainPrefix + Convert.ToBase64String(bytes);
        }

        return Convert.ToBase64String(ProtectedData.Protect(bytes, Entropy, DataProtectionScope.CurrentUser));
    }

    /// <summary>The saved token, or null when there is none or it can't be read (another user or PC).</summary>
    public static string? Unprotect(string? protectedToken)
    {
        if (string.IsNullOrWhiteSpace(protectedToken))
        {
            return null;
        }

        try
        {
            if (protectedToken.StartsWith(PlainPrefix, StringComparison.Ordinal))
            {
                return Encoding.UTF8.GetString(Convert.FromBase64String(protectedToken[PlainPrefix.Length..]));
            }

            if (!OperatingSystem.IsWindows())
            {
                return null;
            }

            var bytes = ProtectedData.Unprotect(
                Convert.FromBase64String(protectedToken),
                Entropy,
                DataProtectionScope.CurrentUser
            );
            return Encoding.UTF8.GetString(bytes);
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException)
        {
            return null;
        }
    }
}
