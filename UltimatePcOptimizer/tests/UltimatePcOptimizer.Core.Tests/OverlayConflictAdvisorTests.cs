using System;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class OverlayConflictAdvisorTests
{
    [Theory]
    [InlineData("RTSS.exe", true)]
    [InlineData("rtss", true)]
    [InlineData("MSIAfterburner.exe", true)]
    [InlineData("Discord.exe", true)]
    [InlineData("GameBar.exe", true)]
    [InlineData("chrome.exe", false)]
    [InlineData("valorant.exe", false)]
    [InlineData("discordptb", false)]   // pas de correspondance par sous-chaîne
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Recognizes_known_overlays_by_exact_name(string? proc, bool expected)
        => Assert.Equal(expected, OverlayConflictAdvisor.IsKnownOverlay(proc));

    [Fact]
    public void No_overlay_is_no_risk()
    {
        var a = OverlayConflictAdvisor.Assess(new[] { "valorant.exe", "chrome.exe", "explorer.exe" });
        Assert.Equal(OverlayConflictRisk.None, a.Risk);
        Assert.Empty(a.RecognizedOverlays);
    }

    [Fact]
    public void A_single_overlay_is_low_risk()
    {
        var a = OverlayConflictAdvisor.Assess(new[] { "game.exe", "Discord.exe" });
        Assert.Equal(OverlayConflictRisk.Low, a.Risk);
        Assert.Equal(new[] { "Discord" }, a.RecognizedOverlays);
    }

    [Fact]
    public void Several_overlays_are_elevated_risk_with_anticheat_warning()
    {
        var a = OverlayConflictAdvisor.Assess(new[] { "RTSS.exe", "Discord.exe", "MSIAfterburner.exe" });
        Assert.Equal(OverlayConflictRisk.Elevated, a.Risk);
        Assert.Equal(3, a.RecognizedOverlays.Count);
        Assert.Contains("anti-triche", a.Guidance);
        Assert.Contains("hook", a.Guidance);
    }

    [Fact]
    public void Variants_of_the_same_overlay_are_deduplicated()
    {
        var a = OverlayConflictAdvisor.Assess(new[] { "RTSS.exe", "RivaTunerStatisticsServer.exe" });
        Assert.Single(a.RecognizedOverlays);
        Assert.Equal("RivaTuner (RTSS)", a.RecognizedOverlays[0]);
        Assert.Equal(OverlayConflictRisk.Low, a.Risk);
    }

    [Fact]
    public void Recognized_list_is_sorted_and_deterministic()
    {
        var a = OverlayConflictAdvisor.Assess(new[] { "Overwolf.exe", "Discord.exe", "Medal.exe" });
        Assert.Equal(new[] { "Discord", "Medal", "Overwolf" }, a.RecognizedOverlays);
    }

    [Fact]
    public void Null_input_throws()
        => Assert.Throws<ArgumentNullException>(() => OverlayConflictAdvisor.Assess(null!));

    [Fact]
    public void Never_promises_fps()
    {
        var cases = new[]
        {
            Array.Empty<string>(),
            new[] { "Discord.exe" },
            new[] { "RTSS.exe", "Discord.exe", "Overwolf.exe" }
        };
        foreach (var procs in cases)
        {
            var a = OverlayConflictAdvisor.Assess(procs);
            Assert.False(FpsClaimDetector.ContainsClaim(a.Guidance), a.Guidance);
            Assert.False(string.IsNullOrWhiteSpace(a.Guidance));
        }
    }
}
