using UltimatePcOptimizer.Core.Backup;
using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Reporting;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class EngineTests
{
    private static Recommendation Rec(string ruleId, string key, string value) => new()
    {
        RuleId = ruleId, Title = ruleId, Explanation = "", ExpectedEffect = "", RollbackPlan = "revert",
        Change = new PlannedChange { Kind = ChangeKind.RegistryValue, Target = key, DesiredValue = value, BackupKey = key }
    };

    [Fact]
    public void DetectConflicts_finds_same_key_different_value()
    {
        var conflicts = RuleEngine.DetectConflicts(new[]
        {
            Rec("A", "HKCU\\X\\V", "1"),
            Rec("B", "HKCU\\X\\V", "0"),
        });
        Assert.Single(conflicts);
    }

    [Fact]
    public void DetectConflicts_ignores_same_key_same_value()
    {
        var conflicts = RuleEngine.DetectConflicts(new[]
        {
            Rec("A", "HKCU\\X\\V", "1"),
            Rec("B", "HKCU\\X\\V", "1"),
        });
        Assert.Empty(conflicts);
    }
}

public class BackupStoreTests
{
    [Fact]
    public async Task Capture_then_get_roundtrips()
    {
        var dir = Path.Combine(Path.GetTempPath(), "upo-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new JsonBackupStore(dir);
            var entry = new BackupEntry("HKCU\\A\\B", "RULE", "old", "new", DateTimeOffset.UtcNow, Guid.NewGuid());
            var token = await store.CaptureAsync(entry);

            var loaded = await store.GetAsync(token);
            Assert.NotNull(loaded);
            Assert.Equal("old", loaded!.PriorValue);
            Assert.Equal("new", loaded.AppliedValue);

            var all = await store.ListAsync();
            Assert.Single(all);

            await store.RemoveAsync(token);
            Assert.Empty(await store.ListAsync());
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }

    [Fact]
    public async Task Capture_records_null_prior_value_for_new_key()
    {
        var dir = Path.Combine(Path.GetTempPath(), "upo-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new JsonBackupStore(dir);
            var token = await store.CaptureAsync(
                new BackupEntry("HKCU\\New", "RULE", null, "1", DateTimeOffset.UtcNow, Guid.NewGuid()));
            var loaded = await store.GetAsync(token);
            Assert.Null(loaded!.PriorValue); // restore of this = delete the value
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }
}

public class ReportTests
{
    [Fact]
    public void Html_report_includes_sources_and_no_fabricated_score()
    {
        var finding = new AuditFinding("F1", "Titre", "Explication",
            FindingStatus.Confirmed, FindingCategory.Stability, new[] { "WMI:Win32_DiskDrive" });
        var report = new AuditReport(Guid.NewGuid(), DateTimeOffset.UtcNow,
            Build.Inventory(), new[] { finding }, Array.Empty<Recommendation>());

        var html = HtmlReportWriter.Render(report);

        Assert.Contains("WMI:Win32_DiskDrive", html);
        Assert.Contains("Lecture seule", html);
        Assert.DoesNotContain("Score global", html); // fiche 07/28: no opaque single score
    }

    [Fact]
    public void Html_report_includes_games_streaming_cleanup_sections()
    {
        var inv = Build.Inventory() with
        {
            DetectedGames = new[] { new GameInfo("fortnite", "Fortnite", null, "test") },
            StreamingTools = new[] { new StreamingToolInfo("obs", "OBS Studio", true, "test") },
            Cleanup = new CleanupScan(new[]
            {
                new CleanupItem(CleanupCategory.UserTemp, "junk", 3L * 1024 * 1024 * 1024, false, null)
            }),
            TopProcesses = new[] { new ProcessSnapshot(1, "chrome", null, null, 5, 500L * 1024 * 1024, TimeSpan.Zero) },
        };
        var report = new AuditReport(Guid.NewGuid(), DateTimeOffset.UtcNow, inv,
            Array.Empty<AuditFinding>(), Array.Empty<Recommendation>());

        var html = HtmlReportWriter.Render(report);
        Assert.Contains("Fortnite", html);
        Assert.Contains("OBS Studio", html);
        Assert.Contains("Nettoyage temporaire", html);
        Assert.Contains("chrome", html);
    }
}
