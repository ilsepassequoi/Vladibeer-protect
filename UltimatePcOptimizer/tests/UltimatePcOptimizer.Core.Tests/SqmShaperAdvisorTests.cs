using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class SqmShaperAdvisorTests
{
    [Fact]
    public void Default_percent_caps_at_ninety_percent()
    {
        var a = SqmShaperAdvisor.Suggest(downloadMbps: 100, uploadMbps: 20);
        Assert.Equal(90, a.Percent, 6);
        Assert.Equal(90, a.DownloadCapMbps, 1);
        Assert.Equal(18, a.UploadCapMbps, 1);
    }

    [Fact]
    public void Custom_percent_is_applied_to_both_directions()
    {
        var a = SqmShaperAdvisor.Suggest(downloadMbps: 200, uploadMbps: 10, percent: 85);
        Assert.Equal(170, a.DownloadCapMbps, 1);
        Assert.Equal(8.5, a.UploadCapMbps, 1);
    }

    [Fact]
    public void Default_is_in_recommended_band()
    {
        Assert.True(SqmShaperAdvisor.Suggest(50, 10).InRecommendedBand);
    }

    [Theory]
    [InlineData(85, true)]
    [InlineData(95, true)]
    [InlineData(70, false)]
    [InlineData(99, false)]
    public void Recommended_band_is_85_to_95_percent(double percent, bool expected)
    {
        Assert.Equal(expected, SqmShaperAdvisor.Suggest(100, 20, percent).InRecommendedBand);
    }

    [Fact]
    public void Caps_are_rounded_to_one_decimal()
    {
        var a = SqmShaperAdvisor.Suggest(downloadMbps: 33, uploadMbps: 7, percent: 90);
        Assert.Equal(29.7, a.DownloadCapMbps, 3);  // 33 * 0.9
        Assert.Equal(6.3, a.UploadCapMbps, 3);     // 7 * 0.9
    }

    [Fact]
    public void Note_is_honest_and_makes_no_fps_promise()
    {
        var a = SqmShaperAdvisor.Suggest(100, 20);
        Assert.Contains("guidé", a.Note);
        Assert.Contains("pas sur le FPS", a.Note);
        Assert.DoesNotContain("+", a.Note);
    }

    [Theory]
    [InlineData(0, 10, 90)]
    [InlineData(100, 0, 90)]
    [InlineData(100, 20, 0)]
    [InlineData(100, 20, 150)]
    [InlineData(double.NaN, 20, 90)]
    public void Invalid_inputs_throw(double down, double up, double percent)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => SqmShaperAdvisor.Suggest(down, up, percent));
    }
}
