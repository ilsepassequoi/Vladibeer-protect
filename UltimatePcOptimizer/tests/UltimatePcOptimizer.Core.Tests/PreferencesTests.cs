using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Preferences;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class PreferencesTests
{
    [Fact]
    public async Task Store_adds_and_removes_excluded_ids()
    {
        var dir = Path.Combine(Path.GetTempPath(), "upo-prefs-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new JsonPreferenceStore(dir);
            Assert.Empty(await store.GetExcludedRuleIdsAsync());

            await store.SetExcludedAsync("WIN.GAME_MODE", true);
            await store.SetExcludedAsync("WIN.HAGS", true);
            var excluded = await store.GetExcludedRuleIdsAsync();
            Assert.Contains("WIN.GAME_MODE", excluded);
            Assert.Contains("WIN.HAGS", excluded);

            await store.SetExcludedAsync("WIN.GAME_MODE", false);
            Assert.DoesNotContain("WIN.GAME_MODE", await store.GetExcludedRuleIdsAsync());

            // Persisted across store instances.
            var reopened = new JsonPreferenceStore(dir);
            Assert.Contains("WIN.HAGS", await reopened.GetExcludedRuleIdsAsync());
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public async Task Audit_marks_excluded_recommendations_but_keeps_findings()
    {
        var engine = new RuleEngine(RuleCatalog.Default());
        var audit = new AuditService(new FakeInventoryProvider(
            Build.Inventory(tuning: new Dictionary<string, string?> { ["win.game_mode"] = "0" })), engine);

        // Game Mode is proposed for competitive; exclude it.
        var report = await audit.RunAsync(UsageScenario.Competitive, null, new[] { "WIN.GAME_MODE" });

        var rec = report.Recommendations.FirstOrDefault(r => r.RuleId == "WIN.GAME_MODE");
        Assert.NotNull(rec);
        Assert.Equal(PlanDecision.Excluded, rec!.Decision); // set aside...
        // ...but it is still present in the plan (not hidden) — fiche 12.
        Assert.Contains(report.Recommendations, r => r.RuleId == "WIN.GAME_MODE");
    }

    [Fact]
    public async Task Audit_without_exclusions_leaves_proposed()
    {
        var engine = new RuleEngine(RuleCatalog.Default());
        var audit = new AuditService(new FakeInventoryProvider(
            Build.Inventory(tuning: new Dictionary<string, string?> { ["win.game_mode"] = "0" })), engine);
        var report = await audit.RunAsync(UsageScenario.Competitive);
        var rec = report.Recommendations.First(r => r.RuleId == "WIN.GAME_MODE");
        Assert.Equal(PlanDecision.Proposed, rec.Decision);
    }
}
