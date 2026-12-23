using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class SystemIntegrityReportTests
{
    [Fact]
    public void Dism_corrupt_dominates_as_serious()
    {
        var r = SystemIntegrityReport.Combine(ComponentHealthState.Corrupt, SfcScanOutcome.NoViolations);
        Assert.Equal(SystemIntegrityVerdict.SeriousCorruption, r.Verdict);
        Assert.Equal(IntegritySeverity.Serious, r.Severity);
        Assert.Equal(IntegrityAction.DeeperRepairNeeded, r.Action);
    }

    [Fact]
    public void Dism_repairable_recommends_repair()
    {
        var r = SystemIntegrityReport.Combine(ComponentHealthState.Repairable, null);
        Assert.Equal(SystemIntegrityVerdict.RepairRecommended, r.Verdict);
        Assert.Equal(IntegrityAction.RepairWithDism, r.Action);
    }

    [Fact]
    public void Sfc_unrepaired_recommends_repair_even_if_dism_store_healthy()
    {
        var r = SystemIntegrityReport.Combine(ComponentHealthState.Healthy, SfcScanOutcome.SomeUnrepaired);
        Assert.Equal(SystemIntegrityVerdict.RepairRecommended, r.Verdict);
    }

    [Fact]
    public void Sfc_repaired_asks_for_a_recheck()
    {
        var r = SystemIntegrityReport.Combine(null, SfcScanOutcome.RepairedSuccessfully);
        Assert.Equal(SystemIntegrityVerdict.RepairInProgressRecheck, r.Verdict);
        Assert.Equal(IntegrityAction.Recheck, r.Action);
    }

    [Fact]
    public void Inconclusive_tool_result_is_undetermined()
    {
        Assert.Equal(SystemIntegrityVerdict.Undetermined,
            SystemIntegrityReport.Combine(null, SfcScanOutcome.CouldNotPerform).Verdict);
        Assert.Equal(SystemIntegrityVerdict.Undetermined,
            SystemIntegrityReport.Combine(ComponentHealthState.Undetermined, null).Verdict);
        Assert.Equal(SystemIntegrityVerdict.Undetermined,
            SystemIntegrityReport.Combine(null, SfcScanOutcome.Unrecognized).Verdict);
    }

    [Fact]
    public void Healthy_only_with_a_positive_signal()
    {
        Assert.Equal(SystemIntegrityVerdict.Healthy,
            SystemIntegrityReport.Combine(ComponentHealthState.Healthy, null).Verdict);
        Assert.Equal(SystemIntegrityVerdict.Healthy,
            SystemIntegrityReport.Combine(null, SfcScanOutcome.NoViolations).Verdict);
        Assert.Equal(SystemIntegrityVerdict.Healthy,
            SystemIntegrityReport.Combine(ComponentHealthState.NotChecked, SfcScanOutcome.NoViolations).Verdict);
    }

    [Fact]
    public void Nothing_checked_is_undetermined_not_healthy()
    {
        var r = SystemIntegrityReport.Combine(null, null);
        Assert.Equal(SystemIntegrityVerdict.Undetermined, r.Verdict);
        Assert.Equal(IntegrityAction.RunInitialCheck, r.Action);
    }

    [Fact]
    public void Not_checked_dism_alone_is_undetermined()
    {
        var r = SystemIntegrityReport.Combine(ComponentHealthState.NotChecked, null);
        Assert.Equal(SystemIntegrityVerdict.Undetermined, r.Verdict);
    }

    [Theory]
    [InlineData(ComponentHealthState.Corrupt, SfcScanOutcome.SomeUnrepaired)]
    [InlineData(ComponentHealthState.Repairable, SfcScanOutcome.NoViolations)]
    [InlineData(ComponentHealthState.Healthy, SfcScanOutcome.RepairedSuccessfully)]
    [InlineData(null, null)]
    public void Never_promises_fps(ComponentHealthState? dism, SfcScanOutcome? sfc)
    {
        var r = SystemIntegrityReport.Combine(dism, sfc);
        Assert.False(FpsClaimDetector.ContainsClaim(r.Summary), r.Summary);
        Assert.False(string.IsNullOrWhiteSpace(r.Summary));
    }

    [Fact]
    public void Repair_and_serious_verdicts_state_no_auto_execution()
    {
        foreach (var r in new[]
        {
            SystemIntegrityReport.Combine(ComponentHealthState.Corrupt, null),
            SystemIntegrityReport.Combine(ComponentHealthState.Repairable, null),
        })
            Assert.Contains("automatiquement", r.Summary, System.StringComparison.OrdinalIgnoreCase);
    }
}
