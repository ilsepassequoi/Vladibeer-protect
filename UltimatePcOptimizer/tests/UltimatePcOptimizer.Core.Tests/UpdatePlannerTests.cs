using System;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class UpdatePlannerTests
{
    private const string GoodSha = "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";

    private static ReleaseManifest Manifest(
        string latest = "1.4.0", string min = "1.2.0",
        string url = "https://downloads.example.com/pkg.msix", string sha = GoodSha) =>
        new(AppVersion.Parse(latest), AppVersion.Parse(min), url, sha);

    [Fact]
    public void Newer_version_with_valid_manifest_is_offered()
    {
        var plan = UpdatePlanner.Plan(AppVersion.Parse("1.3.0"), Manifest());
        Assert.Equal(UpdatePlanAction.OfferOptional, plan.Action);
        Assert.True(plan.ShouldProceed);
        Assert.False(plan.IsMandatory);
    }

    [Fact]
    public void Below_minimum_is_mandatory()
    {
        var plan = UpdatePlanner.Plan(AppVersion.Parse("1.0.0"), Manifest(latest: "1.4.0", min: "1.2.0"));
        Assert.Equal(UpdatePlanAction.RequireUpdate, plan.Action);
        Assert.True(plan.IsMandatory);
        Assert.True(plan.ShouldProceed);
    }

    [Fact]
    public void Up_to_date_proposes_nothing()
    {
        var plan = UpdatePlanner.Plan(AppVersion.Parse("1.4.0"), Manifest(latest: "1.4.0"));
        Assert.Equal(UpdatePlanAction.None, plan.Action);
        Assert.False(plan.ShouldProceed);
    }

    [Fact]
    public void Ahead_of_latest_proposes_nothing()
    {
        var plan = UpdatePlanner.Plan(AppVersion.Parse("2.0.0"), Manifest(latest: "1.4.0"));
        Assert.Equal(UpdatePlanAction.None, plan.Action);
    }

    [Fact]
    public void Invalid_manifest_blocks_even_when_a_newer_version_exists()
    {
        // Newer version available (1.3.0 -> 1.4.0) but the SHA-256 is malformed: must not be offered.
        var plan = UpdatePlanner.Plan(AppVersion.Parse("1.3.0"), Manifest(sha: "deadbeef"));
        Assert.Equal(UpdatePlanAction.BlockedInvalidManifest, plan.Action);
        Assert.False(plan.ShouldProceed);
        Assert.False(plan.ManifestValidation.IsValid);
    }

    [Fact]
    public void Insecure_http_url_blocks_the_update()
    {
        var plan = UpdatePlanner.Plan(AppVersion.Parse("1.3.0"), Manifest(url: "http://downloads.example.com/pkg.msix"));
        Assert.Equal(UpdatePlanAction.BlockedInvalidManifest, plan.Action);
    }

    [Fact]
    public void Decision_is_exposed_for_information()
    {
        var plan = UpdatePlanner.Plan(AppVersion.Parse("1.3.0"), Manifest());
        Assert.Equal(UpdateStatus.UpdateAvailable, plan.Decision.Status);
        Assert.False(string.IsNullOrWhiteSpace(plan.Summary));
    }

    [Fact]
    public void Offered_summary_mentions_the_remaining_verification_steps()
    {
        var plan = UpdatePlanner.Plan(AppVersion.Parse("1.3.0"), Manifest());
        Assert.Contains("intégrité SHA-256", plan.Summary);
        Assert.Contains("signature", plan.Summary);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Null_arguments_throw(bool nullCurrent)
    {
        if (nullCurrent)
            Assert.Throws<ArgumentNullException>(() => UpdatePlanner.Plan(null!, Manifest()));
        else
            Assert.Throws<ArgumentNullException>(() => UpdatePlanner.Plan(AppVersion.Parse("1.0.0"), null!));
    }
}
