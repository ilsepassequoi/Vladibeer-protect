using System.Globalization;

namespace UltimatePcOptimizer.Core.Logging;

/// <summary>
/// Rotating-log housekeeping (spec fiche 14 : journaux rotatifs). Deletes daily log
/// files named <c>upo-yyyyMMdd.log</c> older than a retention window. The current date
/// is injected (not read from the clock) so it is deterministic and unit-tested.
/// </summary>
public static class LogRetention
{
    public const string Prefix = "upo-";
    public const string Suffix = ".log";

    /// <summary>Deletes daily logs older than <paramref name="keepDays"/>. Returns how many were deleted.</summary>
    public static int PruneDailyLogs(string directory, int keepDays, DateTime now)
    {
        if (!Directory.Exists(directory) || keepDays < 0) return 0;
        var cutoff = now.Date.AddDays(-keepDays);
        int deleted = 0;

        foreach (var path in Directory.EnumerateFiles(directory, Prefix + "*" + Suffix))
        {
            var name = Path.GetFileName(path);
            var stamp = name.Substring(Prefix.Length, name.Length - Prefix.Length - Suffix.Length);
            if (!DateTime.TryParseExact(stamp, "yyyyMMdd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var date))
                continue; // not a dated log; leave it
            if (date.Date < cutoff)
            {
                try { File.Delete(path); deleted++; } catch { /* ignore a locked file */ }
            }
        }
        return deleted;
    }
}
