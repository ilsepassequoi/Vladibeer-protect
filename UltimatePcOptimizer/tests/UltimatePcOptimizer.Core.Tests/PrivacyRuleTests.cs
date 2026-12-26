using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Rules;
using UltimatePcOptimizer.Core.Rules.Catalog;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class PrivacyRuleTests
{
    private static RuleContext Ctx(string? current) =>
        new(Build.Inventory(tuning: new Dictionary<string, string?> { [TuningKeys.AdvertisingId] = current }),
            UsageScenario.General);

    [Fact]
    public void Proposes_disable_when_enabled()
    {
        var r = new PrivacyRule().Evaluate(Ctx("1"));
        Assert.True(r.Applicable);
        Assert.Equal("0", r.Recommendation!.Change!.DesiredValue);
        Assert.False(r.Recommendation.RequiresElevation);
    }

    [Fact]
    public void Skips_when_already_disabled()
        => Assert.False(new PrivacyRule().Evaluate(Ctx("0")).Applicable);

    [Fact]
    public void Proposes_when_unset()
        => Assert.True(new PrivacyRule().Evaluate(Ctx(null)).Applicable);
}
