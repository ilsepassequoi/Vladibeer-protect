using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class AntivirusExclusionAdvisorTests
{
    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void No_realtime_av_has_nothing_to_do(bool excluded, bool stutter)
    {
        var a = AntivirusExclusionAdvisor.Advise(realTimeAvActive: false, gameFolderExcluded: excluded, loadStutterObserved: stutter);
        Assert.Equal(AntivirusExclusionVerdict.NoRealTimeAvNothingToDo, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Already_excluded_is_reviewed_not_changed(bool stutter)
    {
        var a = AntivirusExclusionAdvisor.Advise(realTimeAvActive: true, gameFolderExcluded: true, loadStutterObserved: stutter);
        Assert.Equal(AntivirusExclusionVerdict.AlreadyExcludedReview, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Not_excluded_with_stutter_suggests_scoped_exclusion()
    {
        var a = AntivirusExclusionAdvisor.Advise(true, gameFolderExcluded: false, loadStutterObserved: true);
        Assert.Equal(AntivirusExclusionVerdict.NotExcludedStutterConsider, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("sécurité", a.Advice);
    }

    [Fact]
    public void Not_excluded_without_symptom_is_optional_and_safer_default()
    {
        var a = AntivirusExclusionAdvisor.Advise(true, gameFolderExcluded: false, loadStutterObserved: false);
        Assert.Equal(AntivirusExclusionVerdict.NotExcludedNoSymptomOptional, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var av in new[] { true, false })
            foreach (var excluded in new[] { true, false })
                foreach (var stutter in new[] { true, false })
                {
                    var advice = AntivirusExclusionAdvisor.Advise(av, excluded, stutter).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
