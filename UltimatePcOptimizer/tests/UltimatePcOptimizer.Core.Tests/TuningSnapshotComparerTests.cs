using System;
using System.Collections.Generic;
using System.Linq;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class TuningSnapshotComparerTests
{
    private static TuningSnapshot Snap(params (string key, string? value)[] pairs)
    {
        var d = new Dictionary<string, string?>();
        foreach (var (k, v) in pairs) d[k] = v;
        return new TuningSnapshot(d);
    }

    [Fact]
    public void Identical_snapshots_have_no_changes()
    {
        var s = Snap((TuningKeys.GameMode, "1"), (TuningKeys.Hags, "2"));
        var c = TuningSnapshotComparer.Compare(s, s);
        Assert.False(c.HasChanges);
        Assert.Empty(c.Changes);
        Assert.Equal(2, c.UnchangedCount);
    }

    [Fact]
    public void A_modified_value_is_reported_with_before_and_after()
    {
        var before = Snap((TuningKeys.GameMode, "0"));
        var after = Snap((TuningKeys.GameMode, "1"));
        var c = TuningSnapshotComparer.Compare(before, after);

        var ch = Assert.Single(c.Changes);
        Assert.Equal(TuningKeys.GameMode, ch.Key);
        Assert.Equal("0", ch.Before);
        Assert.Equal("1", ch.After);
        Assert.Equal(TuningChangeKind.Modified, ch.Kind);
        Assert.Equal(0, c.UnchangedCount);
    }

    [Fact]
    public void A_newly_readable_key_appears()
    {
        var before = Snap((TuningKeys.GameMode, null));
        var after = Snap((TuningKeys.GameMode, "1"));
        var ch = Assert.Single(TuningSnapshotComparer.Compare(before, after).Changes);
        Assert.Equal(TuningChangeKind.Appeared, ch.Kind);
        Assert.Null(ch.Before);
        Assert.Equal("1", ch.After);
    }

    [Fact]
    public void A_key_only_in_after_appears()
    {
        var before = Snap();
        var after = Snap((TuningKeys.Hags, "2"));
        var ch = Assert.Single(TuningSnapshotComparer.Compare(before, after).Changes);
        Assert.Equal(TuningKeys.Hags, ch.Key);
        Assert.Equal(TuningChangeKind.Appeared, ch.Kind);
    }

    [Fact]
    public void A_no_longer_readable_key_disappears()
    {
        var before = Snap((TuningKeys.VisualFx, "2"));
        var after = Snap((TuningKeys.VisualFx, null));
        var ch = Assert.Single(TuningSnapshotComparer.Compare(before, after).Changes);
        Assert.Equal(TuningChangeKind.Disappeared, ch.Kind);
        Assert.Equal("2", ch.Before);
        Assert.Null(ch.After);
    }

    [Fact]
    public void Both_null_counts_as_unchanged()
    {
        var before = Snap((TuningKeys.GameMode, null));
        var after = Snap((TuningKeys.GameMode, null));
        var c = TuningSnapshotComparer.Compare(before, after);
        Assert.False(c.HasChanges);
        Assert.Equal(1, c.UnchangedCount);
    }

    [Fact]
    public void Changes_are_ordered_by_key_and_mixed_kinds_are_separated()
    {
        var before = Snap(
            (TuningKeys.GameMode, "0"),     // win.game_mode -> modified
            (TuningKeys.Hags, "2"),         // win.hags -> unchanged
            (TuningKeys.VisualFx, "2"));    // win.visualfx -> disappeared
        var after = Snap(
            (TuningKeys.GameMode, "1"),
            (TuningKeys.Hags, "2"),
            (TuningKeys.VisualFx, null),
            (TuningKeys.GameDvr, "0"));     // win.game_dvr -> appeared

        var c = TuningSnapshotComparer.Compare(before, after);

        Assert.True(c.HasChanges);
        Assert.Equal(1, c.UnchangedCount); // only Hags
        // ordered by ordinal key: win.game_dvr, win.game_mode, win.visualfx
        var keys = c.Changes.Select(x => x.Key).ToArray();
        Assert.Equal(new[] { TuningKeys.GameDvr, TuningKeys.GameMode, TuningKeys.VisualFx }, keys);

        Assert.Equal(TuningChangeKind.Appeared, c.Changes[0].Kind);    // GameDvr
        Assert.Equal(TuningChangeKind.Modified, c.Changes[1].Kind);   // GameMode
        Assert.Equal(TuningChangeKind.Disappeared, c.Changes[2].Kind); // VisualFx
    }

    [Fact]
    public void Null_arguments_throw()
    {
        var s = TuningSnapshot.Empty;
        Assert.Throws<ArgumentNullException>(() => TuningSnapshotComparer.Compare(null!, s));
        Assert.Throws<ArgumentNullException>(() => TuningSnapshotComparer.Compare(s, null!));
    }
}
