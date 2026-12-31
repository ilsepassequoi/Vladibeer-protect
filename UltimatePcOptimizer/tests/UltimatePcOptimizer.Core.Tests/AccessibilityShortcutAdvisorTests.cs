using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class AccessibilityShortcutAdvisorTests
{
    [Fact]
    public void No_shortcuts_active_is_none()
    {
        var a = AccessibilityShortcutAdvisor.Assess(false, false, false);
        Assert.Equal(AccessibilityShortcutVerdict.None, a.Verdict);
        Assert.Empty(a.ShortcutsToDisable);
    }

    [Fact]
    public void Sticky_keys_shortcut_is_flagged()
    {
        var a = AccessibilityShortcutAdvisor.Assess(stickyKeysShortcutEnabled: true,
            filterKeysShortcutEnabled: false, toggleKeysShortcutEnabled: false);
        Assert.Equal(AccessibilityShortcutVerdict.DisableRecommended, a.Verdict);
        Assert.Single(a.ShortcutsToDisable);
        Assert.Contains("rémanentes", a.ShortcutsToDisable[0]);
        Assert.Contains("Maj ×5", a.Advice);
    }

    [Fact]
    public void All_three_shortcuts_are_listed()
    {
        var a = AccessibilityShortcutAdvisor.Assess(true, true, true);
        Assert.Equal(AccessibilityShortcutVerdict.DisableRecommended, a.Verdict);
        Assert.Equal(3, a.ShortcutsToDisable.Count);
    }

    [Fact]
    public void Advice_disables_the_shortcut_not_the_feature()
    {
        var a = AccessibilityShortcutAdvisor.Assess(false, true, false);
        Assert.Contains("pas la fonction", a.Advice);
        Assert.Contains("reste disponible", a.Advice);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, false)]
    [InlineData(false, true, true)]
    [InlineData(true, true, true)]
    public void Never_promises_fps(bool sticky, bool filter, bool toggle)
    {
        var a = AccessibilityShortcutAdvisor.Assess(sticky, filter, toggle);
        Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), a.Advice);
        Assert.False(string.IsNullOrWhiteSpace(a.Advice));
    }
}
