using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Reporting;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class MarkdownReportTests
{
    [Fact]
    public void Renders_headings_findings_and_recommendations()
    {
        var finding = new AuditFinding("F1", "Titre constat", "Explication",
            FindingStatus.Confirmed, FindingCategory.Stability, new[] { "WMI:Win32_DiskDrive" });
        var rec = new Recommendation
        {
            RuleId = "R1", Title = "Action", Explanation = "exp", ExpectedEffect = "effet",
            RollbackPlan = "revenir en arrière"
        };
        var report = new AuditReport(System.Guid.NewGuid(), System.DateTimeOffset.UtcNow,
            Build.Inventory(), new[] { finding }, new[] { rec }) { ScenarioLabel = "Competitive" };

        var md = MarkdownReportWriter.Render(report);

        Assert.StartsWith("# Rapport d'audit", md);
        Assert.Contains("## Constats", md);
        Assert.Contains("Titre constat", md);
        Assert.Contains("WMI:Win32_DiskDrive", md);
        Assert.Contains("## Recommandations", md);
        Assert.Contains("Action", md);
        Assert.Contains("Retour arrière : revenir en arrière", md);
        Assert.Contains("Profil : Competitive", md);
        Assert.DoesNotContain("Score global", md);
    }

    [Fact]
    public void Handles_empty_report()
    {
        var report = new AuditReport(System.Guid.NewGuid(), System.DateTimeOffset.UtcNow,
            Build.Inventory(), System.Array.Empty<AuditFinding>(), System.Array.Empty<Recommendation>());
        var md = MarkdownReportWriter.Render(report);
        Assert.Contains("_Aucun constat._", md);
        Assert.Contains("_Aucune recommandation._", md);
    }
}
