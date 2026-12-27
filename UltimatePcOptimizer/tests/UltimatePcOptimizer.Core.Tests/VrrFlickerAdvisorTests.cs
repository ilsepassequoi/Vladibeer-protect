using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class VrrFlickerAdvisorTests
{
    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void Vrr_off_is_not_applicable(bool flicker, bool capped)
    {
        var a = VrrFlickerAdvisor.Advise(vrrEnabled: false, flickerObserved: flicker, framerateCapped: capped);
        Assert.Equal(VrrFlickerVerdict.VrrOffNotApplicable, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Vrr_on_without_flicker_is_nothing_to_do(bool capped)
    {
        var a = VrrFlickerAdvisor.Advise(vrrEnabled: true, flickerObserved: false, framerateCapped: capped);
        Assert.Equal(VrrFlickerVerdict.NoFlickerNothingToDo, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Flicker_without_cap_suggests_capping()
    {
        var a = VrrFlickerAdvisor.Advise(vrrEnabled: true, flickerObserved: true, framerateCapped: false);
        Assert.Equal(VrrFlickerVerdict.CapFramerate, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("plafonn", a.Advice);
    }

    [Fact]
    public void Flicker_despite_cap_is_panel_limitation()
    {
        var a = VrrFlickerAdvisor.Advise(vrrEnabled: true, flickerObserved: true, framerateCapped: true);
        Assert.Equal(VrrFlickerVerdict.PanelLimitationDisableForTitle, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("dalle", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var vrr in new[] { true, false })
            foreach (var flicker in new[] { true, false })
                foreach (var capped in new[] { true, false })
                {
                    var advice = VrrFlickerAdvisor.Advise(vrr, flicker, capped).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
