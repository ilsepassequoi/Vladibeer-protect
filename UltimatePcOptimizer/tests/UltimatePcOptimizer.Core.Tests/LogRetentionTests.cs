using UltimatePcOptimizer.Core.Logging;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class LogRetentionTests
{
    private static string Seed(params string[] names)
    {
        var dir = Path.Combine(Path.GetTempPath(), "upo-logs-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        foreach (var n in names) File.WriteAllText(Path.Combine(dir, n), "x");
        return dir;
    }

    [Fact]
    public void Deletes_logs_older_than_window()
    {
        var now = new DateTime(2026, 12, 18);
        var dir = Seed("upo-20261101.log", "upo-20261217.log", "upo-20261218.log");
        try
        {
            var deleted = LogRetention.PruneDailyLogs(dir, keepDays: 30, now);
            Assert.Equal(1, deleted); // only 2026-11-01 is older than 30 days
            Assert.False(File.Exists(Path.Combine(dir, "upo-20261101.log")));
            Assert.True(File.Exists(Path.Combine(dir, "upo-20261217.log")));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void Ignores_non_dated_files()
    {
        var now = new DateTime(2026, 12, 18);
        var dir = Seed("upo-notadate.log", "readme.txt");
        try
        {
            Assert.Equal(0, LogRetention.PruneDailyLogs(dir, keepDays: 1, now));
            Assert.True(File.Exists(Path.Combine(dir, "upo-notadate.log")));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void Missing_directory_is_noop()
        => Assert.Equal(0, LogRetention.PruneDailyLogs(
            Path.Combine(Path.GetTempPath(), "upo-nope-" + Guid.NewGuid().ToString("N")), 30, DateTime.Now));
}
