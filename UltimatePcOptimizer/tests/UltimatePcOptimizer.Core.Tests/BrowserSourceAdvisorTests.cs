using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class BrowserSourceAdvisorTests
{
    [Fact]
    public void No_browser_sources_nothing_to_tune()
    {
        var a = BrowserSourceAdvisor.Advise(hasBrowserSources: false, highFpsBrowserSources: true, inactiveSourcesKeptRunning: true);
        Assert.Equal(BrowserSourceVerdict.NoBrowserSources, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void High_fps_source_is_capped()
    {
        var a = BrowserSourceAdvisor.Advise(hasBrowserSources: true, highFpsBrowserSources: true, inactiveSourcesKeptRunning: false);
        Assert.Equal(BrowserSourceVerdict.CapBrowserFpsToStream, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void High_fps_takes_priority_over_shutdown()
    {
        var a = BrowserSourceAdvisor.Advise(hasBrowserSources: true, highFpsBrowserSources: true, inactiveSourcesKeptRunning: true);
        Assert.Equal(BrowserSourceVerdict.CapBrowserFpsToStream, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Inactive_sources_running_suggests_shutdown_when_hidden()
    {
        var a = BrowserSourceAdvisor.Advise(hasBrowserSources: true, highFpsBrowserSources: false, inactiveSourcesKeptRunning: true);
        Assert.Equal(BrowserSourceVerdict.EnableShutdownWhenHidden, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Well_configured_sources_are_kept()
    {
        var a = BrowserSourceAdvisor.Advise(hasBrowserSources: true, highFpsBrowserSources: false, inactiveSourcesKeptRunning: false);
        Assert.Equal(BrowserSourceVerdict.WellConfiguredKeep, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Change_matches_expected_and_never_promises_fps()
    {
        foreach (var has in new[] { true, false })
            foreach (var highFps in new[] { true, false })
                foreach (var inactive in new[] { true, false })
                {
                    var a = BrowserSourceAdvisor.Advise(has, highFps, inactive);
                    bool expectChange = has && (highFps || inactive);
                    Assert.Equal(expectChange, a.ChangeSuggested);
                    Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
                }
    }
}
