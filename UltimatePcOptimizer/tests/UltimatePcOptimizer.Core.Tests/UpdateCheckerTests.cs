using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class UpdateCheckerTests
{
    [Theory]
    [InlineData("1.2.3", 1, 2, 3)]
    [InlineData("v2.0", 2, 0, 0)]
    [InlineData("3", 3, 0, 0)]
    [InlineData("1.2.3-beta+build7", 1, 2, 3)]
    [InlineData("  1.4.0  ", 1, 4, 0)]
    public void Parses_valid_versions(string s, int maj, int min, int patch)
    {
        Assert.True(AppVersion.TryParse(s, out var v));
        Assert.Equal(new AppVersion(maj, min, patch), v);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("1.2.3.4")]
    [InlineData("-1.0")]
    [InlineData("1.x")]
    public void Rejects_invalid_versions(string s)
        => Assert.False(AppVersion.TryParse(s, out _));

    [Fact]
    public void Compares_by_major_then_minor_then_patch()
    {
        Assert.True(AppVersion.Parse("1.0.0") < AppVersion.Parse("1.0.1"));
        Assert.True(AppVersion.Parse("1.0.1") < AppVersion.Parse("1.1.0"));
        Assert.True(AppVersion.Parse("1.9.9") < AppVersion.Parse("2.0.0"));
        Assert.True(AppVersion.Parse("2.0.0") > AppVersion.Parse("1.9.9"));
        Assert.Equal(0, AppVersion.Parse("1.2.3").CompareTo(AppVersion.Parse("1.2.3")));
    }

    private static ReleaseManifest Manifest(string latest, string minSupported) =>
        new(AppVersion.Parse(latest), AppVersion.Parse(minSupported), "https://example/app.msix", "deadbeef");

    [Fact]
    public void Up_to_date_when_equal_to_latest()
    {
        var d = UpdateChecker.Decide(AppVersion.Parse("1.2.0"), Manifest("1.2.0", "1.0.0"));
        Assert.Equal(UpdateStatus.UpToDate, d.Status);
        Assert.False(d.ShouldOffer);
    }

    [Fact]
    public void Optional_update_when_newer_exists_and_still_supported()
    {
        var d = UpdateChecker.Decide(AppVersion.Parse("1.2.0"), Manifest("1.3.0", "1.0.0"));
        Assert.Equal(UpdateStatus.UpdateAvailable, d.Status);
        Assert.True(d.ShouldOffer);
        Assert.False(d.IsMandatory);
        Assert.Contains("1.2.0", d.Summary);
        Assert.Contains("1.3.0", d.Summary);
    }

    [Fact]
    public void Mandatory_update_when_below_minimum_supported()
    {
        var d = UpdateChecker.Decide(AppVersion.Parse("0.9.0"), Manifest("1.3.0", "1.0.0"));
        Assert.Equal(UpdateStatus.MandatoryUpdate, d.Status);
        Assert.True(d.ShouldOffer);
        Assert.True(d.IsMandatory);
    }

    [Fact]
    public void Ahead_of_latest_is_not_offered_a_downgrade()
    {
        var d = UpdateChecker.Decide(AppVersion.Parse("1.4.0"), Manifest("1.3.0", "1.0.0"));
        Assert.Equal(UpdateStatus.AheadOfLatest, d.Status);
        Assert.False(d.ShouldOffer);
        Assert.False(d.IsMandatory);
    }
}
