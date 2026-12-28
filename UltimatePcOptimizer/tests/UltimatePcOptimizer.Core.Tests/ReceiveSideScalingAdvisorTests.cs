using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ReceiveSideScalingAdvisorTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Not_supported_nothing_to_do(bool rssEnabled)
    {
        var a = ReceiveSideScalingAdvisor.Advise(rssSupported: false, rssEnabled: rssEnabled);
        Assert.Equal(ReceiveSideScalingVerdict.NotSupportedNothingToDo, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Supported_and_enabled_leaves_on()
    {
        var a = ReceiveSideScalingAdvisor.Advise(rssSupported: true, rssEnabled: true);
        Assert.Equal(ReceiveSideScalingVerdict.EnabledLeaveOn, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Supported_but_disabled_reenables()
    {
        var a = ReceiveSideScalingAdvisor.Advise(rssSupported: true, rssEnabled: false);
        Assert.Equal(ReceiveSideScalingVerdict.DisabledReenable, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("ur", a.Advice); // non-empty guidance text
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var supported in new[] { true, false })
            foreach (var enabled in new[] { true, false })
            {
                var advice = ReceiveSideScalingAdvisor.Advise(supported, enabled).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
