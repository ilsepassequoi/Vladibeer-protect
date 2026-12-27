using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class OledBurnInCareAdvisorTests
{
    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void Non_oled_is_nothing_to_do(bool maintenance, bool minimized)
    {
        var a = OledBurnInCareAdvisor.Advise(isOled: false,
            pixelRefreshMaintenanceRun: maintenance, staticElementsMinimized: minimized);
        Assert.Equal(OledBurnInCareVerdict.NotOledNothingToDo, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Oled_both_in_place_is_well_protected()
    {
        var a = OledBurnInCareAdvisor.Advise(true, pixelRefreshMaintenanceRun: true, staticElementsMinimized: true);
        Assert.Equal(OledBurnInCareVerdict.WellProtected, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Oled_skipping_maintenance_suggests_enabling_it()
    {
        var a = OledBurnInCareAdvisor.Advise(true, pixelRefreshMaintenanceRun: false, staticElementsMinimized: true);
        Assert.Equal(OledBurnInCareVerdict.EnableMaintenance, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Oled_static_elements_persist_suggests_reducing_them()
    {
        var a = OledBurnInCareAdvisor.Advise(true, pixelRefreshMaintenanceRun: true, staticElementsMinimized: false);
        Assert.Equal(OledBurnInCareVerdict.ReduceStaticElements, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("barre des tâches", a.Advice);
    }

    [Fact]
    public void Oled_neither_needs_both()
    {
        var a = OledBurnInCareAdvisor.Advise(true, pixelRefreshMaintenanceRun: false, staticElementsMinimized: false);
        Assert.Equal(OledBurnInCareVerdict.BothNeeded, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var oled in new[] { true, false })
            foreach (var maint in new[] { true, false })
                foreach (var min in new[] { true, false })
                {
                    var advice = OledBurnInCareAdvisor.Advise(oled, maint, min).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
