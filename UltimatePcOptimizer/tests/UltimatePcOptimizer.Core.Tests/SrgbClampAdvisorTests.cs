using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class SrgbClampAdvisorTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Standard_gamut_needs_no_clamp(bool clampActive)
    {
        var a = SrgbClampAdvisor.Advise(wideGamutPanel: false, srgbClampActive: clampActive, hdrActive: false);
        Assert.Equal(SrgbClampVerdict.StandardGamutNoClampNeeded, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Wide_gamut_in_hdr_is_managed(bool clampActive)
    {
        var a = SrgbClampAdvisor.Advise(wideGamutPanel: true, srgbClampActive: clampActive, hdrActive: true);
        Assert.Equal(SrgbClampVerdict.WideGamutHdrManaged, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Wide_gamut_sdr_clamped_is_accurate()
    {
        var a = SrgbClampAdvisor.Advise(true, srgbClampActive: true, hdrActive: false);
        Assert.Equal(SrgbClampVerdict.WideGamutClampedAccurate, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Wide_gamut_sdr_unclamped_is_oversaturated_and_suggests_change()
    {
        var a = SrgbClampAdvisor.Advise(true, srgbClampActive: false, hdrActive: false);
        Assert.Equal(SrgbClampVerdict.WideGamutUnclampedOversaturated, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("sRGB", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var wide in new[] { true, false })
            foreach (var clamp in new[] { true, false })
                foreach (var hdr in new[] { true, false })
                {
                    var advice = SrgbClampAdvisor.Advise(wide, clamp, hdr).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
