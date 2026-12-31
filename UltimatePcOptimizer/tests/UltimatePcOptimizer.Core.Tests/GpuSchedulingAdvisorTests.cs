using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class GpuSchedulingAdvisorTests
{
    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void Not_supported_is_nothing_to_do(bool enabled, bool frameGen)
    {
        var a = GpuSchedulingAdvisor.Advise(supported: false, enabled: enabled, usesFrameGeneration: frameGen);
        Assert.Equal(GpuSchedulingVerdict.NotSupportedNothingToDo, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Frame_generation_without_enabled_recommends_enabling()
    {
        var a = GpuSchedulingAdvisor.Advise(supported: true, enabled: false, usesFrameGeneration: true);
        Assert.Equal(GpuSchedulingVerdict.FrameGenEnableRecommended, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Frame_generation_with_enabled_is_fine()
    {
        var a = GpuSchedulingAdvisor.Advise(supported: true, enabled: true, usesFrameGeneration: true);
        Assert.Equal(GpuSchedulingVerdict.EnabledForFrameGenFine, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Enabled_without_frame_generation_is_test_driven_keep()
    {
        var a = GpuSchedulingAdvisor.Advise(supported: true, enabled: true, usesFrameGeneration: false);
        Assert.Equal(GpuSchedulingVerdict.EnabledTestDriven, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Off_without_frame_generation_is_optional_test()
    {
        var a = GpuSchedulingAdvisor.Advise(supported: true, enabled: false, usesFrameGeneration: false);
        Assert.Equal(GpuSchedulingVerdict.OffTestDrivenOptional, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var supported in new[] { true, false })
            foreach (var enabled in new[] { true, false })
                foreach (var frameGen in new[] { true, false })
                {
                    var advice = GpuSchedulingAdvisor.Advise(supported, enabled, frameGen).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
