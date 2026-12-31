using System;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ReleaseManifestValidatorTests
{
    private const string GoodSha = "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";

    private static ReleaseManifest Manifest(
        string latest = "1.4.0", string min = "1.2.0",
        string url = "https://downloads.example.com/pkg.msix", string sha = GoodSha) =>
        new(AppVersion.Parse(latest), AppVersion.Parse(min), url, sha);

    [Fact]
    public void Valid_manifest_has_no_problems()
    {
        var v = ReleaseManifestValidator.Validate(Manifest());
        Assert.True(v.IsValid);
        Assert.Empty(v.Problems);
    }

    [Fact]
    public void Min_equal_to_latest_is_allowed()
        => Assert.True(ReleaseManifestValidator.Validate(Manifest(latest: "1.4.0", min: "1.4.0")).IsValid);

    [Fact]
    public void Min_greater_than_latest_is_flagged()
    {
        var v = ReleaseManifestValidator.Validate(Manifest(latest: "1.4.0", min: "2.0.0"));
        Assert.Contains(ManifestProblem.MinGreaterThanLatest, v.Problems);
    }

    [Fact]
    public void Missing_url_is_flagged()
        => Assert.Contains(ManifestProblem.DownloadUrlMissing,
            ReleaseManifestValidator.Validate(Manifest(url: "   ")).Problems);

    [Fact]
    public void Relative_url_is_flagged_not_absolute()
        => Assert.Contains(ManifestProblem.DownloadUrlNotAbsolute,
            ReleaseManifestValidator.Validate(Manifest(url: "downloads/pkg.msix")).Problems);

    [Fact]
    public void Http_url_is_rejected_requires_https()
        => Assert.Contains(ManifestProblem.DownloadUrlNotHttps,
            ReleaseManifestValidator.Validate(Manifest(url: "http://downloads.example.com/pkg.msix")).Problems);

    [Fact]
    public void Bad_sha_is_flagged()
        => Assert.Contains(ManifestProblem.InvalidSha256,
            ReleaseManifestValidator.Validate(Manifest(sha: "deadbeef")).Problems);

    [Fact]
    public void Multiple_problems_accumulate()
    {
        var v = ReleaseManifestValidator.Validate(Manifest(latest: "1.0.0", min: "2.0.0", url: "ftp://x/y", sha: "nope"));
        Assert.False(v.IsValid);
        Assert.Contains(ManifestProblem.MinGreaterThanLatest, v.Problems);
        Assert.Contains(ManifestProblem.DownloadUrlNotHttps, v.Problems);
        Assert.Contains(ManifestProblem.InvalidSha256, v.Problems);
    }

    [Fact]
    public void Null_manifest_throws()
        => Assert.Throws<ArgumentNullException>(() => ReleaseManifestValidator.Validate(null!));

    [Theory]
    [InlineData(GoodSha, true)]
    [InlineData("sha256:" + GoodSha, true)]
    [InlineData("deadbeef", false)]
    [InlineData(null, false)]
    public void IsValidSha256Hex_helper(string? hex, bool expected)
        => Assert.Equal(expected, UpdateIntegrityVerifier.IsValidSha256Hex(hex));
}
