using System;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class CleanupBenefitProjectorTests
{
    // total 500 Gio : critique < 25 Gio (5 %) ou < 10 Gio ; bas < 75 Gio (15 %) ou < 25 Gio ; sinon confortable.

    [Fact]
    public void Cleanup_that_reaches_comfort_is_worth_doing()
    {
        var p = CleanupBenefitProjector.Project(freeGiB: 5, totalGiB: 500, reclaimableGiB: 80);
        Assert.Equal(DiskSpaceVerdict.Critical, p.Before);
        Assert.Equal(DiskSpaceVerdict.Healthy, p.After);
        Assert.Equal(CleanupBenefit.CrossesToSafe, p.Benefit);
        Assert.Equal(85, p.FreeAfterGiB);
    }

    [Fact]
    public void Cleanup_that_only_improves_the_verdict_says_so()
    {
        var p = CleanupBenefitProjector.Project(freeGiB: 5, totalGiB: 500, reclaimableGiB: 40);
        Assert.Equal(DiskSpaceVerdict.Critical, p.Before);
        Assert.Equal(DiskSpaceVerdict.Low, p.After);
        Assert.Equal(CleanupBenefit.ImprovesVerdict, p.Benefit);
        Assert.Contains("déplacement de jeux", p.Summary);
    }

    [Fact]
    public void Cleanup_that_changes_nothing_is_marginal_and_honest()
    {
        var p = CleanupBenefitProjector.Project(freeGiB: 5, totalGiB: 500, reclaimableGiB: 3);
        Assert.Equal(DiskSpaceVerdict.Critical, p.After);
        Assert.Equal(CleanupBenefit.MarginalOnly, p.Benefit);
        Assert.Contains("insuffisant", p.Summary);
    }

    [Fact]
    public void Already_healthy_disk_needs_no_cleanup()
    {
        var p = CleanupBenefitProjector.Project(freeGiB: 100, totalGiB: 500, reclaimableGiB: 10);
        Assert.Equal(CleanupBenefit.AlreadyHealthy, p.Benefit);
        Assert.Contains("déjà confortable", p.Summary);
    }

    [Fact]
    public void Low_to_healthy_crosses_to_safe()
    {
        var p = CleanupBenefitProjector.Project(freeGiB: 50, totalGiB: 500, reclaimableGiB: 40);
        Assert.Equal(DiskSpaceVerdict.Low, p.Before);
        Assert.Equal(DiskSpaceVerdict.Healthy, p.After);
        Assert.Equal(CleanupBenefit.CrossesToSafe, p.Benefit);
    }

    [Fact]
    public void Zero_reclaim_on_a_critical_disk_is_marginal()
    {
        var p = CleanupBenefitProjector.Project(freeGiB: 5, totalGiB: 500, reclaimableGiB: 0);
        Assert.Equal(CleanupBenefit.MarginalOnly, p.Benefit);
    }

    [Fact]
    public void Free_after_is_clamped_to_total_capacity()
    {
        var p = CleanupBenefitProjector.Project(freeGiB: 495, totalGiB: 500, reclaimableGiB: 100);
        Assert.Equal(500, p.FreeAfterGiB);
    }

    [Theory]
    [InlineData(5, 500, 80)]
    [InlineData(5, 500, 40)]
    [InlineData(5, 500, 3)]
    [InlineData(100, 500, 10)]
    public void Never_promises_fps(double free, double total, double reclaim)
    {
        var p = CleanupBenefitProjector.Project(free, total, reclaim);
        Assert.False(FpsClaimDetector.ContainsClaim(p.Summary), p.Summary);
        Assert.False(string.IsNullOrWhiteSpace(p.Summary));
    }

    [Fact]
    public void Negative_reclaim_throws()
        => Assert.Throws<ArgumentOutOfRangeException>(() => CleanupBenefitProjector.Project(50, 500, -1));

    [Fact]
    public void Invalid_total_propagates_from_the_advisor()
        => Assert.Throws<ArgumentOutOfRangeException>(() => CleanupBenefitProjector.Project(5, 0, 10));
}
