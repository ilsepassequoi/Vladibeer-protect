using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class LocalDimmingAdvisorTests
{
    private static readonly UsageScenario[] All =
        { UsageScenario.General, UsageScenario.Competitive, UsageScenario.Streaming, UsageScenario.Mixed };

    [Fact]
    public void Not_supported_is_never_applicable()
    {
        foreach (var s in All)
            foreach (var en in new[] { true, false })
                foreach (var sym in new[] { true, false })
                {
                    var a = LocalDimmingAdvisor.Advise(localDimmingSupported: false, localDimmingEnabled: en, scenario: s, bloomingOrLagObserved: sym);
                    Assert.Equal(LocalDimmingVerdict.NotSupportedNotApplicable, a.Verdict);
                    Assert.False(a.ChangeSuggested);
                }
    }

    [Theory]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.Mixed)]
    public void Enabled_competitive_with_symptom_is_flagged(UsageScenario s)
    {
        var a = LocalDimmingAdvisor.Advise(true, true, s, bloomingOrLagObserved: true);
        Assert.Equal(LocalDimmingVerdict.DisableForCompetitiveConsistency, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.Mixed)]
    public void Enabled_competitive_without_symptom_is_optional(UsageScenario s)
    {
        var a = LocalDimmingAdvisor.Advise(true, true, s, bloomingOrLagObserved: false);
        Assert.Equal(LocalDimmingVerdict.CompetitiveWatchButOptional, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Streaming)]
    public void Enabled_immersive_is_kept(UsageScenario s)
    {
        foreach (var sym in new[] { true, false })
        {
            var a = LocalDimmingAdvisor.Advise(true, true, s, sym);
            Assert.Equal(LocalDimmingVerdict.ImmersiveKeepForContrast, a.Verdict);
            Assert.False(a.ChangeSuggested);
        }
    }

    [Fact]
    public void Disabled_maps_by_scenario_and_is_not_flagged()
    {
        var comp = LocalDimmingAdvisor.Advise(true, false, UsageScenario.Competitive, false);
        Assert.Equal(LocalDimmingVerdict.CompetitiveOffGoodForConsistency, comp.Verdict);
        Assert.False(comp.ChangeSuggested);

        var imm = LocalDimmingAdvisor.Advise(true, false, UsageScenario.General, false);
        Assert.Equal(LocalDimmingVerdict.ImmersiveOffOptionalEnable, imm.Verdict);
        Assert.False(imm.ChangeSuggested);
    }

    [Fact]
    public void Flagged_only_when_supported_enabled_competitive_symptom_and_never_promises_fps()
    {
        foreach (var sup in new[] { true, false })
            foreach (var en in new[] { true, false })
                foreach (var s in All)
                    foreach (var sym in new[] { true, false })
                    {
                        var a = LocalDimmingAdvisor.Advise(sup, en, s, sym);
                        bool competitive = s is UsageScenario.Competitive or UsageScenario.Mixed;
                        bool expect = sup && en && competitive && sym;
                        Assert.Equal(expect, a.ChangeSuggested);
                        Assert.Equal(s, a.Scenario);
                        Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                        Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
                    }
    }
}
