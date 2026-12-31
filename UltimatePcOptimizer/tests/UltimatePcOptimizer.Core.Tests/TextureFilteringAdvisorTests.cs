using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class TextureFilteringAdvisorTests
{
    [Fact]
    public void High_quality_is_excellent_no_change()
    {
        var a = TextureFilteringAdvisor.Advise(TextureFilteringQuality.HighQuality);
        Assert.Equal(TextureFilteringVerdict.HighQualityExcellent, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Quality_is_healthy_default_no_change()
    {
        var a = TextureFilteringAdvisor.Advise(TextureFilteringQuality.Quality);
        Assert.Equal(TextureFilteringVerdict.QualityHealthyDefault, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Performance_is_a_minor_tradeoff_suggesting_revert()
    {
        var a = TextureFilteringAdvisor.Advise(TextureFilteringQuality.Performance);
        Assert.Equal(TextureFilteringVerdict.PerformanceMinorTradeoff, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("Qualité", a.Advice);
    }

    [Fact]
    public void High_performance_is_a_placebo_suggesting_revert()
    {
        var a = TextureFilteringAdvisor.Advise(TextureFilteringQuality.HighPerformance);
        Assert.Equal(TextureFilteringVerdict.HighPerformancePlacebo, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("placebo", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_modes()
    {
        foreach (var q in new[] { TextureFilteringQuality.HighQuality, TextureFilteringQuality.Quality,
                     TextureFilteringQuality.Performance, TextureFilteringQuality.HighPerformance })
        {
            var advice = TextureFilteringAdvisor.Advise(q).Advice;
            Assert.False(string.IsNullOrWhiteSpace(advice));
            Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
        }
    }
}
