using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Reporting;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class RuleVersionStampTests
{
    [Fact]
    public async Task Audit_stamps_rule_versions()
    {
        var engine = new RuleEngine(RuleCatalog.Default());
        var audit = new AuditService(new FakeInventoryProvider(Build.Inventory()), engine);
        var report = await audit.RunAsync(UsageScenario.Competitive);

        Assert.NotEmpty(report.RuleVersions);
        // Every rule in the catalog is represented with its version.
        foreach (var rule in RuleCatalog.Default())
        {
            Assert.True(report.RuleVersions.ContainsKey(rule.Id));
            Assert.Equal(rule.Version, report.RuleVersions[rule.Id]);
        }
    }

    [Fact]
    public void Report_footer_lists_rule_versions()
    {
        var report = new AuditReport(System.Guid.NewGuid(), System.DateTimeOffset.UtcNow,
            Build.Inventory(), System.Array.Empty<AuditFinding>(), System.Array.Empty<Recommendation>())
        {
            RuleVersions = new Dictionary<string, int> { ["WIN.GAME_MODE"] = 2 }
        };
        var html = HtmlReportWriter.Render(report);
        Assert.Contains("WIN.GAME_MODE v2", html);
        Assert.Contains("Reproductibilité", html);
    }
}
