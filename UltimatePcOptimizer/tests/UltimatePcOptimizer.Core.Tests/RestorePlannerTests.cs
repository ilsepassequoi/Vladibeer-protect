using System;
using System.Collections.Generic;
using System.Linq;
using UltimatePcOptimizer.Core.Backup;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class RestorePlannerTests
{
    private static readonly DateTimeOffset T0 = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private static BackupEntry Entry(string key, string? prior, string applied, int minutes, string rule = "R")
        => new(key, rule, prior, applied, T0.AddMinutes(minutes), Guid.Empty);

    [Fact]
    public void Single_backup_restores_its_prior_value()
    {
        var plan = RestorePlanner.Plan(new[] { Entry("HKCU\\A", "0", "1", 0) });
        var op = Assert.Single(plan.Operations);
        Assert.Equal(RestoreOperationKind.SetValue, op.Kind);
        Assert.Equal("0", op.ValueToRestore);
        Assert.Equal(0, plan.SupersededEntriesIgnored);
    }

    [Fact]
    public void Null_prior_value_restores_as_a_delete()
    {
        var plan = RestorePlanner.Plan(new[] { Entry("HKCU\\New", null, "1", 0) });
        var op = Assert.Single(plan.Operations);
        Assert.Equal(RestoreOperationKind.DeleteValue, op.Kind);
        Assert.Null(op.ValueToRestore);
    }

    [Fact]
    public void Multiple_captures_of_one_key_restore_the_earliest_original()
    {
        // Origine = "0" (capturée en premier). Les réapplications suivantes sont ignorées.
        var plan = RestorePlanner.Plan(new[]
        {
            Entry("HKCU\\A", "1", "2", 20),   // plus récente (intermédiaire)
            Entry("HKCU\\A", "0", "1", 0),    // la plus ancienne = vraie origine
            Entry("HKCU\\A", "2", "3", 40),
        });

        var op = Assert.Single(plan.Operations);
        Assert.Equal("0", op.ValueToRestore);
        Assert.Equal(T0, op.OriginalCapturedAt);
        Assert.Equal(1, plan.DistinctKeys);
        Assert.Equal(2, plan.SupersededEntriesIgnored);
    }

    [Fact]
    public void Distinct_keys_give_one_operation_each_sorted_by_key()
    {
        var plan = RestorePlanner.Plan(new[]
        {
            Entry("HKCU\\Z", "z0", "z1", 0),
            Entry("HKCU\\A", "a0", "a1", 0),
            Entry("HKCU\\M", "m0", "m1", 0),
        });

        Assert.Equal(new[] { "HKCU\\A", "HKCU\\M", "HKCU\\Z" },
            plan.Operations.Select(o => o.BackupKey).ToArray());
        Assert.Equal(3, plan.DistinctKeys);
        Assert.Equal(0, plan.SupersededEntriesIgnored);
    }

    [Fact]
    public void Empty_input_gives_an_empty_plan()
    {
        var plan = RestorePlanner.Plan(Array.Empty<BackupEntry>());
        Assert.Empty(plan.Operations);
        Assert.Equal(0, plan.DistinctKeys);
        Assert.Equal(0, plan.SupersededEntriesIgnored);
    }

    [Fact]
    public void Null_input_throws()
        => Assert.Throws<ArgumentNullException>(() => RestorePlanner.Plan(null!));

    [Fact]
    public void Equal_timestamps_break_ties_deterministically()
    {
        // Même clé, même instant : l'ordre (RuleId puis AppliedValue) doit être stable quelle que soit l'entrée.
        var a = Entry("HKCU\\A", "p_a", "v1", 0, rule: "A");
        var b = Entry("HKCU\\A", "p_b", "v2", 0, rule: "B");

        var plan1 = RestorePlanner.Plan(new[] { a, b });
        var plan2 = RestorePlanner.Plan(new[] { b, a });

        Assert.Equal(plan1.Operations[0].ValueToRestore, plan2.Operations[0].ValueToRestore);
        Assert.Equal("p_a", plan1.Operations[0].ValueToRestore); // RuleId "A" < "B"
    }

    [Fact]
    public void Composes_with_game_scope_to_restore_one_game()
    {
        // Sélection par jeu (fiche 69) puis plan de restauration (fiches 99/101).
        var entries = new[]
        {
            Entry("HKCU\\Fort", "f0", "f1", 0, rule: "GAME.PROFILE.FSO.fortnite"),
            Entry("HKCU\\Fort", "fx", "f2", 30, rule: "GAME.PROFILE.FSO.fortnite"),
            Entry("HKCU\\Other", "o0", "o1", 0, rule: "GAME.PROFILE.FSO.valorant"),
        };

        var forFortnite = GameProfileScope.BackupsForGame(entries, "fortnite");
        var plan = RestorePlanner.Plan(forFortnite);

        var op = Assert.Single(plan.Operations);
        Assert.Equal("HKCU\\Fort", op.BackupKey);
        Assert.Equal("f0", op.ValueToRestore);      // origine, pas l'intermédiaire "fx"
        Assert.Equal(1, plan.SupersededEntriesIgnored);
    }
}
