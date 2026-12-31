using System;
using System.Collections.Generic;
using UltimatePcOptimizer.Core.Abstractions;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ElevationResultProtocolTests
{
    private static ElevatedBatchResult Result(params ElevatedChangeResult[] results)
        => new(results);

    private static ElevatedChangeResult Ok(string ruleId)
        => new(ruleId, ChangeOutcome.Applied, "fait", "tok-" + ruleId);

    [Fact]
    public void Round_trips_preserving_every_field()
    {
        var original = Result(
            new ElevatedChangeResult("R1", ChangeOutcome.Applied, "ok", "t1"),
            new ElevatedChangeResult("R2", ChangeOutcome.Failed, "boom", null));

        var json = ElevationProtocol.SerializeResult(original);
        var back = ElevationProtocol.DeserializeResult(json);

        Assert.NotNull(back);
        Assert.Equal(original.Schema, back!.Schema);
        Assert.Equal(original.Results.Count, back.Results.Count);
        for (int i = 0; i < original.Results.Count; i++)
        {
            Assert.Equal(original.Results[i].RuleId, back.Results[i].RuleId);
            Assert.Equal(original.Results[i].Outcome, back.Results[i].Outcome);
            Assert.Equal(original.Results[i].Message, back.Results[i].Message);
            Assert.Equal(original.Results[i].BackupToken, back.Results[i].BackupToken);
        }
    }

    [Fact]
    public void Outcomes_are_serialized_as_strings()
    {
        var json = ElevationProtocol.SerializeResult(Result(Ok("R1")));
        Assert.Contains("Applied", json);
        Assert.DoesNotContain("\"Outcome\":0", json);
    }

    [Fact]
    public void Malformed_json_deserializes_to_null_without_throwing()
    {
        Assert.Null(ElevationProtocol.DeserializeResult("{ this is not json"));
    }

    [Fact]
    public void Unknown_outcome_string_deserializes_to_null()
    {
        const string hostile =
            "{\"Schema\":\"upo-elevation/1\",\"Results\":[{\"RuleId\":\"R\",\"Outcome\":\"Pwned\",\"Message\":\"\",\"BackupToken\":null}]}";
        Assert.Null(ElevationProtocol.DeserializeResult(hostile));
    }

    [Fact]
    public void A_well_formed_result_validates()
    {
        var v = ElevationProtocol.ValidateResult(Result(Ok("R1"), Ok("R2")));
        Assert.True(v.IsValid);
        Assert.Empty(v.Problems);
    }

    [Fact]
    public void Wrong_schema_is_rejected()
    {
        var bad = Result(Ok("R1")) with { Schema = "upo-elevation/999" };
        var v = ElevationProtocol.ValidateResult(bad);
        Assert.False(v.IsValid);
        Assert.Contains(v.Problems, p => p.Contains("Schéma"));
    }

    [Fact]
    public void Empty_results_are_rejected()
    {
        var v = ElevationProtocol.ValidateResult(Result());
        Assert.False(v.IsValid);
        Assert.Contains(v.Problems, p => p.Contains("Résultat vide"));
    }

    [Fact]
    public void Blank_rule_id_is_rejected()
    {
        var v = ElevationProtocol.ValidateResult(Result(
            new ElevatedChangeResult("  ", ChangeOutcome.Applied, "m", null)));
        Assert.False(v.IsValid);
        Assert.Contains(v.Problems, p => p.Contains("identifiant de règle manquant"));
    }

    [Fact]
    public void Duplicate_rule_ids_are_flagged_once()
    {
        var v = ElevationProtocol.ValidateResult(Result(Ok("R1"), Ok("R1"), Ok("R1")));
        Assert.False(v.IsValid);
        Assert.Single(v.Problems, p => p.Contains("en double") && p.Contains("R1"));
    }

    [Fact]
    public void Out_of_range_outcome_is_rejected()
    {
        var v = ElevationProtocol.ValidateResult(Result(
            new ElevatedChangeResult("R1", (ChangeOutcome)999, "m", null)));
        Assert.False(v.IsValid);
        Assert.Contains(v.Problems, p => p.Contains("issue inconnue"));
    }

    [Fact]
    public void A_validated_result_feeds_the_reconciler()
    {
        // Le résultat désérialisé + validé alimente ensuite la réconciliation contre la demande.
        var request = new ElevatedBatchRequest(Guid.NewGuid(), new[]
        {
            new ElevatedChangeRequest("R1", ChangeKind.RegistryValue, "HKLM\\A", "1", "bk-R1"),
        });
        var json = ElevationProtocol.SerializeResult(Result(Ok("R1")));
        var result = ElevationProtocol.DeserializeResult(json);

        Assert.NotNull(result);
        Assert.True(ElevationProtocol.ValidateResult(result!).IsValid);

        var reconciliation = ElevatedResultReconciler.Reconcile(request, result!);
        Assert.Equal(1, reconciliation.AppliedCount);
    }

    [Fact]
    public void Null_arguments_throw()
    {
        Assert.Throws<ArgumentNullException>(() => ElevationProtocol.SerializeResult(null!));
        Assert.Throws<ArgumentNullException>(() => ElevationProtocol.DeserializeResult(null!));
        Assert.Throws<ArgumentNullException>(() => ElevationProtocol.ValidateResult(null!));
    }
}
