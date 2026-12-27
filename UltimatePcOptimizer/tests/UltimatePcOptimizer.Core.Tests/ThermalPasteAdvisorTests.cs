using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ThermalPasteAdvisorTests
{
    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void No_throttling_needs_nothing(bool old, bool ruledOut)
    {
        var a = ThermalPasteAdvisor.Advise(thermalThrottlingObserved: false,
            systemSeveralYearsOld: old, cheaperCausesRuledOut: ruledOut);
        Assert.Equal(ThermalPasteVerdict.NoThrottlingNotNeeded, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Recent_system_points_elsewhere(bool ruledOut)
    {
        var a = ThermalPasteAdvisor.Advise(thermalThrottlingObserved: true,
            systemSeveralYearsOld: false, cheaperCausesRuledOut: ruledOut);
        Assert.Equal(ThermalPasteVerdict.ThrottlingButRecentLookElsewhere, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("récent", a.Advice);
    }

    [Fact]
    public void Old_system_with_unchecked_cheaper_causes_defers()
    {
        var a = ThermalPasteAdvisor.Advise(thermalThrottlingObserved: true,
            systemSeveralYearsOld: true, cheaperCausesRuledOut: false);
        Assert.Equal(ThermalPasteVerdict.RuleOutCheaperCausesFirst, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("poussière", a.Advice);
    }

    [Fact]
    public void Old_system_with_causes_ruled_out_recommends_repaste()
    {
        var a = ThermalPasteAdvisor.Advise(thermalThrottlingObserved: true,
            systemSeveralYearsOld: true, cheaperCausesRuledOut: true);
        Assert.Equal(ThermalPasteVerdict.RepasteLikelyToHelp, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("pump-out", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var throttling in new[] { true, false })
            foreach (var old in new[] { true, false })
                foreach (var ruledOut in new[] { true, false })
                {
                    var advice = ThermalPasteAdvisor.Advise(throttling, old, ruledOut).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
