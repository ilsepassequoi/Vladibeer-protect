using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class DisplayLinkBandwidthAdvisorTests
{
    [Fact]
    public void Uhd_144_does_not_fit_on_hdmi_20()
    {
        var a = DisplayLinkBandwidthAdvisor.Assess(3840, 2160, 144, DisplayLinkStandard.Hdmi20);
        Assert.Equal(DisplayLinkVerdict.Insufficient, a.Verdict);
        Assert.False(a.DscMayHelp);
        Assert.Contains("standard supérieur", a.Advice);
    }

    [Fact]
    public void Uhd_144_fits_on_hdmi_21()
    {
        var a = DisplayLinkBandwidthAdvisor.Assess(3840, 2160, 144, DisplayLinkStandard.Hdmi21);
        Assert.Equal(DisplayLinkVerdict.Sufficient, a.Verdict);
    }

    [Fact]
    public void Uhd_144_over_dp14_is_insufficient_but_dsc_is_noted()
    {
        var a = DisplayLinkBandwidthAdvisor.Assess(3840, 2160, 144, DisplayLinkStandard.DisplayPort14);
        Assert.Equal(DisplayLinkVerdict.Insufficient, a.Verdict);
        Assert.True(a.DscMayHelp);
        Assert.Contains("DSC", a.Advice);
    }

    [Fact]
    public void Fhd_240_does_not_fit_on_hdmi_14_but_fits_on_hdmi_20()
    {
        Assert.Equal(DisplayLinkVerdict.Insufficient,
            DisplayLinkBandwidthAdvisor.Assess(1920, 1080, 240, DisplayLinkStandard.Hdmi14).Verdict);
        Assert.Equal(DisplayLinkVerdict.Sufficient,
            DisplayLinkBandwidthAdvisor.Assess(1920, 1080, 240, DisplayLinkStandard.Hdmi20).Verdict);
    }

    [Fact]
    public void Qhd_144_is_marginal_on_hdmi_20()
    {
        var a = DisplayLinkBandwidthAdvisor.Assess(2560, 1440, 144, DisplayLinkStandard.Hdmi20);
        Assert.Equal(DisplayLinkVerdict.Marginal, a.Verdict);
    }

    [Theory]
    [InlineData(0, 1080, 144, DisplayLinkStandard.Hdmi20)]
    [InlineData(1920, 0, 144, DisplayLinkStandard.Hdmi20)]
    [InlineData(1920, 1080, 0, DisplayLinkStandard.Hdmi20)]
    [InlineData(1920, 1080, double.NaN, DisplayLinkStandard.Hdmi20)]
    [InlineData(1920, 1080, 144, DisplayLinkStandard.Unknown)]
    public void Invalid_inputs_are_unknown(int w, int h, double hz, DisplayLinkStandard link)
        => Assert.Equal(DisplayLinkVerdict.Unknown, DisplayLinkBandwidthAdvisor.Assess(w, h, hz, link).Verdict);

    [Fact]
    public void Reports_estimates_for_a_valid_mode()
    {
        var a = DisplayLinkBandwidthAdvisor.Assess(2560, 1440, 144, DisplayLinkStandard.DisplayPort14);
        Assert.True(a.RequiredGbps > 0);
        Assert.True(a.LinkCapacityGbps > 0);
    }

    [Theory]
    [InlineData(3840, 2160, 144, DisplayLinkStandard.Hdmi20)]
    [InlineData(3840, 2160, 144, DisplayLinkStandard.Hdmi21)]
    [InlineData(1920, 1080, 240, DisplayLinkStandard.Hdmi14)]
    [InlineData(2560, 1440, 144, DisplayLinkStandard.DisplayPort12)]
    [InlineData(1920, 1080, 0, DisplayLinkStandard.Unknown)]
    public void Never_promises_fps(int w, int h, double hz, DisplayLinkStandard link)
    {
        var a = DisplayLinkBandwidthAdvisor.Assess(w, h, hz, link);
        Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), a.Advice);
        Assert.False(string.IsNullOrWhiteSpace(a.Advice));
    }
}
