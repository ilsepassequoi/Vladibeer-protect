using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class MixedRefreshRateAdvisorTests
{
    [Fact]
    public void Single_monitor_has_no_issue()
    {
        foreach (var differ in new[] { true, false })
            foreach (var stutter in new[] { true, false })
            {
                var a = MixedRefreshRateAdvisor.Advise(multipleMonitorsActive: false, refreshRatesDiffer: differ, microStutterObserved: stutter);
                Assert.Equal(MixedRefreshRateVerdict.SingleMonitorNoIssue, a.Verdict);
                Assert.False(a.ChangeSuggested);
            }
    }

    [Fact]
    public void Matched_rates_have_no_issue()
    {
        foreach (var stutter in new[] { true, false })
        {
            var a = MixedRefreshRateAdvisor.Advise(multipleMonitorsActive: true, refreshRatesDiffer: false, microStutterObserved: stutter);
            Assert.Equal(MixedRefreshRateVerdict.RatesMatchedNoIssue, a.Verdict);
            Assert.False(a.ChangeSuggested);
        }
    }

    [Fact]
    public void Mismatch_with_stutter_suggests_aligning()
    {
        var a = MixedRefreshRateAdvisor.Advise(multipleMonitorsActive: true, refreshRatesDiffer: true, microStutterObserved: true);
        Assert.Equal(MixedRefreshRateVerdict.AlignRefreshOrDisableSecondary, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Mismatch_without_symptom_is_watch_only()
    {
        var a = MixedRefreshRateAdvisor.Advise(multipleMonitorsActive: true, refreshRatesDiffer: true, microStutterObserved: false);
        Assert.Equal(MixedRefreshRateVerdict.MismatchNoSymptomWatch, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Change_only_on_mismatch_with_symptom_and_never_promises_fps()
    {
        foreach (var multi in new[] { true, false })
            foreach (var differ in new[] { true, false })
                foreach (var stutter in new[] { true, false })
                {
                    var a = MixedRefreshRateAdvisor.Advise(multi, differ, stutter);
                    bool expectChange = multi && differ && stutter;
                    Assert.Equal(expectChange, a.ChangeSuggested);
                    Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
                }
    }
}
