using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class RefreshRateSelectionAdvisorTests
{
    [Theory]
    [InlineData(0, 60)]
    [InlineData(144, 0)]
    [InlineData(-1, -1)]
    public void Invalid_values_are_unknown(int max, int selected)
    {
        var a = RefreshRateSelectionAdvisor.Advise(max, selected);
        Assert.Equal(RefreshRateSelectionVerdict.Unknown, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(144, 144)]
    [InlineData(60, 60)]
    [InlineData(60, 59)]   // tolérance d'arrondi
    [InlineData(144, 143)]
    public void At_or_near_max_is_optimal(int max, int selected)
    {
        var a = RefreshRateSelectionAdvisor.Advise(max, selected);
        Assert.Equal(RefreshRateSelectionVerdict.AtMaxOptimal, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(144, 60)]
    [InlineData(240, 144)]
    [InlineData(165, 60)]
    public void Below_max_suggests_raising(int max, int selected)
    {
        var a = RefreshRateSelectionAdvisor.Advise(max, selected);
        Assert.Equal(RefreshRateSelectionVerdict.BelowMaxRaiseIt, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains($"{selected} Hz", a.Advice);
        Assert.Contains($"{max} Hz", a.Advice);
    }

    [Fact]
    public void Selection_above_max_is_inconsistent()
    {
        var a = RefreshRateSelectionAdvisor.Advise(panelMaxHz: 60, selectedHz: 144);
        Assert.Equal(RefreshRateSelectionVerdict.SelectionAboveMaxInconsistent, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Values_are_echoed_back()
    {
        var a = RefreshRateSelectionAdvisor.Advise(144, 60);
        Assert.Equal(144, a.PanelMaxHz);
        Assert.Equal(60, a.SelectedHz);
    }

    [Fact]
    public void Never_promises_fps_across_a_grid()
    {
        int[] maxes = { 0, 60, 75, 144, 165, 240 };
        int[] selected = { 0, 30, 59, 60, 120, 144, 240 };
        foreach (var m in maxes)
            foreach (var s in selected)
            {
                var advice = RefreshRateSelectionAdvisor.Advise(m, s).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
