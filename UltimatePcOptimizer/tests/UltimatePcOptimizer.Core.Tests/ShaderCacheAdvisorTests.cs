using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ShaderCacheAdvisorTests
{
    [Fact]
    public void No_symptom_no_driver_change_leaves_cache_alone()
    {
        var a = ShaderCacheAdvisor.Advise(stutterOnFirstEncounterReported: false, recentGpuDriverChange: false);
        Assert.Equal(ShaderCacheVerdict.NoActionLeaveIt, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("contre-productif", a.Advice);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Recent_driver_change_takes_priority_and_says_let_it_warm_up(bool stutter)
    {
        var a = ShaderCacheAdvisor.Advise(stutterOnFirstEncounterReported: stutter, recentGpuDriverChange: true);
        Assert.Equal(ShaderCacheVerdict.RecentDriverRebuildInProgress, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("reconstruit", a.Advice);
    }

    [Fact]
    public void Stutter_without_driver_change_suggests_clearing_as_troubleshooting()
    {
        var a = ShaderCacheAdvisor.Advise(stutterOnFirstEncounterReported: true, recentGpuDriverChange: false);
        Assert.Equal(ShaderCacheVerdict.StutterClearAsTroubleshoot, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("dépannage", a.Advice);
        Assert.Contains("pas un gain de performance", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_states()
    {
        foreach (var stutter in new[] { true, false })
            foreach (var driverChange in new[] { true, false })
            {
                var advice = ShaderCacheAdvisor.Advise(stutter, driverChange).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
