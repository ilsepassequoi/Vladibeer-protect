namespace UltimatePcOptimizer.Core.Models;

/// <summary>
/// A simple MAJOR.MINOR.PATCH application version (spec fiches 16/17). Pre-release and
/// build metadata (after a <c>-</c> or <c>+</c>) and an optional leading <c>v</c> are
/// tolerated and ignored, so "v1.2.3-beta+ci" parses as 1.2.3. Comparable, so the update
/// logic can order versions deterministically.
/// </summary>
public sealed record AppVersion(int Major, int Minor, int Patch) : IComparable<AppVersion>
{
    public int CompareTo(AppVersion? other)
    {
        if (other is null) return 1;
        int m = Major.CompareTo(other.Major);
        if (m != 0) return m;
        int n = Minor.CompareTo(other.Minor);
        if (n != 0) return n;
        return Patch.CompareTo(other.Patch);
    }

    public static bool operator <(AppVersion a, AppVersion b) => a.CompareTo(b) < 0;
    public static bool operator >(AppVersion a, AppVersion b) => a.CompareTo(b) > 0;
    public static bool operator <=(AppVersion a, AppVersion b) => a.CompareTo(b) <= 0;
    public static bool operator >=(AppVersion a, AppVersion b) => a.CompareTo(b) >= 0;

    public override string ToString() => $"{Major}.{Minor}.{Patch}";

    /// <summary>Parses a version string. Accepts 1 to 3 numeric parts; missing parts are 0.</summary>
    public static bool TryParse(string? s, out AppVersion version)
    {
        version = new AppVersion(0, 0, 0);
        if (string.IsNullOrWhiteSpace(s)) return false;

        var t = s.Trim();
        if (t.Length > 0 && (t[0] == 'v' || t[0] == 'V')) t = t[1..];

        int cut = t.IndexOfAny(new[] { '-', '+' });
        if (cut >= 0) t = t[..cut];

        var parts = t.Split('.');
        if (parts.Length == 0 || parts.Length > 3) return false;

        var nums = new int[3];
        for (int i = 0; i < parts.Length; i++)
        {
            if (!int.TryParse(parts[i], out var n) || n < 0) return false;
            nums[i] = n;
        }
        version = new AppVersion(nums[0], nums[1], nums[2]);
        return true;
    }

    public static AppVersion Parse(string s) =>
        TryParse(s, out var v) ? v : throw new FormatException($"Version invalide : « {s} ».");
}

/// <summary>
/// A release manifest the updater would fetch (spec fiche 17, trust chain). It names the
/// latest version, the minimum version still supported (below which an update is
/// mandatory), the download location and the expected SHA-256 of the package. Fetching the
/// package and verifying its hash and signature are the installer's job, not this model's.
/// </summary>
public sealed record ReleaseManifest(
    AppVersion LatestVersion,
    AppVersion MinimumSupportedVersion,
    string DownloadUrl,
    string Sha256,
    string? Notes = null);
