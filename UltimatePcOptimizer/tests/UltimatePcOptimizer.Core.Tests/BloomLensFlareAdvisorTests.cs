using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class BloomLensFlareAdvisorTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void None_enabled_is_clear_view(bool prioritizeClarity)
    {
        var a = BloomLensFlareAdvisor.Advise(bloomEnabled: false, lensFlareEnabled: false, prioritizeClarity);
        Assert.Equal(BloomLensFlareVerdict.NoneEnabledClearView, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void Enabled_and_clarity_priority_disables(bool bloom, bool lensFlare)
    {
        var a = BloomLensFlareAdvisor.Advise(bloom, lensFlare, prioritizeClarity: true);
        Assert.Equal(BloomLensFlareVerdict.DisableForClarity, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void Enabled_without_clarity_priority_is_cosmetic_keep(bool bloom, bool lensFlare)
    {
        var a = BloomLensFlareAdvisor.Advise(bloom, lensFlare, prioritizeClarity: false);
        Assert.Equal(BloomLensFlareVerdict.CosmeticKeepIfLiked, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var bloom in new[] { true, false })
            foreach (var lensFlare in new[] { true, false })
                foreach (var clarity in new[] { true, false })
                {
                    var advice = BloomLensFlareAdvisor.Advise(bloom, lensFlare, clarity).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
