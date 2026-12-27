using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class SecondaryMonitorAdvisorTests
{
    [Fact]
    public void No_second_monitor_is_nothing_to_do()
    {
        var a = SecondaryMonitorAdvisor.Advise(secondMonitorPresent: false, refreshMismatch: true,
            heavyContentOnSecondary: true, stutterObserved: true);
        Assert.Equal(SecondaryMonitorVerdict.NoSecondMonitorNothingToDo, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Present_no_symptom_is_fine()
    {
        var a = SecondaryMonitorAdvisor.Advise(true, refreshMismatch: false, heavyContentOnSecondary: false, stutterObserved: false);
        Assert.Equal(SecondaryMonitorVerdict.PresentNoSymptomFine, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Heavy_content_without_symptom_is_informational()
    {
        var a = SecondaryMonitorAdvisor.Advise(true, refreshMismatch: false, heavyContentOnSecondary: true, stutterObserved: false);
        Assert.Equal(SecondaryMonitorVerdict.PresentHeavyContentNoSymptom, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(true)]   // refresh mismatch present too, but heavy content wins priority
    [InlineData(false)]
    public void Stutter_with_heavy_content_suggests_closing_it(bool mismatch)
    {
        var a = SecondaryMonitorAdvisor.Advise(true, refreshMismatch: mismatch, heavyContentOnSecondary: true, stutterObserved: true);
        Assert.Equal(SecondaryMonitorVerdict.StutterCloseSecondaryContent, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Stutter_with_refresh_mismatch_only_suggests_matching_or_disabling()
    {
        var a = SecondaryMonitorAdvisor.Advise(true, refreshMismatch: true, heavyContentOnSecondary: false, stutterObserved: true);
        Assert.Equal(SecondaryMonitorVerdict.StutterMatchRefreshOrDisable, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Stutter_without_secondary_cause_points_elsewhere()
    {
        var a = SecondaryMonitorAdvisor.Advise(true, refreshMismatch: false, heavyContentOnSecondary: false, stutterObserved: true);
        Assert.Equal(SecondaryMonitorVerdict.StutterCauseElsewhere, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var present in new[] { true, false })
            foreach (var mismatch in new[] { true, false })
                foreach (var heavy in new[] { true, false })
                    foreach (var stutter in new[] { true, false })
                    {
                        var advice = SecondaryMonitorAdvisor.Advise(present, mismatch, heavy, stutter).Advice;
                        Assert.False(string.IsNullOrWhiteSpace(advice));
                        Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                    }
    }
}
