using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class TextureQualityAdvisorTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Vram_limited_lowers_until_fits(bool atMax)
    {
        var a = TextureQualityAdvisor.Advise(vramLimited: true, atMaxTextureSetting: atMax);
        Assert.Equal(TextureQualityVerdict.LowerUntilFits, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("VRAM", a.Advice);
    }

    [Fact]
    public void Headroom_not_maxed_raises_for_free_visuals()
    {
        var a = TextureQualityAdvisor.Advise(vramLimited: false, atMaxTextureSetting: false);
        Assert.Equal(TextureQualityVerdict.RaiseForFreeVisuals, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("gratuit", a.Advice);
    }

    [Fact]
    public void Maxed_and_fits_is_ideal()
    {
        var a = TextureQualityAdvisor.Advise(vramLimited: false, atMaxTextureSetting: true);
        Assert.Equal(TextureQualityVerdict.MaxedAndFitsIdeal, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var vramLimited in new[] { true, false })
            foreach (var atMax in new[] { true, false })
            {
                var advice = TextureQualityAdvisor.Advise(vramLimited, atMax).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
