using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Rules;
using UltimatePcOptimizer.Core.Rules.Catalog;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class FpsCapAdvisorTests
{
    [Theory]
    [InlineData(240, 237)]
    [InlineData(144, 141)]
    [InlineData(60, 57)]
    [InlineData(30, 30)]   // never below 30
    [InlineData(31, 30)]
    public void SuggestCap_stays_a_few_below_refresh_with_floor(int refresh, int expected)
        => Assert.Equal(expected, FpsCapAdvisorRule.SuggestCap(refresh));

    private static HardwareInventory WithDisplay(int maxHz)
    {
        var d = new DisplayInfo
        {
            Name = Build.Val("Mon"),
            WidthPx = Build.Val(1920),
            HeightPx = Build.Val(1080),
            ActiveRefreshHz = Build.Val(maxHz),
            MaxSupportedRefreshHz = Build.Val(maxHz),
        };
        return Build.Inventory(displays: new[] { d });
    }

    [Fact]
    public void Advises_cap_for_competitive_with_known_refresh()
    {
        var r = new FpsCapAdvisorRule().Evaluate(new RuleContext(WithDisplay(240), UsageScenario.Competitive));
        Assert.True(r.Applicable);
        Assert.Null(r.Recommendation!.Change); // guided only
        Assert.Contains("237", r.Recommendation.Title);
    }

    [Fact]
    public void Skips_for_general_scenario()
        => Assert.False(new FpsCapAdvisorRule()
            .Evaluate(new RuleContext(WithDisplay(240), UsageScenario.General)).Applicable);

    [Fact]
    public void Skips_when_refresh_unknown()
        => Assert.False(new FpsCapAdvisorRule()
            .Evaluate(new RuleContext(Build.Inventory(), UsageScenario.Competitive)).Applicable);
}
