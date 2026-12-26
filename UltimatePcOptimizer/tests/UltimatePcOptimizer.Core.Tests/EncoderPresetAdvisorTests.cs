using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class EncoderPresetAdvisorTests
{
    [Fact]
    public void Hardware_fast_preset_suggests_raising_quality()
    {
        var a = EncoderPresetAdvisor.Advise(EncoderKind.Hardware, EncoderPresetSpeed.Fast, cpuHeadroomTight: true);
        Assert.Equal(EncoderPresetVerdict.HardwareRaisePresetQuality, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(EncoderPresetSpeed.Balanced)]
    [InlineData(EncoderPresetSpeed.Slow)]
    public void Hardware_quality_preset_is_good_no_change(EncoderPresetSpeed preset)
    {
        var a = EncoderPresetAdvisor.Advise(EncoderKind.Hardware, preset, cpuHeadroomTight: false);
        Assert.Equal(EncoderPresetVerdict.HardwareQualityPresetGood, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Software_tight_cpu_fast_preset_is_safe_default()
    {
        var a = EncoderPresetAdvisor.Advise(EncoderKind.Software, EncoderPresetSpeed.Fast, cpuHeadroomTight: true);
        Assert.Equal(EncoderPresetVerdict.SoftwareFastSafeDefault, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(EncoderPresetSpeed.Balanced)]
    [InlineData(EncoderPresetSpeed.Slow)]
    public void Software_tight_cpu_heavy_preset_suggests_reducing(EncoderPresetSpeed preset)
    {
        var a = EncoderPresetAdvisor.Advise(EncoderKind.Software, preset, cpuHeadroomTight: true);
        Assert.Equal(EncoderPresetVerdict.SoftwareTooHeavyReduce, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Software_headroom_fast_can_try_quality_no_change()
    {
        var a = EncoderPresetAdvisor.Advise(EncoderKind.Software, EncoderPresetSpeed.Fast, cpuHeadroomTight: false);
        Assert.Equal(EncoderPresetVerdict.SoftwareFastCanTryQuality, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Software_headroom_balanced_is_reasonable()
    {
        var a = EncoderPresetAdvisor.Advise(EncoderKind.Software, EncoderPresetSpeed.Balanced, cpuHeadroomTight: false);
        Assert.Equal(EncoderPresetVerdict.SoftwareBalancedReasonable, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Software_headroom_slow_is_ok_but_watch_spikes()
    {
        var a = EncoderPresetAdvisor.Advise(EncoderKind.Software, EncoderPresetSpeed.Slow, cpuHeadroomTight: false);
        Assert.Equal(EncoderPresetVerdict.SoftwareSlowOkWatchSpikes, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var kind in new[] { EncoderKind.Software, EncoderKind.Hardware })
            foreach (var preset in new[] { EncoderPresetSpeed.Fast, EncoderPresetSpeed.Balanced, EncoderPresetSpeed.Slow })
                foreach (var tight in new[] { true, false })
                {
                    var advice = EncoderPresetAdvisor.Advise(kind, preset, tight).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
