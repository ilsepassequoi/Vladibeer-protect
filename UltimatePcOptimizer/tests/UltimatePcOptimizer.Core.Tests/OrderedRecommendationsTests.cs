using UltimatePcOptimizer.Core.Models;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class OrderedRecommendationsTests
{
    private static Recommendation Rec(string id, RiskLevel risk, bool guided,
        bool elevation = false, bool reboot = false) => new()
    {
        RuleId = id, Title = id, Explanation = "", ExpectedEffect = "", RollbackPlan = "revert",
        Risk = risk, RequiresElevation = elevation, RequiresReboot = reboot,
        Change = guided ? null : new PlannedChange
        {
            Kind = ChangeKind.RegistryValue, Target = "HKCU\\X\\" + id, DesiredValue = "1", BackupKey = "HKCU\\X\\" + id
        }
    };

    private static AuditReport Report(params Recommendation[] recs) =>
        new(System.Guid.NewGuid(), System.DateTimeOffset.UnixEpoch, Build.Inventory(),
            System.Array.Empty<AuditFinding>(), recs);

    [Fact]
    public void Safe_quick_wins_come_first_and_guided_risky_last()
    {
        var report = Report(
            Rec("GUIDED", RiskLevel.None, guided: true),
            Rec("REBOOT", RiskLevel.Low, guided: false, reboot: true),
            Rec("ELEVATED", RiskLevel.Low, guided: false, elevation: true),
            Rec("EASY", RiskLevel.Low, guided: false));

        var order = report.OrderedRecommendations.Select(r => r.RuleId).ToList();

        // EASY (no reboot/elevation, low risk, automatic) is first.
        Assert.Equal("EASY", order[0]);
        // The reboot-requiring one is last (reboot sorts after no-reboot).
        Assert.Equal("REBOOT", order[^1]);
        // Elevated comes after easy but before reboot.
        Assert.True(order.IndexOf("ELEVATED") > order.IndexOf("EASY"));
        Assert.True(order.IndexOf("ELEVATED") < order.IndexOf("REBOOT"));
    }

    [Fact]
    public void Ordering_is_deterministic_for_equivalent_items()
    {
        var report = Report(
            Rec("B", RiskLevel.Low, guided: false),
            Rec("A", RiskLevel.Low, guided: false));
        var order = report.OrderedRecommendations.Select(r => r.RuleId).ToList();
        Assert.Equal(new[] { "A", "B" }, order); // tie broken by rule id
    }
}
