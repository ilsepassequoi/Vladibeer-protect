using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class GpuOverclockAdvisorTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void No_overclock_gives_tuning_guidance(bool tested)
    {
        var a = GpuOverclockAdvisor.Advise(overclockApplied: false, stabilityTested: tested);
        Assert.Equal(GpuOverclockVerdict.NoOverclockTuningGuidance, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("LIMITE DE PUISSANCE", a.Advice);
    }

    [Fact]
    public void Applied_untested_should_be_validated()
    {
        var a = GpuOverclockAdvisor.Advise(overclockApplied: true, stabilityTested: false);
        Assert.Equal(GpuOverclockVerdict.AppliedUntestedValidate, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("TDR", a.Advice);
    }

    [Fact]
    public void Applied_validated_is_kept_with_modest_gains_caveat()
    {
        var a = GpuOverclockAdvisor.Advise(overclockApplied: true, stabilityTested: true);
        Assert.Equal(GpuOverclockVerdict.AppliedValidatedModestGains, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("modestes", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var applied in new[] { true, false })
            foreach (var tested in new[] { true, false })
            {
                var advice = GpuOverclockAdvisor.Advise(applied, tested).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
