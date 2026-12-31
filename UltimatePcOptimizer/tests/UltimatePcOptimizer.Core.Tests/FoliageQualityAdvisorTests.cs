using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class FoliageQualityAdvisorTests
{
    [Fact]
    public void Bound_high_lowers()
    {
        var a = FoliageQualityAdvisor.Advise(FoliageQualityLevel.High, performanceBound: true, UsageScenario.General);
        Assert.Equal(FoliageQualityVerdict.LowerForBoundInOpenWorlds, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Bound_takes_priority_over_competitive_caveat()
    {
        var a = FoliageQualityAdvisor.Advise(FoliageQualityLevel.High, performanceBound: true, UsageScenario.Competitive);
        Assert.Equal(FoliageQualityVerdict.LowerForBoundInOpenWorlds, a.Verdict);
    }

    [Fact]
    public void Bound_medium_is_modest()
    {
        var a = FoliageQualityAdvisor.Advise(FoliageQualityLevel.Medium, performanceBound: true, UsageScenario.General);
        Assert.Equal(FoliageQualityVerdict.LowerableModest, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Competitive_high_is_caveated_not_a_reliable_change()
    {
        var a = FoliageQualityAdvisor.Advise(FoliageQualityLevel.High, performanceBound: false, UsageScenario.Competitive);
        Assert.Equal(FoliageQualityVerdict.HighVisibilityCaveatOptional, a.Verdict);
        Assert.False(a.ChangeSuggested); // avantage incertain (souvent plafonné serveur) : pas de changement confiant
    }

    [Fact]
    public void Low_is_cosmetic()
    {
        var a = FoliageQualityAdvisor.Advise(FoliageQualityLevel.Low, performanceBound: false, UsageScenario.General);
        Assert.Equal(FoliageQualityVerdict.LowCosmeticRaiseIfHeadroom, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void High_not_bound_non_competitive_is_kept()
    {
        var a = FoliageQualityAdvisor.Advise(FoliageQualityLevel.High, performanceBound: false, UsageScenario.Streaming);
        Assert.Equal(FoliageQualityVerdict.ReasonableKeep, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Unknown_gives_no_advice()
    {
        var a = FoliageQualityAdvisor.Advise(FoliageQualityLevel.Unknown, performanceBound: true, UsageScenario.Competitive);
        Assert.Equal(FoliageQualityVerdict.UnknownCannotJudge, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Only_suggests_change_for_bound_high_and_never_promises_fps()
    {
        foreach (FoliageQualityLevel level in System.Enum.GetValues(typeof(FoliageQualityLevel)))
            foreach (var bound in new[] { true, false })
                foreach (UsageScenario scenario in System.Enum.GetValues(typeof(UsageScenario)))
                {
                    var a = FoliageQualityAdvisor.Advise(level, bound, scenario);
                    Assert.Equal(bound && level == FoliageQualityLevel.High, a.ChangeSuggested);
                    Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
                }
    }
}
