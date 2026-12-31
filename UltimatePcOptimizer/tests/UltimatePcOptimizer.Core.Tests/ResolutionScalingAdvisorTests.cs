using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ResolutionScalingAdvisorTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Native_is_sharpest_and_frames_are_a_tradeoff(bool integerIgnored)
    {
        var a = ResolutionScalingAdvisor.Advise(renderingBelowNative: false, integerScaleRatio: integerIgnored);
        Assert.Equal(ResolutionScalingVerdict.NativeNoScaling, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("arbitrage", a.Advice);
    }

    [Fact]
    public void Below_native_integer_ratio_is_a_good_compromise()
    {
        var a = ResolutionScalingAdvisor.Advise(renderingBelowNative: true, integerScaleRatio: true);
        Assert.Equal(ResolutionScalingVerdict.BelowNativeIntegerSharp, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("ENTIÈRE", a.Advice);
    }

    [Fact]
    public void Below_native_non_integer_is_blurry_and_flagged()
    {
        var a = ResolutionScalingAdvisor.Advise(renderingBelowNative: true, integerScaleRatio: false);
        Assert.Equal(ResolutionScalingVerdict.BelowNativeNonIntegerBlur, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("floue", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_states()
    {
        foreach (var below in new[] { true, false })
            foreach (var integer in new[] { true, false })
            {
                var advice = ResolutionScalingAdvisor.Advise(below, integer).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
