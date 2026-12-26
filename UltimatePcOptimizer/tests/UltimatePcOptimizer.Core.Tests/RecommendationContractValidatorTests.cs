using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class RecommendationContractValidatorTests
{
    private static Recommendation Rec(
        string ruleId = "RULE.X",
        string expectedEffect = "Meilleure confidentialité. Ce n'est pas un gain de FPS.",
        string rollback = "Restaurer la valeur d'origine.",
        PlannedChange? change = null)
        => new()
        {
            RuleId = ruleId,
            Title = "t",
            Explanation = "e",
            ExpectedEffect = expectedEffect,
            RollbackPlan = rollback,
            Change = change,
        };

    private static PlannedChange Change(string backupKey = "HKCU\\X") =>
        new() { Kind = ChangeKind.RegistryValue, Target = "HKCU\\X", DesiredValue = "0", BackupKey = backupKey };

    [Fact]
    public void Clean_recommendation_has_no_violations()
    {
        Assert.Empty(RecommendationContractValidator.Validate(new[] { Rec(change: Change()) }));
        Assert.True(RecommendationContractValidator.IsHonest(new[] { Rec(change: Change()) }));
    }

    [Fact]
    public void Automatic_change_without_rollback_is_flagged()
    {
        var v = RecommendationContractValidator.Validate(new[] { Rec(rollback: "   ", change: Change()) });
        Assert.Contains(v, x => x.Kind == ContractViolationKind.MissingRollback);
    }

    [Fact]
    public void Automatic_change_without_backup_key_is_flagged()
    {
        var v = RecommendationContractValidator.Validate(new[] { Rec(change: Change(backupKey: "")) });
        Assert.Contains(v, x => x.Kind == ContractViolationKind.MissingBackupKey);
    }

    [Fact]
    public void Guided_only_without_rollback_is_not_flagged_for_rollback()
    {
        // No Change => nothing to undo => MissingRollback must not fire.
        var v = RecommendationContractValidator.Validate(new[] { Rec(rollback: "", change: null) });
        Assert.DoesNotContain(v, x => x.Kind == ContractViolationKind.MissingRollback);
        Assert.DoesNotContain(v, x => x.Kind == ContractViolationKind.MissingBackupKey);
    }

    [Fact]
    public void Empty_rule_id_is_flagged()
    {
        var v = RecommendationContractValidator.Validate(new[] { Rec(ruleId: "  ") });
        Assert.Contains(v, x => x.Kind == ContractViolationKind.EmptyRuleId);
    }

    [Fact]
    public void Empty_expected_effect_is_flagged()
    {
        var v = RecommendationContractValidator.Validate(new[] { Rec(expectedEffect: "   ") });
        Assert.Contains(v, x => x.Kind == ContractViolationKind.EmptyExpectedEffect);
    }

    [Theory]
    [InlineData("+30 FPS garantis")]
    [InlineData("jusqu'à 120fps")]
    [InlineData("gagnez 15 fps")]
    public void Fps_figure_in_expected_effect_is_flagged(string effect)
    {
        var v = RecommendationContractValidator.Validate(new[] { Rec(expectedEffect: effect) });
        Assert.Contains(v, x => x.Kind == ContractViolationKind.FpsPromise);
    }

    [Theory]
    [InlineData("Ce n'est pas un gain de FPS.")]
    [InlineData("Meilleure réactivité, sans promesse de FPS.")]
    [InlineData("Effet sur les FPS négligeable.")]
    public void Honest_fps_wording_without_a_number_is_not_flagged(string effect)
    {
        var v = RecommendationContractValidator.Validate(new[] { Rec(expectedEffect: effect) });
        Assert.DoesNotContain(v, x => x.Kind == ContractViolationKind.FpsPromise);
    }

    [Fact]
    public void Violations_from_several_recommendations_are_aggregated()
    {
        var v = RecommendationContractValidator.Validate(new[]
        {
            Rec(ruleId: ""),
            Rec(expectedEffect: "+5 fps"),
        });
        Assert.Contains(v, x => x.Kind == ContractViolationKind.EmptyRuleId);
        Assert.Contains(v, x => x.Kind == ContractViolationKind.FpsPromise);
    }

    [Fact]
    public void The_real_catalog_is_honest_in_every_scenario()
    {
        var engine = new RuleEngine(RuleCatalog.Default());
        foreach (var scenario in new[]
        {
            UsageScenario.General, UsageScenario.Competitive, UsageScenario.Streaming, UsageScenario.Mixed
        })
        {
            var eval = engine.Evaluate(new RuleContext(Build.Inventory(), scenario));
            var violations = RecommendationContractValidator.Validate(eval.Recommendations);
            Assert.True(violations.Count == 0,
                "Violations: " + string.Join("; ", violations.Select(x => $"{x.RuleId}:{x.Kind}")));
        }
    }

    [Fact]
    public void Null_throws()
    {
        Assert.Throws<ArgumentNullException>(() => RecommendationContractValidator.Validate(null!));
    }
}
