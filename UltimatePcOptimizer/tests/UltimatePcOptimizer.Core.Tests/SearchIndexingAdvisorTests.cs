using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class SearchIndexingAdvisorTests
{
    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void Disabled_still_allows_search_just_slower(bool ssd, bool thrashing)
    {
        var a = SearchIndexingAdvisor.Advise(searchIndexerRunning: false, systemDriveIsSsd: ssd,
            sustainedIndexingThrashObserved: thrashing);
        Assert.Equal(SearchIndexingVerdict.Disabled, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("plus lentement", a.Advice);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Running_without_problem_is_left_alone_as_a_placebo_to_avoid(bool ssd)
    {
        var a = SearchIndexingAdvisor.Advise(searchIndexerRunning: true, systemDriveIsSsd: ssd,
            sustainedIndexingThrashObserved: false);
        Assert.Equal(SearchIndexingVerdict.RunningLeaveIt, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("placebo", a.Advice);
    }

    [Fact]
    public void Thrashing_on_ssd_suggests_waiting_or_narrowing_not_disabling()
    {
        var a = SearchIndexingAdvisor.Advise(searchIndexerRunning: true, systemDriveIsSsd: true,
            sustainedIndexingThrashObserved: true);
        Assert.Equal(SearchIndexingVerdict.RunningThrashingSsdNarrow, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("TRANSITOIRE", a.Advice);
    }

    [Fact]
    public void Thrashing_on_hdd_makes_narrowing_or_manual_reasonable()
    {
        var a = SearchIndexingAdvisor.Advise(searchIndexerRunning: true, systemDriveIsSsd: false,
            sustainedIndexingThrashObserved: true);
        Assert.Equal(SearchIndexingVerdict.RunningThrashingHddReasonable, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("disque mécanique", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_states()
    {
        foreach (var running in new[] { true, false })
            foreach (var ssd in new[] { true, false })
                foreach (var thrashing in new[] { true, false })
                {
                    var advice = SearchIndexingAdvisor.Advise(running, ssd, thrashing).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
