using UltimatePcOptimizer.Core.Abstractions;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Rapprochement d'une opération demandée avec ce que l'assistant élevé en a rapporté.
/// <see cref="Reported"/> est faux quand l'assistant n'a rien dit de cette règle (dans ce cas
/// <see cref="Outcome"/> est nul).
/// </summary>
public sealed record ReconciledOp(
    string RuleId,
    bool Reported,
    ChangeOutcome? Outcome,
    string Message,
    string? BackupToken);

/// <summary>
/// Bilan du rapprochement entre un <see cref="ElevatedBatchRequest"/> et l'
/// <see cref="ElevatedBatchResult"/> renvoyé par l'assistant élevé. <see cref="UnexpectedRuleIds"/>
/// liste les règles rapportées mais jamais demandées ; <see cref="SchemaMismatch"/> signale un
/// schéma de réponse différent de celui de la requête.
/// </summary>
public sealed record ElevatedReconciliation(
    IReadOnlyList<ReconciledOp> Ops,
    IReadOnlyList<string> UnexpectedRuleIds,
    bool SchemaMismatch)
{
    private static bool IsSuccess(ChangeOutcome? o) =>
        o is ChangeOutcome.Applied or ChangeOutcome.AlreadyAtDesiredValue;

    public int AppliedCount => Ops.Count(o => o.Reported && IsSuccess(o.Outcome));

    public int FailedCount => Ops.Count(o => o.Reported && !IsSuccess(o.Outcome));

    public int NotReportedCount => Ops.Count(o => !o.Reported);

    /// <summary>Vrai seulement si chaque opération demandée a été rapportée appliquée (ou déjà à la bonne valeur).</summary>
    public bool AllApplied => Ops.Count > 0 && Ops.All(o => o.Reported && IsSuccess(o.Outcome));

    /// <summary>
    /// Convertit le bilan en <see cref="ChangeResult"/> pour réintégrer le flux habituel de l'app.
    /// Une opération non rapportée devient un échec explicite (fiche 14), jamais un faux succès.
    /// </summary>
    public IReadOnlyList<ChangeResult> ToChangeResults() => Ops
        .Select(o => new ChangeResult(
            o.RuleId,
            o.Reported ? o.Outcome!.Value : ChangeOutcome.Failed,
            o.Message,
            o.BackupToken))
        .ToList();
}

/// <summary>
/// Rapproche PUREMENT ce que l'assistant élevé a rapporté avec ce qui lui avait été demandé, afin
/// que l'application sache exactement ce qui a été appliqué, échoué, ou laissé sans réponse — sans
/// jamais présenter comme appliqué ce que l'assistant n'a pas confirmé (fiche 00/14).
///
/// <para>N'applique rien et ne communique avec aucun processus : c'est de la logique de
/// réconciliation. Le dialogue réel avec l'assistant élevé reste côté Windows et 🔲.</para>
/// </summary>
public static class ElevatedResultReconciler
{
    public static ElevatedReconciliation Reconcile(ElevatedBatchRequest request, ElevatedBatchResult result)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(result);

        var byRule = new Dictionary<string, ElevatedChangeResult>(StringComparer.Ordinal);
        foreach (var r in result.Results)
            if (!byRule.ContainsKey(r.RuleId)) byRule[r.RuleId] = r;

        var requestedIds = new HashSet<string>(
            request.Operations.Select(o => o.RuleId), StringComparer.Ordinal);

        var ops = new List<ReconciledOp>();
        foreach (var op in request.Operations)
        {
            if (byRule.TryGetValue(op.RuleId, out var res))
                ops.Add(new ReconciledOp(op.RuleId, true, res.Outcome, res.Message, res.BackupToken));
            else
                ops.Add(new ReconciledOp(op.RuleId, false, null,
                    "Non rapporté par l'assistant élevé.", null));
        }

        var unexpected = result.Results
            .Select(r => r.RuleId)
            .Where(id => !requestedIds.Contains(id))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        return new ElevatedReconciliation(ops, unexpected, result.Schema != request.Schema);
    }
}
