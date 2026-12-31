using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class PlanSummaryTests
{
    private static Recommendation Rec(RiskLevel risk, bool guided, bool elevation = false,
        bool reboot = false, PlanDecision decision = PlanDecision.Proposed) => new()
    {
        RuleId = "R", Title = "t", Explanation = "", ExpectedEffect = "", RollbackPlan = "revert",
        Risk = risk, RequiresElevation = elevation, RequiresReboot = reboot, Decision = decision,
        Change = guided ? null : new PlannedChange
        {
            Kind = ChangeKind.RegistryValue, Target = "HKCU\\X\\V", DesiredValue = "1", BackupKey = "HKCU\\X\\V"
        }
    };

    private static AuditReport Report(params Recommendation[] recs) =>
        new(Guid.NewGuid(), DateTimeOffset.UnixEpoch, Build.Inventory(), System.Array.Empty<AuditFinding>(), recs);

    [Fact]
    public void Counts_modes_risks_and_flags()
    {
        var s = PlanSummary.From(Report(
            Rec(RiskLevel.Low, guided: false),
            Rec(RiskLevel.Medium, guided: false, elevation: true, reboot: true),
            Rec(RiskLevel.None, guided: true),
            Rec(RiskLevel.High, guided: false, decision: PlanDecision.Excluded)));

        Assert.Equal(4, s.Total);
        Assert.Equal(3, s.Automatic);
        Assert.Equal(1, s.Guided);
        Assert.Equal(1, s.Excluded);
        Assert.Equal(1, s.RiskLow);
        Assert.Equal(1, s.RiskMedium);
        Assert.Equal(1, s.RiskHigh);
        Assert.Equal(1, s.RiskNone);
        Assert.Equal(1, s.NeedElevation);
        Assert.Equal(1, s.NeedReboot);
    }

    [Fact]
    public void OneLine_is_non_empty_and_mentions_counts()
    {
        var s = PlanSummary.From(Report(Rec(RiskLevel.Low, guided: false)));
        Assert.Contains("recommandation", s.OneLine);
    }

    [Fact]
    public void Empty_plan_has_zero_total()
        => Assert.Equal(0, PlanSummary.From(Report()).Total);
}
