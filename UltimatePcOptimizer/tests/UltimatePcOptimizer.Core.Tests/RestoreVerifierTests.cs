using System;
using System.Collections.Generic;
using UltimatePcOptimizer.Core.Backup;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class RestoreVerifierTests
{
    private static BackupEntry Backup(string key, string? prior, string applied)
        => new(key, "RULE", prior, applied, DateTimeOffset.UnixEpoch, Guid.Empty);

    private static RestoreVerification Verify(BackupEntry b, string? current)
        => RestoreVerifier.Verify(new[] { b }, new Dictionary<string, string?> { [b.BackupKey] = current });

    [Fact]
    public void Value_back_to_prior_is_restored()
    {
        var v = Verify(Backup("k", prior: "0", applied: "1"), current: "0");
        Assert.Equal(RestoreOutcome.Restored, v.Checks[0].Outcome);
        Assert.True(v.AllRestored);
        Assert.Equal(1, v.RestoredCount);
    }

    [Fact]
    public void Value_still_applied_is_not_restored()
    {
        var v = Verify(Backup("k", prior: "0", applied: "1"), current: "1");
        Assert.Equal(RestoreOutcome.NotRestored, v.Checks[0].Outcome);
        Assert.False(v.AllRestored);
        Assert.Equal(1, v.NotRestoredCount);
    }

    [Fact]
    public void A_third_party_value_is_unexpected()
    {
        var v = Verify(Backup("k", prior: "0", applied: "1"), current: "7");
        Assert.Equal(RestoreOutcome.Unexpected, v.Checks[0].Outcome);
        Assert.Equal(1, v.UnexpectedCount);
    }

    [Fact]
    public void Unreadable_value_with_a_real_prior_is_unknown()
    {
        var v = Verify(Backup("k", prior: "0", applied: "1"), current: null);
        Assert.Equal(RestoreOutcome.Unknown, v.Checks[0].Outcome);
        Assert.Equal(1, v.UnknownCount);
    }

    [Fact]
    public void Absent_key_with_a_real_prior_is_unknown()
    {
        var v = RestoreVerifier.Verify(
            new[] { Backup("k", prior: "0", applied: "1") },
            new Dictionary<string, string?>()); // key not present at all
        Assert.Equal(RestoreOutcome.Unknown, v.Checks[0].Outcome);
    }

    [Fact]
    public void Prior_absent_and_now_gone_is_restored()
    {
        // The setting did not exist before; restore = delete. Now absent => restored.
        var v = Verify(Backup("k", prior: null, applied: "1"), current: null);
        Assert.Equal(RestoreOutcome.Restored, v.Checks[0].Outcome);
    }

    [Fact]
    public void Prior_absent_but_still_applied_is_not_restored()
    {
        var v = Verify(Backup("k", prior: null, applied: "1"), current: "1");
        Assert.Equal(RestoreOutcome.NotRestored, v.Checks[0].Outcome);
    }

    [Fact]
    public void Prior_absent_but_some_other_value_present_is_unexpected()
    {
        var v = Verify(Backup("k", prior: null, applied: "1"), current: "9");
        Assert.Equal(RestoreOutcome.Unexpected, v.Checks[0].Outcome);
    }

    [Fact]
    public void Mixed_batch_counts_each_outcome()
    {
        var backups = new[]
        {
            Backup("a", "0", "1"),  // -> restored
            Backup("b", "0", "1"),  // -> not restored
            Backup("c", "0", "1"),  // -> unexpected
            Backup("d", "0", "1"),  // -> unknown
        };
        var current = new Dictionary<string, string?>
        {
            ["a"] = "0",
            ["b"] = "1",
            ["c"] = "5",
            ["d"] = null,
        };
        var v = RestoreVerifier.Verify(backups, current);
        Assert.Equal(1, v.RestoredCount);
        Assert.Equal(1, v.NotRestoredCount);
        Assert.Equal(1, v.UnexpectedCount);
        Assert.Equal(1, v.UnknownCount);
        Assert.False(v.AllRestored);
    }

    [Fact]
    public void Empty_batch_is_not_all_restored()
    {
        var v = RestoreVerifier.Verify(Array.Empty<BackupEntry>(), new Dictionary<string, string?>());
        Assert.False(v.AllRestored);
        Assert.Empty(v.Checks);
    }

    [Fact]
    public void Null_arguments_throw()
    {
        Assert.Throws<ArgumentNullException>(() => RestoreVerifier.Verify(null!, new Dictionary<string, string?>()));
        Assert.Throws<ArgumentNullException>(() => RestoreVerifier.Verify(Array.Empty<BackupEntry>(), null!));
    }
}
