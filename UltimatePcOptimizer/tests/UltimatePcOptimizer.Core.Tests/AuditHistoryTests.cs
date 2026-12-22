using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class AuditHistoryTests
{
    private static AuditFinding F(string id) =>
        new(id, id, "", FindingStatus.Probable, FindingCategory.SafeTuning, Array.Empty<string>());

    private static AuditSummary Summary(DateTimeOffset at, params string[] ids) =>
        new(Guid.NewGuid(), at, ids.Select(F).ToList(), ids.Length);

    [Fact]
    public void From_report_copies_findings_and_rec_count()
    {
        var report = new AuditReport(Guid.NewGuid(), DateTimeOffset.UnixEpoch, Build.Inventory(),
            new[] { F("A"), F("B") },
            new[] { new Recommendation { RuleId = "R", Title = "t", Explanation = "", ExpectedEffect = "", RollbackPlan = "" } });
        var s = AuditSummary.From(report);
        Assert.Equal(2, s.Findings.Count);
        Assert.Equal(1, s.RecommendationCount);
    }

    [Fact]
    public void Compare_summaries_detects_resolved_and_new()
    {
        var before = Summary(DateTimeOffset.UnixEpoch, "A", "B");
        var after = Summary(DateTimeOffset.UnixEpoch.AddHours(1), "B", "C");
        var cmp = AuditComparer.Compare(before, after);
        Assert.Contains(cmp.Resolved, f => f.Id == "A");
        Assert.Contains(cmp.New, f => f.Id == "C");
        Assert.Single(cmp.StillPresent);
    }

    [Fact]
    public async Task Store_roundtrips_and_orders_by_time()
    {
        var dir = Path.Combine(Path.GetTempPath(), "upo-hist-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new JsonAuditHistoryStore(dir);
            var older = Summary(DateTimeOffset.UtcNow.AddHours(-2), "A");
            var newer = Summary(DateTimeOffset.UtcNow, "A", "B");
            await store.SaveAsync(older);
            await store.SaveAsync(newer);

            var all = await store.ListAsync();
            Assert.Equal(2, all.Count);
            Assert.True(all[0].GeneratedAt <= all[1].GeneratedAt); // ascending

            var prev = await store.GetPreviousAsync(newer.AuditId);
            Assert.NotNull(prev);
            Assert.Equal(older.AuditId, prev!.AuditId);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public async Task GetPrevious_returns_null_when_only_self()
    {
        var dir = Path.Combine(Path.GetTempPath(), "upo-hist-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new JsonAuditHistoryStore(dir);
            var only = Summary(DateTimeOffset.UtcNow, "A");
            await store.SaveAsync(only);
            Assert.Null(await store.GetPreviousAsync(only.AuditId));
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }
}
