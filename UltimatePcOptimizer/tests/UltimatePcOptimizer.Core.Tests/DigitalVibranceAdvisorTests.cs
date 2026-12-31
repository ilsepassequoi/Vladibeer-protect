using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class DigitalVibranceAdvisorTests
{
    [Fact]
    public void Competitive_default_raises_moderately()
    {
        var a = DigitalVibranceAdvisor.Advise(VibranceSetting.Default, prioritizeCompetitiveVisibility: true);
        Assert.Equal(DigitalVibranceVerdict.RaiseModeratelyForVisibility, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Competitive_raised_is_good_balance()
    {
        var a = DigitalVibranceAdvisor.Advise(VibranceSetting.Raised, prioritizeCompetitiveVisibility: true);
        Assert.Equal(DigitalVibranceVerdict.RaisedGoodCompetitiveBalance, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Competitive_maxed_is_optional_ease()
    {
        var a = DigitalVibranceAdvisor.Advise(VibranceSetting.Maxed, prioritizeCompetitiveVisibility: true);
        Assert.Equal(DigitalVibranceVerdict.MaxedOptionalEaseForComfort, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Accuracy_default_keeps()
    {
        var a = DigitalVibranceAdvisor.Advise(VibranceSetting.Default, prioritizeCompetitiveVisibility: false);
        Assert.Equal(DigitalVibranceVerdict.DefaultAccurateKeep, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(VibranceSetting.Raised)]
    [InlineData(VibranceSetting.Maxed)]
    public void Accuracy_boosted_lowers(VibranceSetting setting)
    {
        var a = DigitalVibranceAdvisor.Advise(setting, prioritizeCompetitiveVisibility: false);
        Assert.Equal(DigitalVibranceVerdict.BoostedButWantAccuracyLower, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (VibranceSetting setting in System.Enum.GetValues(typeof(VibranceSetting)))
            foreach (var competitive in new[] { true, false })
            {
                var advice = DigitalVibranceAdvisor.Advise(setting, competitive).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
