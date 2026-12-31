using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class MemoryProfileAdvisorTests
{
    [Fact]
    public void No_rated_profile_means_jedec_baseline_no_change()
    {
        var a = MemoryProfileAdvisor.Advise(ratedProfileAvailable: false, ratedProfileEnabled: false);
        Assert.Equal(MemoryProfileVerdict.NoRatedProfile, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("JEDEC", a.Advice);
    }

    [Fact]
    public void Available_but_disabled_recommends_enabling()
    {
        var a = MemoryProfileAdvisor.Advise(ratedProfileAvailable: true, ratedProfileEnabled: false);
        Assert.Equal(MemoryProfileVerdict.AvailableEnableRecommended, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("stabilité", a.Advice);
    }

    [Fact]
    public void Already_enabled_is_at_rated_speed_no_change()
    {
        var a = MemoryProfileAdvisor.Advise(ratedProfileAvailable: true, ratedProfileEnabled: true);
        Assert.Equal(MemoryProfileVerdict.AlreadyAtRatedSpeed, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Enabled_without_an_available_profile_is_treated_as_no_profile()
    {
        // Incohérent (activé sans profil exposé) : on ne réclame rien, pas de faux positif.
        var a = MemoryProfileAdvisor.Advise(ratedProfileAvailable: false, ratedProfileEnabled: true);
        Assert.Equal(MemoryProfileVerdict.NoRatedProfile, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var available in new[] { true, false })
            foreach (var enabled in new[] { true, false })
            {
                var advice = MemoryProfileAdvisor.Advise(available, enabled).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
