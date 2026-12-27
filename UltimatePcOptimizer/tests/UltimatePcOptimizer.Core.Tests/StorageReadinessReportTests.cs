using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class StorageReadinessReportTests
{
    private static GameDriveAssessment Nvme() => GameDriveMediaAdvisor.Assess("NVMe");
    private static GameDriveAssessment Hdd() => GameDriveMediaAdvisor.Assess("HDD");
    private static GameDriveAssessment UnknownMedia() => GameDriveMediaAdvisor.Assess(null);

    private static DiskSpaceAdvice Healthy() => DiskSpaceAdvisor.Advise(500, 1000);  // 50 %
    private static DiskSpaceAdvice Low() => DiskSpaceAdvisor.Advise(100, 1000);      // 10 %
    private static DiskSpaceAdvice Critical() => DiskSpaceAdvisor.Advise(20, 1000);  // 2 %

    [Fact]
    public void Ideal_media_and_healthy_space_is_ready_and_anchors_on_media()
    {
        var gd = Nvme();
        var r = StorageReadinessReport.Evaluate(gd, Healthy());
        Assert.Equal(StorageReadinessLevel.Ready, r.Readiness);
        Assert.Equal(gd.Guidance, r.PrimaryStep);
        Assert.Contains("Rien a corriger", r.Summary);
    }

    [Fact]
    public void Critical_space_takes_priority_over_media_upgrade()
    {
        var ds = Critical();
        var r = StorageReadinessReport.Evaluate(Hdd(), ds);
        Assert.Equal(StorageReadinessLevel.ActionNeeded, r.Readiness);
        Assert.Equal(ds.Advice, r.PrimaryStep); // space, not the HDD-upgrade text
        Assert.Contains("liberer de l'espace", r.Summary);
    }

    [Fact]
    public void Hdd_with_healthy_space_suggests_upgrade_and_anchors_on_media()
    {
        var gd = Hdd();
        var r = StorageReadinessReport.Evaluate(gd, Healthy());
        Assert.Equal(StorageReadinessLevel.ActionWouldImprove, r.Readiness);
        Assert.Equal(gd.Guidance, r.PrimaryStep);
        Assert.Contains("support (SSD)", r.Summary);
    }

    [Fact]
    public void Low_space_with_good_media_surfaces_space_step()
    {
        var ds = Low();
        var r = StorageReadinessReport.Evaluate(Nvme(), ds);
        Assert.Equal(StorageReadinessLevel.ActionWouldImprove, r.Readiness);
        Assert.Equal(ds.Advice, r.PrimaryStep);
        Assert.Contains("marge d'espace", r.Summary);
    }

    [Fact]
    public void Unknown_media_but_healthy_space_is_ready_yet_flags_the_gap()
    {
        var r = StorageReadinessReport.Evaluate(UnknownMedia(), Healthy());
        Assert.Equal(StorageReadinessLevel.Ready, r.Readiness);
        Assert.Contains("Support non identifie", r.Summary);
    }

    [Fact]
    public void Null_arguments_throw()
    {
        Assert.Throws<System.ArgumentNullException>(() => StorageReadinessReport.Evaluate(null!, Healthy()));
        Assert.Throws<System.ArgumentNullException>(() => StorageReadinessReport.Evaluate(Nvme(), null!));
    }

    [Fact]
    public void Never_promises_fps_over_primary_step_and_summary()
    {
        var medias = new[] { "NVMe", "SSD", "HDD", null };
        var spaces = new[] { Healthy(), Low(), Critical() };
        foreach (var m in medias)
            foreach (var s in spaces)
            {
                var r = StorageReadinessReport.Evaluate(GameDriveMediaAdvisor.Assess(m), s);
                Assert.False(string.IsNullOrWhiteSpace(r.PrimaryStep));
                Assert.False(string.IsNullOrWhiteSpace(r.Summary));
                Assert.False(FpsClaimDetector.ContainsClaim(r.PrimaryStep), $"PrimaryStep : « {r.PrimaryStep} »");
                Assert.False(FpsClaimDetector.ContainsClaim(r.Summary), $"Summary : « {r.Summary} »");
            }
    }
}
