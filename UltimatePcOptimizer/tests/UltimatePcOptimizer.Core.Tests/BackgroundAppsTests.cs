using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Rules;
using UltimatePcOptimizer.Core.Rules.Catalog;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class BackgroundAppsTests
{
    private static RuleContext Ctx(string? current, UsageScenario scenario) =>
        new(Build.Inventory(tuning: new Dictionary<string, string?> { [TuningKeys.BackgroundApps] = current }), scenario);

    [Fact]
    public void Proposes_disable_when_not_disabled_for_competitive()
    {
        var r = new BackgroundAppsRule().Evaluate(Ctx("0", UsageScenario.Competitive));
        Assert.True(r.Applicable);
        Assert.Equal("1", r.Recommendation!.Change!.DesiredValue);
        Assert.False(r.Recommendation.RequiresElevation);
        Assert.Equal(BackgroundAppsRule.Target, r.Recommendation.Change.BackupKey);
    }

    [Fact]
    public void Skips_when_already_disabled()
        => Assert.False(new BackgroundAppsRule().Evaluate(Ctx("1", UsageScenario.Competitive)).Applicable);

    [Fact]
    public void Skips_for_general_scenario()
        => Assert.False(new BackgroundAppsRule().Evaluate(Ctx("0", UsageScenario.General)).Applicable);

    [Fact]
    public void Proposes_when_value_unset()
        => Assert.True(new BackgroundAppsRule().Evaluate(Ctx(null, UsageScenario.Mixed)).Applicable);
}
