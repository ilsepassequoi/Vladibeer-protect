using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

/// <summary>
/// Invariants over the shipped rule catalog (spec fiche 12). These guard future rules:
/// a duplicate id would corrupt conflict detection and backup keys, and a rule that
/// throws on a standard inventory would silently drop out of every audit.
/// </summary>
public class RuleCatalogRobustnessTests
{
    private static readonly UsageScenario[] AllScenarios =
    {
        UsageScenario.General, UsageScenario.Competitive, UsageScenario.Streaming, UsageScenario.Mixed
    };

    [Fact]
    public void Rule_ids_are_unique()
    {
        var ids = RuleCatalog.Default().Select(r => r.Id).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
    }

    [Fact]
    public void Every_rule_has_valid_metadata()
    {
        Assert.All(RuleCatalog.Default(), r =>
        {
            Assert.False(string.IsNullOrWhiteSpace(r.Id));
            Assert.False(string.IsNullOrWhiteSpace(r.Title));
            Assert.True(r.Version >= 1);
        });
    }

    [Fact]
    public void Catalog_evaluates_without_any_rule_throwing_in_all_scenarios()
    {
        var engine = new RuleEngine(RuleCatalog.Default());
        foreach (var scenario in AllScenarios)
        {
            var eval = engine.Evaluate(new RuleContext(Build.Inventory(), scenario));
            // The engine records a thrown rule as a skip reason containing "erreur".
            Assert.DoesNotContain(eval.SkippedReasons,
                reason => reason.Contains("erreur", System.StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void Produced_recommendations_carry_their_rule_id_and_rollback()
    {
        var engine = new RuleEngine(RuleCatalog.Default());
        var eval = engine.Evaluate(new RuleContext(Build.Inventory(), UsageScenario.Competitive));
        Assert.All(eval.Recommendations, r =>
        {
            Assert.False(string.IsNullOrWhiteSpace(r.RuleId));
            Assert.False(string.IsNullOrWhiteSpace(r.RollbackPlan));
        });
    }
}
