using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class FanCurveAdvisorTests
{
    [Fact]
    public void No_throttling_no_noise_is_balanced()
    {
        var a = FanCurveAdvisor.Advise(thermalThrottlingObserved: false, fansNeedlesslyLoud: false);
        Assert.Equal(FanCurveVerdict.BalancedNoChange, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Throttling_with_quiet_fans_raises_curve()
    {
        var a = FanCurveAdvisor.Advise(thermalThrottlingObserved: true, fansNeedlesslyLoud: false);
        Assert.Equal(FanCurveVerdict.ThrottlingRaiseCurve, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("agressive", a.Advice);
    }

    [Fact]
    public void Throttling_despite_loud_fans_points_elsewhere()
    {
        var a = FanCurveAdvisor.Advise(thermalThrottlingObserved: true, fansNeedlesslyLoud: true);
        Assert.Equal(FanCurveVerdict.ThrottlingDespiteLoudFans, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("goulot", a.Advice);
    }

    [Fact]
    public void Loud_without_heat_eases_curve()
    {
        var a = FanCurveAdvisor.Advise(thermalThrottlingObserved: false, fansNeedlesslyLoud: true);
        Assert.Equal(FanCurveVerdict.LoudWithoutHeatEaseCurve, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("silence", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var throttling in new[] { true, false })
            foreach (var loud in new[] { true, false })
            {
                var advice = FanCurveAdvisor.Advise(throttling, loud).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
