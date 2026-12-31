using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ReplayBufferAdvisorTests
{
    [Fact]
    public void Off_means_nothing_running()
    {
        foreach (var used in new[] { true, false })
            foreach (var enc in new[] { true, false })
            {
                var a = ReplayBufferAdvisor.Advise(replayBufferEnabled: false, clipsActuallyUsed: used, alreadyStreamingOrRecording: enc);
                Assert.Equal(ReplayBufferVerdict.OffNothingRunning, a.Verdict);
                Assert.False(a.ChangeSuggested);
            }
    }

    [Fact]
    public void On_but_unused_is_flagged_regardless_of_encode()
    {
        foreach (var enc in new[] { true, false })
        {
            var a = ReplayBufferAdvisor.Advise(replayBufferEnabled: true, clipsActuallyUsed: false, alreadyStreamingOrRecording: enc);
            Assert.Equal(ReplayBufferVerdict.OnButUnusedDisable, a.Verdict);
            Assert.True(a.ChangeSuggested);
        }
    }

    [Fact]
    public void On_used_while_already_encoding_rides_the_encode()
    {
        var a = ReplayBufferAdvisor.Advise(replayBufferEnabled: true, clipsActuallyUsed: true, alreadyStreamingOrRecording: true);
        Assert.Equal(ReplayBufferVerdict.OnAndUsedRidesEncodeKeep, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void On_used_alone_is_a_dedicated_encode()
    {
        var a = ReplayBufferAdvisor.Advise(replayBufferEnabled: true, clipsActuallyUsed: true, alreadyStreamingOrRecording: false);
        Assert.Equal(ReplayBufferVerdict.OnAndUsedDedicatedEncodeKeep, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Flagged_only_when_enabled_and_unused_and_never_promises_fps()
    {
        foreach (var en in new[] { true, false })
            foreach (var used in new[] { true, false })
                foreach (var enc in new[] { true, false })
                {
                    var a = ReplayBufferAdvisor.Advise(en, used, enc);
                    bool expect = en && !used;
                    Assert.Equal(expect, a.ChangeSuggested);
                    Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
                }
    }
}
