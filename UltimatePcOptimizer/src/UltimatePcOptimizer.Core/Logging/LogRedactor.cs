using System.Text.RegularExpressions;

namespace UltimatePcOptimizer.Core.Logging;

/// <summary>
/// Scrubs secrets and personal data out of log text before it is written (spec fiche 14:
/// "journalisation sans secrets", and the duty to keep the user's data private). Pure and
/// unit-tested; a log implementation must run every message through it.
/// <para>
/// It redacts, keeping the surrounding structure so the log stays diagnosable:
/// <list type="bullet">
///   <item>the user-name segment of a Windows profile path
///   (<c>C:\Users\&lt;name&gt;\…</c> → <c>C:\Users\***\…</c>), so logs never carry who the
///   user is;</item>
///   <item>the value of a credential-shaped key/value pair
///   (<c>password=…</c>, <c>token: …</c>, <c>api_key=…</c> → key + <c>***</c>);</item>
///   <item>a bearer token (<c>Bearer &lt;token&gt;</c> → <c>Bearer ***</c>).</item>
/// </list>
/// It deliberately does not touch ordinary keys such as a registry path, so real operation
/// detail survives.
/// </para>
/// </summary>
public static class LogRedactor
{
    public const string Placeholder = "***";

    // C:\Users\<name>\...  or  /Users/<name>/...  — hide only the user-name segment.
    private static readonly Regex UserProfile = new(
        @"(?<prefix>[A-Za-z]:[\\/]+Users[\\/]+)(?<user>[^\\/]+)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // password/token/secret/api(_|-)key = value  (value up to whitespace or a delimiter).
    private static readonly Regex KeyValueSecret = new(
        @"(?<key>\b(?:password|passwd|pwd|secret|token|api[_-]?key)\b)(?<sep>\s*[:=]\s*)(?<val>[^\s,;""']+)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // Bearer <token>
    private static readonly Regex BearerToken = new(
        @"\bBearer\s+(?<val>[^\s,;""']+)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static string Redact(string? text)
    {
        if (string.IsNullOrEmpty(text)) return text ?? string.Empty;
        var s = UserProfile.Replace(text, m => m.Groups["prefix"].Value + Placeholder);
        s = KeyValueSecret.Replace(s, m => m.Groups["key"].Value + m.Groups["sep"].Value + Placeholder);
        s = BearerToken.Replace(s, "Bearer " + Placeholder);
        return s;
    }
}
