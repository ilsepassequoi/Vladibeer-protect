using System;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class UpdatePlannerEligibilityTests
{
    private const string GoodSha = "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";

    private static ReleaseManifest Manifest(string latest = "1.4.0", string min = "1.2.0") =>
        new(AppVersion.Parse(latest), AppVersion.Parse(min),
            "https://downloads.example.com/pkg.msix", GoodSha);

    [Fact]
    public void Eligible_machine_keeps_the_offer()
    {
        var plan = UpdatePlanner.Plan(
            AppVersion.Parse("1.3.0"), Manifest(),
            new MachineTarget(CpuArch.X64, 26100), new PackageRequirements(CpuArch.X64, 22000));

        Assert.Equal(UpdatePlanAction.OfferOptional, plan.Action);
        Assert.True(plan.ShouldProceed);
    }

    [Fact]
    public void Incompatible_architecture_blocks_even_a_newer_version()
    {
        var plan = UpdatePlanner.Plan(
            AppVersion.Parse("1.3.0"), Manifest(),
            new MachineTarget(CpuArch.X64, 26100), new PackageRequirements(CpuArch.Arm64, 0));

        Assert.Equal(UpdatePlanAction.BlockedIncompatible, plan.Action);
        Assert.False(plan.ShouldProceed);
        Assert.Contains("non proposée", plan.Summary);
    }

    [Fact]
    public void Incompatible_blocks_even_a_mandatory_update()
    {
        var plan = UpdatePlanner.Plan(
            AppVersion.Parse("1.0.0"), Manifest(latest: "1.4.0", min: "1.2.0"),
            new MachineTarget(CpuArch.X86, 19045), new PackageRequirements(CpuArch.X64, 0));

        Assert.Equal(UpdatePlanAction.BlockedIncompatible, plan.Action);
        Assert.False(plan.IsMandatory);
    }

    [Fact]
    public void Too_old_os_build_blocks()
    {
        var plan = UpdatePlanner.Plan(
            AppVersion.Parse("1.3.0"), Manifest(),
            new MachineTarget(CpuArch.X64, 19045), new PackageRequirements(CpuArch.X64, 26100));

        Assert.Equal(UpdatePlanAction.BlockedIncompatible, plan.Action);
    }

    [Fact]
    public void Emulated_but_eligible_still_offers_with_a_note()
    {
        var plan = UpdatePlanner.Plan(
            AppVersion.Parse("1.3.0"), Manifest(),
            new MachineTarget(CpuArch.Arm64, 26100), new PackageRequirements(CpuArch.X64, 0));

        Assert.Equal(UpdatePlanAction.OfferOptional, plan.Action);
        Assert.Contains("émulation", plan.Summary);
    }

    [Fact]
    public void Eligibility_is_not_consulted_when_already_up_to_date()
    {
        // Version installée >= dernière : aucune mise à jour, même avec une machine incompatible.
        var plan = UpdatePlanner.Plan(
            AppVersion.Parse("1.4.0"), Manifest(latest: "1.4.0"),
            new MachineTarget(CpuArch.X64, 1), new PackageRequirements(CpuArch.Arm64, 999999));

        Assert.Equal(UpdatePlanAction.None, plan.Action);
    }

    [Fact]
    public void Invalid_manifest_still_blocks_before_eligibility()
    {
        var bad = new ReleaseManifest(AppVersion.Parse("1.4.0"), AppVersion.Parse("1.2.0"),
            "http://insecure.example.com/pkg.msix", GoodSha); // HTTP -> invalide
        var plan = UpdatePlanner.Plan(
            AppVersion.Parse("1.3.0"), bad,
            new MachineTarget(CpuArch.X64, 26100), new PackageRequirements(CpuArch.X64, 0));

        Assert.Equal(UpdatePlanAction.BlockedInvalidManifest, plan.Action);
    }

    [Fact]
    public void Null_machine_or_requirements_throw()
    {
        Assert.Throws<ArgumentNullException>(() => UpdatePlanner.Plan(
            AppVersion.Parse("1.3.0"), Manifest(), null!, new PackageRequirements(CpuArch.X64, 0)));
        Assert.Throws<ArgumentNullException>(() => UpdatePlanner.Plan(
            AppVersion.Parse("1.3.0"), Manifest(), new MachineTarget(CpuArch.X64, 1), null!));
    }
}
