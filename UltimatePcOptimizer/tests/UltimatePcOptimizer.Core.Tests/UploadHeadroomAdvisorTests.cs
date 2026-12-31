using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class UploadHeadroomAdvisorTests
{
    [Fact]
    public void Ample_link_is_comfortable()
    {
        var a = UploadHeadroomAdvisor.Advise(uploadMbps: 50, bitrateKbps: 6000);
        Assert.Equal(UploadHeadroom.Comfortable, a.Verdict);
        Assert.True(a.UsageRatio <= UploadHeadroomAdvisor.ComfortableMaxRatio);
    }

    [Fact]
    public void Mid_band_usage_is_tight()
    {
        // 10 Mbps up, 6000 kbps video: ~0.65 usage → between comfortable and tight ceilings.
        var a = UploadHeadroomAdvisor.Advise(uploadMbps: 10, bitrateKbps: 6000);
        Assert.Equal(UploadHeadroom.Tight, a.Verdict);
        Assert.True(a.UsageRatio > UploadHeadroomAdvisor.ComfortableMaxRatio);
        Assert.True(a.UsageRatio <= UploadHeadroomAdvisor.TightMaxRatio);
    }

    [Fact]
    public void Stream_exceeding_link_is_insufficient()
    {
        var a = UploadHeadroomAdvisor.Advise(uploadMbps: 5, bitrateKbps: 6000);
        Assert.Equal(UploadHeadroom.Insufficient, a.Verdict);
        Assert.True(a.UsageRatio > UploadHeadroomAdvisor.TightMaxRatio);
    }

    [Fact]
    public void Required_mbps_counts_audio_and_overhead()
    {
        var a = UploadHeadroomAdvisor.Advise(uploadMbps: 100, bitrateKbps: 6000, audioKbps: 160);
        double expected = (6000 + 160) * UploadHeadroomAdvisor.OverheadFactor / 1000.0;
        Assert.Equal(expected, a.RequiredMbps, 6);
    }

    [Fact]
    public void Usage_ratio_is_required_over_upload()
    {
        var a = UploadHeadroomAdvisor.Advise(uploadMbps: 20, bitrateKbps: 4500);
        Assert.Equal(a.RequiredMbps / 20.0, a.UsageRatio, 6);
    }

    [Fact]
    public void Recommended_bitrate_lands_at_comfortable_ceiling()
    {
        // The recommended video bitrate, played back through the advisor, must stay comfortable.
        var a = UploadHeadroomAdvisor.Advise(uploadMbps: 10, bitrateKbps: 6000);
        var replay = UploadHeadroomAdvisor.Advise(uploadMbps: 10, bitrateKbps: a.RecommendedMaxBitrateKbps);
        Assert.Equal(UploadHeadroom.Comfortable, replay.Verdict);
    }

    [Fact]
    public void Recommended_bitrate_is_floored_at_zero_on_tiny_links()
    {
        var a = UploadHeadroomAdvisor.Advise(uploadMbps: 0.2, bitrateKbps: 3000);
        Assert.Equal(UploadHeadroom.Insufficient, a.Verdict);
        Assert.True(a.RecommendedMaxBitrateKbps >= 0);
    }

    [Fact]
    public void Custom_audio_changes_required_and_recommendation()
    {
        var low = UploadHeadroomAdvisor.Advise(uploadMbps: 10, bitrateKbps: 6000, audioKbps: 0);
        var high = UploadHeadroomAdvisor.Advise(uploadMbps: 10, bitrateKbps: 6000, audioKbps: 320);
        Assert.True(high.RequiredMbps > low.RequiredMbps);
        Assert.True(high.RecommendedMaxBitrateKbps < low.RecommendedMaxBitrateKbps);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    public void Nonpositive_upload_throws(double upload)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UploadHeadroomAdvisor.Advise(upload, 6000));
    }

    [Fact]
    public void Negative_bitrate_throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UploadHeadroomAdvisor.Advise(10, -1));
    }
}
