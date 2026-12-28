using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class WidgetsBoardAdvisorTests
{
    [Fact]
    public void Disabled_nothing_to_do()
    {
        var a = WidgetsBoardAdvisor.Advise(widgetsEnabled: false, userUsesWidgets: false, accidentalHoverBothers: true);
        Assert.Equal(WidgetsBoardVerdict.DisabledNothingToDo, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Used_is_kept()
    {
        var a = WidgetsBoardAdvisor.Advise(widgetsEnabled: true, userUsesWidgets: true, accidentalHoverBothers: true);
        Assert.Equal(WidgetsBoardVerdict.KeptUsefulMinorBackground, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Unused_with_hover_annoyance_disables()
    {
        var a = WidgetsBoardAdvisor.Advise(widgetsEnabled: true, userUsesWidgets: false, accidentalHoverBothers: true);
        Assert.Equal(WidgetsBoardVerdict.DisableDeclutterAndHover, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Unused_no_annoyance_is_optional()
    {
        var a = WidgetsBoardAdvisor.Advise(widgetsEnabled: true, userUsesWidgets: false, accidentalHoverBothers: false);
        Assert.Equal(WidgetsBoardVerdict.OptionalDisableUnusedLightBackground, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Only_suggests_change_for_unused_enabled_with_hover()
    {
        foreach (var enabled in new[] { true, false })
            foreach (var uses in new[] { true, false })
                foreach (var hover in new[] { true, false })
                {
                    var a = WidgetsBoardAdvisor.Advise(enabled, uses, hover);
                    Assert.Equal(enabled && !uses && hover, a.ChangeSuggested);
                    Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
                }
    }
}
