using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class FrameCapMethodAdvisorTests
{
    [Fact]
    public void No_cap_means_no_method_to_choose()
    {
        foreach (var loc in new[] { FrameCapLocation.InGameLimiter, FrameCapLocation.ExternalLimiter, FrameCapLocation.DriverLimiter })
        {
            var a = FrameCapMethodAdvisor.Advise(fpsCapInUse: false, location: loc);
            Assert.Equal(FrameCapMethodVerdict.NoCapNoMethod, a.Verdict);
            Assert.False(a.ChangeSuggested);
        }
    }

    [Fact]
    public void In_game_limiter_is_lowest_latency_kept()
    {
        var a = FrameCapMethodAdvisor.Advise(fpsCapInUse: true, location: FrameCapLocation.InGameLimiter);
        Assert.Equal(FrameCapMethodVerdict.InGameLowestLatencyKeep, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void External_limiter_is_a_consistency_tradeoff()
    {
        var a = FrameCapMethodAdvisor.Advise(fpsCapInUse: true, location: FrameCapLocation.ExternalLimiter);
        Assert.Equal(FrameCapMethodVerdict.ExternalConsistentTradeoff, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Driver_limiter_is_flagged_to_move()
    {
        var a = FrameCapMethodAdvisor.Advise(fpsCapInUse: true, location: FrameCapLocation.DriverLimiter);
        Assert.Equal(FrameCapMethodVerdict.DriverCapPreferInGameOrExternal, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Change_only_for_driver_cap_and_never_promises_fps()
    {
        foreach (var inUse in new[] { true, false })
            foreach (var loc in new[] { FrameCapLocation.InGameLimiter, FrameCapLocation.ExternalLimiter, FrameCapLocation.DriverLimiter })
            {
                var a = FrameCapMethodAdvisor.Advise(inUse, loc);
                bool expectChange = inUse && loc == FrameCapLocation.DriverLimiter;
                Assert.Equal(expectChange, a.ChangeSuggested);
                Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
            }
    }
}
