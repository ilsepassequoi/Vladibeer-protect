using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class MonitorRefreshOverclockAdvisorTests
{
    [Theory]
    [InlineData(FrameSkipTestStatus.NotTested)]
    [InlineData(FrameSkipTestStatus.Passed)]
    [InlineData(FrameSkipTestStatus.Failed)]
    public void Not_overclocked_is_nothing_to_do(FrameSkipTestStatus status)
    {
        var a = MonitorRefreshOverclockAdvisor.Advise(overclockApplied: false, testStatus: status);
        Assert.Equal(MonitorRefreshOverclockVerdict.NotOverclockedRunningRated, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Overclock_untested_suggests_verification()
    {
        var a = MonitorRefreshOverclockAdvisor.Advise(true, FrameSkipTestStatus.NotTested);
        Assert.Equal(MonitorRefreshOverclockVerdict.OverclockUntestedVerify, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("test de saut d'image", a.Advice);
    }

    [Fact]
    public void Overclock_passed_is_fine_and_kept()
    {
        var a = MonitorRefreshOverclockAdvisor.Advise(true, FrameSkipTestStatus.Passed);
        Assert.Equal(MonitorRefreshOverclockVerdict.OverclockVerifiedFine, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Overclock_skipping_suggests_reverting()
    {
        var a = MonitorRefreshOverclockAdvisor.Advise(true, FrameSkipTestStatus.Failed);
        Assert.Equal(MonitorRefreshOverclockVerdict.OverclockSkippingRevert, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("répète", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var applied in new[] { true, false })
            foreach (FrameSkipTestStatus status in System.Enum.GetValues(typeof(FrameSkipTestStatus)))
            {
                var advice = MonitorRefreshOverclockAdvisor.Advise(applied, status).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
