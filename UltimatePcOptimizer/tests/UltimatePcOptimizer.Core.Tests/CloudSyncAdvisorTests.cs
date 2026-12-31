using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class CloudSyncAdvisorTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void No_client_running_nothing_to_do(bool largeTransfers, bool competitive)
    {
        var a = CloudSyncAdvisor.Advise(syncClientRunning: false,
            largeOrActiveTransfersLikely: largeTransfers, competitiveOrStreaming: competitive);
        Assert.Equal(CloudSyncVerdict.NoSyncClientNothingToDo, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Active_large_transfers_during_play_pauses()
    {
        var a = CloudSyncAdvisor.Advise(syncClientRunning: true,
            largeOrActiveTransfersLikely: true, competitiveOrStreaming: true);
        Assert.Equal(CloudSyncVerdict.PauseDuringPlay, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Light_sync_during_play_is_optional_pause()
    {
        var a = CloudSyncAdvisor.Advise(syncClientRunning: true,
            largeOrActiveTransfersLikely: false, competitiveOrStreaming: true);
        Assert.Equal(CloudSyncVerdict.OptionalPauseLightSync, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Casual_use_runs_fine(bool largeTransfers)
    {
        var a = CloudSyncAdvisor.Advise(syncClientRunning: true,
            largeOrActiveTransfersLikely: largeTransfers, competitiveOrStreaming: false);
        Assert.Equal(CloudSyncVerdict.RunningFineCasual, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var running in new[] { true, false })
            foreach (var large in new[] { true, false })
                foreach (var comp in new[] { true, false })
                {
                    var advice = CloudSyncAdvisor.Advise(running, large, comp).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
