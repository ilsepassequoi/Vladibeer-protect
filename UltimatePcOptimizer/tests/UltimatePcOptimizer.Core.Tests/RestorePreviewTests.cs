using System;
using System.Collections.Generic;
using UltimatePcOptimizer.Core.Backup;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class RestorePreviewTests
{
    private static readonly DateTimeOffset At = DateTimeOffset.UnixEpoch;

    private static RestoreOperation Set(string key, string value) =>
        new(key, RestoreOperationKind.SetValue, value, "RULE." + key, At);

    private static RestoreOperation Del(string key) =>
        new(key, RestoreOperationKind.DeleteValue, null, "RULE." + key, At);

    private static RestorePlan Plan(params RestoreOperation[] ops) =>
        new(ops, ops.Length, 0);

    private static Dictionary<string, string?> Current(params (string, string?)[] kv)
    {
        var d = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var (k, v) in kv) d[k] = v;
        return d;
    }

    [Fact]
    public void Set_with_different_current_will_set()
    {
        var s = RestorePreview.Build(Plan(Set("A", "1")), Current(("A", "0")));
        Assert.Equal(RestorePreviewEffect.WillSet, s.Items[0].Effect);
        Assert.Equal(1, s.WillChangeCount);
        Assert.True(s.AnyChange);
        Assert.Equal("0", s.Items[0].CurrentValue);
        Assert.Equal("1", s.Items[0].TargetValue);
    }

    [Fact]
    public void Set_with_matching_current_is_a_no_op()
    {
        var s = RestorePreview.Build(Plan(Set("A", "1")), Current(("A", "1")));
        Assert.Equal(RestorePreviewEffect.AlreadyAtOriginal, s.Items[0].Effect);
        Assert.Equal(1, s.NoOpCount);
        Assert.False(s.AnyChange);
    }

    [Fact]
    public void Set_with_missing_key_is_unknown()
    {
        var s = RestorePreview.Build(Plan(Set("A", "1")), Current());
        Assert.Equal(RestorePreviewEffect.CurrentUnknown, s.Items[0].Effect);
        Assert.Equal(1, s.UnknownCount);
        Assert.Null(s.Items[0].CurrentValue);
    }

    [Fact]
    public void Set_with_unreadable_current_is_unknown()
    {
        var s = RestorePreview.Build(Plan(Set("A", "1")), Current(("A", null)));
        Assert.Equal(RestorePreviewEffect.CurrentUnknown, s.Items[0].Effect);
        Assert.Equal(1, s.UnknownCount);
    }

    [Fact]
    public void Delete_with_existing_value_will_delete()
    {
        var s = RestorePreview.Build(Plan(Del("A")), Current(("A", "something")));
        Assert.Equal(RestorePreviewEffect.WillDelete, s.Items[0].Effect);
        Assert.Equal(1, s.WillChangeCount);
    }

    [Fact]
    public void Delete_with_missing_key_is_unknown()
    {
        var s = RestorePreview.Build(Plan(Del("A")), Current());
        Assert.Equal(RestorePreviewEffect.CurrentUnknown, s.Items[0].Effect);
        Assert.Equal(1, s.UnknownCount);
    }

    [Fact]
    public void Counts_always_sum_to_item_count()
    {
        var s = RestorePreview.Build(
            Plan(Set("A", "1"), Set("B", "1"), Del("C"), Set("D", "x")),
            Current(("A", "0"), ("B", "1"), ("C", "live")));  // D missing
        Assert.Equal(4, s.Items.Count);
        Assert.Equal(s.Items.Count, s.WillChangeCount + s.NoOpCount + s.UnknownCount);
        Assert.Equal(2, s.WillChangeCount); // A set + C delete
        Assert.Equal(1, s.NoOpCount);       // B
        Assert.Equal(1, s.UnknownCount);    // D
    }

    [Fact]
    public void Items_preserve_plan_order()
    {
        var s = RestorePreview.Build(Plan(Set("A", "1"), Set("B", "2")), Current(("A", "0"), ("B", "0")));
        Assert.Equal("A", s.Items[0].BackupKey);
        Assert.Equal("B", s.Items[1].BackupKey);
        Assert.Equal("RULE.A", s.Items[0].OriginRuleId);
    }

    [Fact]
    public void Empty_plan_yields_empty_preview()
    {
        var s = RestorePreview.Build(Plan(), Current());
        Assert.Empty(s.Items);
        Assert.False(s.AnyChange);
        Assert.Equal(0, s.WillChangeCount + s.NoOpCount + s.UnknownCount);
    }

    [Fact]
    public void Null_arguments_throw()
    {
        Assert.Throws<ArgumentNullException>(() => RestorePreview.Build(null!, Current()));
        Assert.Throws<ArgumentNullException>(() => RestorePreview.Build(Plan(), null!));
    }
}
