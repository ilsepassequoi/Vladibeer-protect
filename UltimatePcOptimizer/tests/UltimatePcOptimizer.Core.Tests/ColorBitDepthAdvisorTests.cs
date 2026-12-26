using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ColorBitDepthAdvisorTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-4)]
    public void Non_positive_depth_is_unknown(int bits)
    {
        var a = ColorBitDepthAdvisor.Advise(bits, hdrInUse: false);
        Assert.Equal(ColorBitDepthVerdict.Unknown, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Eight_bit_sdr_is_fine_no_change()
    {
        var a = ColorBitDepthAdvisor.Advise(8, hdrInUse: false);
        Assert.Equal(ColorBitDepthVerdict.EightBitFineForSdr, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Eight_bit_with_hdr_suggests_ten_bit()
    {
        var a = ColorBitDepthAdvisor.Advise(8, hdrInUse: true);
        Assert.Equal(ColorBitDepthVerdict.EightBitHdrConsiderTen, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Ten_bit_sdr_is_optional_no_change()
    {
        var a = ColorBitDepthAdvisor.Advise(10, hdrInUse: false);
        Assert.Equal(ColorBitDepthVerdict.TenBitOptionalForSdr, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(12)]
    public void Ten_bit_or_more_with_hdr_is_the_right_choice(int bits)
    {
        var a = ColorBitDepthAdvisor.Advise(bits, hdrInUse: true);
        Assert.Equal(ColorBitDepthVerdict.TenBitGoodForHdr, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void All_paths_mention_the_bandwidth_tradeoff_except_unknown()
    {
        Assert.Contains("bande passante", ColorBitDepthAdvisor.Advise(8, false).Advice);
        Assert.Contains("bande passante", ColorBitDepthAdvisor.Advise(8, true).Advice);
        Assert.Contains("bande passante", ColorBitDepthAdvisor.Advise(10, false).Advice);
        Assert.Contains("bande passante", ColorBitDepthAdvisor.Advise(10, true).Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var bits in new[] { -1, 0, 6, 8, 10, 12 })
            foreach (var hdr in new[] { true, false })
            {
                var advice = ColorBitDepthAdvisor.Advise(bits, hdr).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
