using System;
using System.Collections.Generic;
using System.Linq;
using UltimatePcOptimizer.Core.Backup;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class BackupRetentionPlannerTests
{
    private static BackupEntry Entry(string key, int minutesAgo, string rule = "RULE")
        => new(
            BackupKey: key,
            RuleId: rule,
            PriorValue: "0",
            AppliedValue: "1",
            CapturedAt: new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero).AddMinutes(-minutesAgo),
            SessionId: Guid.Empty);

    [Fact]
    public void Empty_input_produces_empty_plan()
    {
        var p = BackupRetentionPlanner.Plan(Array.Empty<BackupEntry>(), 3);
        Assert.Empty(p.Keep);
        Assert.Empty(p.Prune);
    }

    [Fact]
    public void Keeps_only_the_newest_per_key_when_history_is_one()
    {
        var newest = Entry("A", minutesAgo: 0);
        var mid = Entry("A", minutesAgo: 10);
        var oldest = Entry("A", minutesAgo: 20);

        var p = BackupRetentionPlanner.Plan(new[] { mid, oldest, newest }, keepHistoryPerKey: 1);

        Assert.Single(p.Keep);
        Assert.Equal(newest, p.Keep[0]);
        Assert.Equal(2, p.Prune.Count);
        Assert.DoesNotContain(newest, p.Prune);
    }

    [Fact]
    public void Keeps_the_n_newest_per_key()
    {
        var e0 = Entry("A", 0);
        var e1 = Entry("A", 10);
        var e2 = Entry("A", 20);

        var p = BackupRetentionPlanner.Plan(new[] { e2, e1, e0 }, keepHistoryPerKey: 2);

        Assert.Equal(2, p.Keep.Count);
        Assert.Contains(e0, p.Keep);
        Assert.Contains(e1, p.Keep);
        Assert.Single(p.Prune);
        Assert.Equal(e2, p.Prune[0]);
    }

    [Fact]
    public void Each_key_is_retained_independently()
    {
        var a0 = Entry("A", 0);
        var a1 = Entry("A", 10);
        var a2 = Entry("A", 20);
        var bOnly = Entry("B", 5);

        var p = BackupRetentionPlanner.Plan(new[] { a0, a1, a2, bOnly }, keepHistoryPerKey: 1);

        // newest of A plus the only backup of B are kept; A's two older ones are pruned.
        Assert.Contains(a0, p.Keep);
        Assert.Contains(bOnly, p.Keep);
        Assert.Equal(2, p.Keep.Count);
        Assert.Equal(new[] { a1, a2 }.OrderBy(x => x.CapturedAt), p.Prune.OrderBy(x => x.CapturedAt));
    }

    [Fact]
    public void A_lone_backup_is_never_pruned_even_with_small_history()
    {
        var only = Entry("A", 999);
        var p = BackupRetentionPlanner.Plan(new[] { only }, keepHistoryPerKey: 1);
        Assert.Single(p.Keep);
        Assert.Empty(p.Prune);
    }

    [Fact]
    public void Keep_and_prune_partition_the_input_without_overlap()
    {
        var all = new[]
        {
            Entry("A", 0), Entry("A", 5), Entry("A", 15),
            Entry("B", 1), Entry("B", 30),
            Entry("C", 2),
        };
        var p = BackupRetentionPlanner.Plan(all, keepHistoryPerKey: 1);

        Assert.Equal(all.Length, p.Keep.Count + p.Prune.Count);
        Assert.Empty(p.Keep.Intersect(p.Prune));
        // one newest kept per distinct key => 3 kept.
        Assert.Equal(3, p.Keep.Count);
    }

    [Fact]
    public void Equal_timestamps_use_input_order_as_stable_tiebreak()
    {
        var first = Entry("A", 0, rule: "FIRST");
        var second = Entry("A", 0, rule: "SECOND"); // same CapturedAt
        var p = BackupRetentionPlanner.Plan(new[] { first, second }, keepHistoryPerKey: 1);
        Assert.Single(p.Keep);
        Assert.Equal("FIRST", p.Keep[0].RuleId); // earlier input wins the tie
    }

    [Fact]
    public void History_below_one_throws()
        => Assert.Throws<ArgumentOutOfRangeException>(
            () => BackupRetentionPlanner.Plan(Array.Empty<BackupEntry>(), 0));

    [Fact]
    public void Null_entries_throw()
        => Assert.Throws<ArgumentNullException>(() => BackupRetentionPlanner.Plan(null!, 1));
}
