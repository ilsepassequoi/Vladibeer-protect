using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class LiveWallpaperAdvisorTests
{
    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void No_live_wallpaper_is_nothing_to_do(bool pauses, bool secondMonitor)
    {
        var a = LiveWallpaperAdvisor.Advise(liveWallpaperActive: false, pausesWhenGameRuns: pauses, visibleOnSecondMonitorWhilePlaying: secondMonitor);
        Assert.Equal(LiveWallpaperVerdict.NoLiveWallpaperNothingToDo, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(true)]   // even if it would be visible on a 2nd monitor, enabling pause is the main fix
    [InlineData(false)]
    public void Active_without_autopause_suggests_enabling_pause(bool secondMonitor)
    {
        var a = LiveWallpaperAdvisor.Advise(liveWallpaperActive: true, pausesWhenGameRuns: false, visibleOnSecondMonitorWhilePlaying: secondMonitor);
        Assert.Equal(LiveWallpaperVerdict.ActiveNoPauseEnablePause, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Active_pausing_and_not_on_second_monitor_is_fine()
    {
        var a = LiveWallpaperAdvisor.Advise(liveWallpaperActive: true, pausesWhenGameRuns: true, visibleOnSecondMonitorWhilePlaying: false);
        Assert.Equal(LiveWallpaperVerdict.ActivePausesCorrectlyFine, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Active_pausing_but_visible_on_second_monitor_is_informational()
    {
        var a = LiveWallpaperAdvisor.Advise(liveWallpaperActive: true, pausesWhenGameRuns: true, visibleOnSecondMonitorWhilePlaying: true);
        Assert.Equal(LiveWallpaperVerdict.ActiveVisibleOnSecondMonitorAware, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var active in new[] { true, false })
            foreach (var pauses in new[] { true, false })
                foreach (var secondMonitor in new[] { true, false })
                {
                    var advice = LiveWallpaperAdvisor.Advise(active, pauses, secondMonitor).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
