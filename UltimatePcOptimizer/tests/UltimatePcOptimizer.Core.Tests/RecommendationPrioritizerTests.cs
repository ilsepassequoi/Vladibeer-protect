using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class RecommendationPrioritizerTests
{
    private static Recommendation Rec(
        string id,
        RiskLevel risk = RiskLevel.Low,
        bool elevation = false,
        bool reboot = false,
        bool automatic = true,
        PlanDecision decision = PlanDecision.Proposed)
        => new()
        {
            RuleId = id,
            Title = id,
            Explanation = "x",
            ExpectedEffect = "x",
            RollbackPlan = "x",
            Risk = risk,
            RequiresElevation = elevation,
            RequiresReboot = reboot,
            Decision = decision,
            Change = automatic
                ? new PlannedChange { Kind = ChangeKind.RegistryValue, Target = id, DesiredValue = "0", BackupKey = id }
                : null,
        };

    private static List<string> Ids(IEnumerable<Recommendation> recs) => recs.Select(r => r.RuleId).ToList();

    [Fact]
    public void Excluded_goes_last()
    {
        var order = RecommendationPrioritizer.Order(new[] { Rec("excl", decision: PlanDecision.Excluded), Rec("active") });
        Assert.Equal(new[] { "active", "excl" }, Ids(order));
    }

    [Fact]
    public void Deferred_comes_after_active_and_before_excluded()
    {
        var order = RecommendationPrioritizer.Order(new[]
        {
            Rec("excl", decision: PlanDecision.Excluded),
            Rec("def", decision: PlanDecision.Deferred),
            Rec("active"),
        });
        Assert.Equal(new[] { "active", "def", "excl" }, Ids(order));
    }

    [Fact]
    public void No_reboot_before_reboot()
    {
        var order = RecommendationPrioritizer.Order(new[] { Rec("reboot", reboot: true), Rec("none") });
        Assert.Equal(new[] { "none", "reboot" }, Ids(order));
    }

    [Fact]
    public void No_elevation_before_elevation()
    {
        var order = RecommendationPrioritizer.Order(new[] { Rec("elev", elevation: true), Rec("plain") });
        Assert.Equal(new[] { "plain", "elev" }, Ids(order));
    }

    [Fact]
    public void Lower_risk_first()
    {
        var order = RecommendationPrioritizer.Order(new[]
        {
            Rec("high", risk: RiskLevel.High),
            Rec("low", risk: RiskLevel.Low),
            Rec("med", risk: RiskLevel.Medium),
        });
        Assert.Equal(new[] { "low", "med", "high" }, Ids(order));
    }

    [Fact]
    public void Automatic_before_guided_at_same_risk()
    {
        var order = RecommendationPrioritizer.Order(new[]
        {
            Rec("guided", automatic: false),
            Rec("auto", automatic: true),
        });
        Assert.Equal(new[] { "auto", "guided" }, Ids(order));
    }

    [Fact]
    public void Ties_break_by_rule_id_deterministically()
    {
        var order = RecommendationPrioritizer.Order(new[] { Rec("bravo"), Rec("alpha") });
        Assert.Equal(new[] { "alpha", "bravo" }, Ids(order));
    }

    [Fact]
    public void Order_preserves_all_items()
    {
        var input = new[] { Rec("a"), Rec("b", risk: RiskLevel.High), Rec("c", decision: PlanDecision.Excluded) };
        var order = RecommendationPrioritizer.Order(input);
        Assert.Equal(input.Length, order.Count);
        Assert.Equal(input.Select(r => r.RuleId).OrderBy(x => x), Ids(order).OrderBy(x => x));
    }

    [Fact]
    public void QuickWins_keeps_only_safe_automatic_active_items()
    {
        var recs = new[]
        {
            Rec("win", risk: RiskLevel.Low),
            Rec("risky", risk: RiskLevel.High),
            Rec("needsElev", elevation: true),
            Rec("needsReboot", reboot: true),
            Rec("guided", automatic: false),
            Rec("deferred", decision: PlanDecision.Deferred),
            Rec("excluded", decision: PlanDecision.Excluded),
        };
        Assert.Equal(new[] { "win" }, Ids(RecommendationPrioritizer.QuickWins(recs)));
    }

    [Fact]
    public void QuickWins_allows_none_risk()
    {
        var recs = new[] { Rec("none", risk: RiskLevel.None) };
        Assert.Single(RecommendationPrioritizer.QuickWins(recs));
    }

    [Fact]
    public void Null_throws()
    {
        Assert.Throws<ArgumentNullException>(() => RecommendationPrioritizer.Order(null!));
        Assert.Throws<ArgumentNullException>(() => RecommendationPrioritizer.QuickWins(null!));
    }
}
