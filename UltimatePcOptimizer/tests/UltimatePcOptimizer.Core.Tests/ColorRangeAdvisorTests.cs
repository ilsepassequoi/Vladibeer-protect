using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ColorRangeAdvisorTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Full_range_is_correct_on_any_display(bool tv)
    {
        var a = ColorRangeAdvisor.Assess(ColorOutputRange.Full, tv);
        Assert.Equal(ColorRangeVerdict.FullCorrect, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Limited_on_a_monitor_is_flagged_for_correction()
    {
        var a = ColorRangeAdvisor.Assess(ColorOutputRange.Limited, displayIsTelevision: false);
        Assert.Equal(ColorRangeVerdict.LimitedOnMonitor, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("Complet", a.Advice);
    }

    [Fact]
    public void Limited_on_a_television_is_acknowledged_not_forced()
    {
        var a = ColorRangeAdvisor.Assess(ColorOutputRange.Limited, displayIsTelevision: true);
        Assert.Equal(ColorRangeVerdict.LimitedOnTelevision, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("attendu", a.Advice.ToLowerInvariant());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Unknown_range_is_unknown(bool tv)
        => Assert.Equal(ColorRangeVerdict.Unknown, ColorRangeAdvisor.Assess(ColorOutputRange.Unknown, tv).Verdict);

    [Theory]
    [InlineData(ColorOutputRange.Full, false)]
    [InlineData(ColorOutputRange.Limited, false)]
    [InlineData(ColorOutputRange.Limited, true)]
    [InlineData(ColorOutputRange.Unknown, false)]
    public void Never_promises_fps(ColorOutputRange range, bool tv)
    {
        var a = ColorRangeAdvisor.Assess(range, tv);
        Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), a.Advice);
        Assert.False(string.IsNullOrWhiteSpace(a.Advice));
    }
}
