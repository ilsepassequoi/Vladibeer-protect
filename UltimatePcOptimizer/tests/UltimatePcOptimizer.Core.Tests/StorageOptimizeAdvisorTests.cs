using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class StorageOptimizeAdvisorTests
{
    [Fact]
    public void Ssd_with_schedule_on_is_fine_and_warns_against_manual_defrag()
    {
        var a = StorageOptimizeAdvisor.Advise(driveIsSsd: true, scheduledOptimizationEnabled: true);
        Assert.Equal(StorageOptimizeVerdict.SsdScheduledTrimFine, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("Ne défragmentez jamais", a.Advice);
    }

    [Fact]
    public void Ssd_with_schedule_off_suggests_re_enabling_trim()
    {
        var a = StorageOptimizeAdvisor.Advise(driveIsSsd: true, scheduledOptimizationEnabled: false);
        Assert.Equal(StorageOptimizeVerdict.SsdEnableScheduledTrim, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("TRIM", a.Advice);
        Assert.Contains("Ne défragmentez jamais", a.Advice);
    }

    [Fact]
    public void Hdd_with_schedule_on_leaves_defrag_active()
    {
        var a = StorageOptimizeAdvisor.Advise(driveIsSsd: false, scheduledOptimizationEnabled: true);
        Assert.Equal(StorageOptimizeVerdict.HddScheduledDefragFine, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("défragmente", a.Advice);
    }

    [Fact]
    public void Hdd_with_schedule_off_suggests_re_enabling_defrag()
    {
        var a = StorageOptimizeAdvisor.Advise(driveIsSsd: false, scheduledOptimizationEnabled: false);
        Assert.Equal(StorageOptimizeVerdict.HddEnableScheduledDefrag, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Ssd_advice_never_tells_the_user_to_defragment()
    {
        foreach (var scheduled in new[] { true, false })
        {
            var advice = StorageOptimizeAdvisor.Advise(driveIsSsd: true, scheduledOptimizationEnabled: scheduled).Advice;
            // Le seul emploi admis de « défrag… » sur SSD est l'interdiction explicite.
            Assert.Contains("Ne défragmentez jamais", advice);
        }
    }

    [Fact]
    public void Never_promises_fps_across_all_states()
    {
        foreach (var ssd in new[] { true, false })
            foreach (var scheduled in new[] { true, false })
            {
                var advice = StorageOptimizeAdvisor.Advise(ssd, scheduled).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
