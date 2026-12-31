using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Reporting;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ScenarioStampTests
{
    [Fact]
    public async Task Audit_records_scenario_label()
    {
        var engine = new RuleEngine(RuleCatalog.Default());
        var audit = new AuditService(new FakeInventoryProvider(Build.Inventory()), engine);
        var report = await audit.RunAsync(UsageScenario.Streaming);
        Assert.Equal("Streaming", report.ScenarioLabel);
    }

    [Fact]
    public void Report_shows_profile_line()
    {
        var report = new AuditReport(System.Guid.NewGuid(), System.DateTimeOffset.UtcNow,
            Build.Inventory(), System.Array.Empty<AuditFinding>(), System.Array.Empty<Recommendation>())
        {
            ScenarioLabel = "Competitive"
        };
        var html = HtmlReportWriter.Render(report);
        Assert.Contains("Profil : Competitive", html);
    }
}
