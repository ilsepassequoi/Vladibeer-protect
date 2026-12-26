using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Rules;
using UltimatePcOptimizer.Core.Rules.Catalog;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class GameDvrRuleTests
{
    private static RuleContext Ctx(string? current) =>
        new(Build.Inventory(tuning: new Dictionary<string, string?> { [TuningKeys.GameDvr] = current }),
            UsageScenario.Competitive);

    [Fact]
    public void Proposes_disable_when_enabled()
    {
        var r = new GameDvrRule().Evaluate(Ctx("1"));
        Assert.True(r.Applicable);
        Assert.Equal("0", r.Recommendation!.Change!.DesiredValue);
        Assert.Equal(ChangeKind.RegistryValue, r.Recommendation.Change!.Kind);
        Assert.Equal(GameDvrRule.Target, r.Recommendation.Change!.Target);
    }

    [Fact]
    public void Skips_when_already_disabled()
        => Assert.False(new GameDvrRule().Evaluate(Ctx("0")).Applicable);

    [Fact]
    public void Proposes_when_unset()
        => Assert.True(new GameDvrRule().Evaluate(Ctx(null)).Applicable);

    [Fact]
    public void Is_reversible_and_needs_no_elevation()
    {
        var rec = new GameDvrRule().Evaluate(Ctx("1")).Recommendation!;
        Assert.False(rec.RequiresElevation);
        Assert.False(rec.RequiresReboot);
        Assert.False(string.IsNullOrWhiteSpace(rec.RollbackPlan));
        Assert.Equal(rec.Change!.Target, rec.Change!.BackupKey);
    }

    [Fact]
    public void Makes_no_fps_promise()
    {
        var rec = new GameDvrRule().Evaluate(Ctx("1")).Recommendation!;
        Assert.Contains("pas un gain de FPS", rec.ExpectedEffect);
        Assert.Equal(RiskLevel.Low, rec.Risk);
    }

    [Fact]
    public void Reports_current_state_in_evidence()
    {
        var rec = new GameDvrRule().Evaluate(Ctx("1")).Recommendation!;
        Assert.Contains(rec.EvidenceSources, s => s.Contains("État actuel"));
    }
}
