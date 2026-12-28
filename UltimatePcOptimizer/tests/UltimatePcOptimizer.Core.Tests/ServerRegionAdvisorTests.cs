using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ServerRegionAdvisorTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Fine_ping_needs_no_change(bool onNearest)
    {
        var a = ServerRegionAdvisor.Advise(highPingOrRubberbandingObserved: false, onNearestRegion: onNearest);
        Assert.Equal(ServerRegionVerdict.PingFineNoChange, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void High_ping_not_nearest_suggests_switching()
    {
        var a = ServerRegionAdvisor.Advise(highPingOrRubberbandingObserved: true, onNearestRegion: false);
        Assert.Equal(ServerRegionVerdict.SwitchToNearest, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("la plus proche", a.Advice);
    }

    [Fact]
    public void High_ping_on_nearest_points_elsewhere()
    {
        var a = ServerRegionAdvisor.Advise(highPingOrRubberbandingObserved: true, onNearestRegion: true);
        Assert.Equal(ServerRegionVerdict.NearestButHighPingLookElsewhere, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("n'est pas en cause", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var highPing in new[] { true, false })
            foreach (var nearest in new[] { true, false })
            {
                var advice = ServerRegionAdvisor.Advise(highPing, nearest).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
