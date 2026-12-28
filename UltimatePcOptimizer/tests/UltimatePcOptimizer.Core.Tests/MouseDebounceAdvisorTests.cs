using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class MouseDebounceAdvisorTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Chatter_always_raises_or_replaces(bool wantsLowLatency)
    {
        var a = MouseDebounceAdvisor.Advise(doubleClickChatterObserved: true, wantsLowestClickLatency: wantsLowLatency);
        Assert.Equal(MouseDebounceVerdict.RaiseOrReplaceForChatter, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("RMA", a.Advice);
    }

    [Fact]
    public void Healthy_and_wants_latency_can_lower()
    {
        var a = MouseDebounceAdvisor.Advise(doubleClickChatterObserved: false, wantsLowestClickLatency: true);
        Assert.Equal(MouseDebounceVerdict.LowerForLatencyIfHealthy, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("abaisser", a.Advice);
    }

    [Fact]
    public void No_symptom_no_need_keeps_default()
    {
        var a = MouseDebounceAdvisor.Advise(doubleClickChatterObserved: false, wantsLowestClickLatency: false);
        Assert.Equal(MouseDebounceVerdict.DefaultFine, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var chatter in new[] { true, false })
            foreach (var wantsLatency in new[] { true, false })
            {
                var advice = MouseDebounceAdvisor.Advise(chatter, wantsLatency).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
