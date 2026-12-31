using System;
using System.Collections.Generic;
using System.Linq;
using UltimatePcOptimizer.Core.Abstractions;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ElevationProtocolTests
{
    private static Recommendation Elevated(string ruleId, string target) => new()
    {
        RuleId = ruleId, Title = "t", Explanation = "e", ExpectedEffect = "f",
        RollbackPlan = "revert", RequiresElevation = true,
        Change = new PlannedChange
        {
            Kind = ChangeKind.RegistryValue, Target = target, DesiredValue = "1", BackupKey = "bk-" + ruleId
        }
    };

    private static Recommendation Guided(string ruleId) => new()
    {
        RuleId = ruleId, Title = "t", Explanation = "e", ExpectedEffect = "f",
        RollbackPlan = "revert", RequiresElevation = true // guidée mais sans Change
    };

    private static Recommendation NonElevated(string ruleId) => new()
    {
        RuleId = ruleId, Title = "t", Explanation = "e", ExpectedEffect = "f",
        RollbackPlan = "revert", RequiresElevation = false,
        Change = new PlannedChange
        {
            Kind = ChangeKind.RegistryValue, Target = @"HKCU\x", DesiredValue = "1", BackupKey = "bk"
        }
    };

    [Fact]
    public void Builder_keeps_only_elevated_automatic_changes_in_order()
    {
        var sid = Guid.NewGuid();
        var recs = new[]
        {
            Guided("G1"),
            Elevated("R1", @"HKLM\A"),
            NonElevated("N1"),
            Elevated("R2", @"HKLM\B")
        };

        var batch = ElevatedBatchRequestBuilder.FromRecommendations(recs, sid);

        Assert.Equal(sid, batch.SessionId);
        Assert.Equal(new[] { "R1", "R2" }, batch.Operations.Select(o => o.RuleId));
        Assert.Equal(@"HKLM\A", batch.Operations[0].Target);
        Assert.Equal("bk-R1", batch.Operations[0].BackupKey);
    }

    [Fact]
    public void Builder_null_throws()
        => Assert.Throws<ArgumentNullException>(
            () => ElevatedBatchRequestBuilder.FromRecommendations(null!, Guid.NewGuid()));

    [Fact]
    public void Serialize_roundtrips_the_batch()
    {
        var sid = Guid.NewGuid();
        var batch = ElevatedBatchRequestBuilder.FromRecommendations(
            new[] { Elevated("R1", @"HKLM\A"), Elevated("R2", @"HKLM\B") }, sid);

        var json = ElevationProtocol.Serialize(batch);
        var back = ElevationProtocol.Deserialize(json);

        Assert.NotNull(back);
        Assert.Equal(sid, back!.SessionId);
        Assert.Equal(ElevatedBatchRequest.CurrentSchema, back.Schema);
        Assert.Equal(batch.Operations.Count, back.Operations.Count);
        for (int i = 0; i < batch.Operations.Count; i++)
            Assert.Equal(batch.Operations[i], back.Operations[i]); // égalité de valeur (record)
    }

    [Fact]
    public void Serialize_writes_change_kind_as_string()
    {
        var batch = ElevatedBatchRequestBuilder.FromRecommendations(
            new[] { Elevated("R1", @"HKLM\A") }, Guid.NewGuid());

        var json = ElevationProtocol.Serialize(batch);

        Assert.Contains("RegistryValue", json);
        Assert.DoesNotContain("\"Kind\":0", json); // pas l'entier de l'enum
    }

    [Fact]
    public void Validate_accepts_a_well_formed_batch()
    {
        var batch = ElevatedBatchRequestBuilder.FromRecommendations(
            new[] { Elevated("R1", @"HKLM\A") }, Guid.NewGuid());

        var v = ElevationProtocol.Validate(batch);

        Assert.True(v.IsValid);
        Assert.Empty(v.Problems);
    }

    [Fact]
    public void Validate_rejects_empty_batch()
    {
        var batch = ElevatedBatchRequestBuilder.FromRecommendations(
            Array.Empty<Recommendation>(), Guid.NewGuid());

        var v = ElevationProtocol.Validate(batch);

        Assert.False(v.IsValid);
        Assert.Contains(v.Problems, p => p.Contains("Lot vide"));
    }

    [Fact]
    public void Validate_rejects_unknown_schema()
    {
        var batch = new ElevatedBatchRequest(Guid.NewGuid(),
            new[] { new ElevatedChangeRequest("R1", ChangeKind.RegistryValue, @"HKLM\A", "1", "bk") })
        { Schema = "autre-schema/9" };

        var v = ElevationProtocol.Validate(batch);

        Assert.False(v.IsValid);
        Assert.Contains(v.Problems, p => p.Contains("Schéma inattendu"));
    }

    [Fact]
    public void Validate_flags_missing_backup_key_and_target()
    {
        var batch = new ElevatedBatchRequest(Guid.NewGuid(), new[]
        {
            new ElevatedChangeRequest("R1", ChangeKind.RegistryValue, "", "1", ""),
        });

        var v = ElevationProtocol.Validate(batch);

        Assert.False(v.IsValid);
        Assert.Contains(v.Problems, p => p.Contains("cible manquante"));
        Assert.Contains(v.Problems, p => p.Contains("clé de sauvegarde manquante"));
    }

    [Fact]
    public void Serialize_null_throws()
        => Assert.Throws<ArgumentNullException>(() => ElevationProtocol.Serialize(null!));

    [Fact]
    public void Deserialize_null_throws()
        => Assert.Throws<ArgumentNullException>(() => ElevationProtocol.Deserialize(null!));
}
