using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class AuditSummaryScenarioTests
{
    [Fact]
    public void From_carries_scenario_label()
    {
        var report = new AuditReport(System.Guid.NewGuid(), System.DateTimeOffset.UtcNow,
            Build.Inventory(), System.Array.Empty<AuditFinding>(), System.Array.Empty<Recommendation>())
        {
            ScenarioLabel = "Competitive"
        };
        Assert.Equal("Competitive", AuditSummary.From(report).ScenarioLabel);
    }

    [Fact]
    public async Task Store_roundtrips_scenario_label()
    {
        var dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "upo-sum-" + System.Guid.NewGuid().ToString("N"));
        try
        {
            var store = new JsonAuditHistoryStore(dir);
            var summary = new AuditSummary(System.Guid.NewGuid(), System.DateTimeOffset.UtcNow,
                System.Array.Empty<AuditFinding>(), 0) { ScenarioLabel = "Streaming" };
            await store.SaveAsync(summary);

            var loaded = await store.GetPreviousAsync(System.Guid.NewGuid()); // any other id -> returns the one saved
            Assert.NotNull(loaded);
            Assert.Equal("Streaming", loaded!.ScenarioLabel);
        }
        finally { if (System.IO.Directory.Exists(dir)) System.IO.Directory.Delete(dir, true); }
    }
}
