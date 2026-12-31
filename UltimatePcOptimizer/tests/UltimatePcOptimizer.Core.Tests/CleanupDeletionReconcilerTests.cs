using System;
using System.Collections.Generic;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class CleanupDeletionReconcilerTests
{
    private const long MiB = 1024L * 1024;

    private static CleanupDeletionPlan PlanOf(params long[] sizesBytes)
    {
        var items = new List<CleanupItem>();
        foreach (var s in sizesBytes)
            items.Add(new CleanupItem(CleanupCategory.UserTemp, "tmp", s, false, null));
        // Chemin de confirmation réel : construit le plan confirmé à partir d'un scan non exclu.
        return CleanupConfirmation.BuildPlan(new CleanupScan(items), confirmed: true);
    }

    [Fact]
    public void All_deleted_frees_the_planned_bytes()
    {
        var plan = PlanOf(100 * MiB, 200 * MiB, 300 * MiB);
        var outcomes = new[]
        {
            CleanupItemOutcome.Deleted, CleanupItemOutcome.Deleted, CleanupItemOutcome.Deleted
        };

        var report = CleanupDeletionReconciler.Reconcile(plan, outcomes);

        Assert.Equal(3, report.DeletedCount);
        Assert.Equal(plan.BytesToFree, report.BytesFreed);
        Assert.True(report.AllDeleted);
        Assert.False(report.CountMismatch);
    }

    [Fact]
    public void A_failure_is_not_counted_as_freed_space()
    {
        var plan = PlanOf(100 * MiB, 200 * MiB, 300 * MiB);
        var outcomes = new[]
        {
            CleanupItemOutcome.Deleted, CleanupItemOutcome.Failed, CleanupItemOutcome.Deleted
        };

        var report = CleanupDeletionReconciler.Reconcile(plan, outcomes);

        Assert.Equal(2, report.DeletedCount);
        Assert.Equal(1, report.FailedCount);
        Assert.Equal(400 * MiB, report.BytesFreed);          // 100 + 300, pas le 200 en échec
        Assert.True(report.BytesFreed < report.BytesPlanned);
        Assert.False(report.AllDeleted);
    }

    [Fact]
    public void Skipped_items_are_counted_and_not_freed()
    {
        var plan = PlanOf(100 * MiB, 200 * MiB);
        var outcomes = new[] { CleanupItemOutcome.Deleted, CleanupItemOutcome.Skipped };

        var report = CleanupDeletionReconciler.Reconcile(plan, outcomes);

        Assert.Equal(1, report.SkippedCount);
        Assert.Equal(100 * MiB, report.BytesFreed);
        Assert.False(report.AllDeleted);
    }

    [Fact]
    public void Count_mismatch_is_flagged_and_only_paired_items_count()
    {
        var plan = PlanOf(100 * MiB, 200 * MiB, 300 * MiB);
        var outcomes = new[] { CleanupItemOutcome.Deleted }; // trop peu d'issues

        var report = CleanupDeletionReconciler.Reconcile(plan, outcomes);

        Assert.True(report.CountMismatch);
        Assert.Equal(1, report.DeletedCount);
        Assert.Equal(100 * MiB, report.BytesFreed);
        Assert.False(report.AllDeleted);
        Assert.Contains("Rapport incomplet", report.Summary);
    }

    [Fact]
    public void Unconfirmed_plan_with_no_outcomes_reports_nothing_freed()
    {
        var blocked = CleanupConfirmation.BuildPlan(CleanupScan.Empty, confirmed: false);
        var report = CleanupDeletionReconciler.Reconcile(blocked, Array.Empty<CleanupItemOutcome>());

        Assert.Equal(0, report.DeletedCount);
        Assert.Equal(0, report.BytesFreed);
        Assert.False(report.CountMismatch);
        Assert.False(report.AllDeleted);
    }

    [Fact]
    public void Null_arguments_throw()
    {
        var plan = PlanOf(100 * MiB);
        Assert.Throws<ArgumentNullException>(() => CleanupDeletionReconciler.Reconcile(null!, Array.Empty<CleanupItemOutcome>()));
        Assert.Throws<ArgumentNullException>(() => CleanupDeletionReconciler.Reconcile(plan, null!));
    }
}
