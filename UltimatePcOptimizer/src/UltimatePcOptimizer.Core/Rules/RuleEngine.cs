using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Rules;

/// <summary>A detected conflict between two recommendations (spec fiche 12).</summary>
public sealed record RuleConflict(string RuleIdA, string RuleIdB, string Reason);

public sealed record RuleEvaluation(
    IReadOnlyList<AuditFinding> Findings,
    IReadOnlyList<Recommendation> Recommendations,
    IReadOnlyList<RuleConflict> Conflicts,
    IReadOnlyList<string> SkippedReasons);

/// <summary>
/// Runs the registered rules over a context and assembles findings, recommendations
/// and conflicts. The engine is deterministic and never mutates the system; it only
/// turns diagnostics into an explainable plan (spec fiche 12).
/// </summary>
public sealed class RuleEngine
{
    private readonly IReadOnlyList<IOptimizationRule> _rules;

    public RuleEngine(IEnumerable<IOptimizationRule> rules)
    {
        // Stable ordering by id keeps audits reproducible across runs (fiche 03/12).
        _rules = rules.OrderBy(r => r.Id, StringComparer.Ordinal).ToList();
    }

    public IReadOnlyList<IOptimizationRule> Rules => _rules;

    public RuleEvaluation Evaluate(RuleContext context)
    {
        var findings = new List<AuditFinding>();
        var recommendations = new List<Recommendation>();
        var skipped = new List<string>();

        foreach (var rule in _rules)
        {
            RuleResult result;
            try
            {
                result = rule.Evaluate(context);
            }
            catch (Exception ex)
            {
                // A faulty rule must never take down the audit.
                skipped.Add($"{rule.Id}: erreur d'évaluation ({ex.GetType().Name}).");
                continue;
            }

            if (result.Finding is not null)
                findings.Add(result.Finding);

            if (!result.Applicable)
            {
                if (!string.IsNullOrWhiteSpace(result.NotApplicableReason))
                    skipped.Add($"{rule.Id}: {result.NotApplicableReason}");
                continue;
            }

            if (result.Recommendation is not null)
                recommendations.Add(result.Recommendation);
            foreach (var extra in result.ExtraRecommendations)
                recommendations.Add(extra);
        }

        var conflicts = DetectConflicts(recommendations);
        return new RuleEvaluation(findings, recommendations, conflicts, skipped);
    }

    /// <summary>
    /// Two recommendations conflict when they want to write different values to the
    /// same backup key (e.g. a competitive tweak vs a streaming tweak — fiche 12).
    /// </summary>
    internal static IReadOnlyList<RuleConflict> DetectConflicts(IReadOnlyList<Recommendation> recs)
    {
        var conflicts = new List<RuleConflict>();
        var withChange = recs.Where(r => r.Change is not null).ToList();

        for (int i = 0; i < withChange.Count; i++)
        for (int j = i + 1; j < withChange.Count; j++)
        {
            var a = withChange[i];
            var b = withChange[j];
            if (a.Change!.BackupKey == b.Change!.BackupKey &&
                a.Change.DesiredValue != b.Change.DesiredValue)
            {
                conflicts.Add(new RuleConflict(a.RuleId, b.RuleId,
                    $"Les deux règles modifient « {a.Change.BackupKey} » avec des valeurs " +
                    $"différentes (« {a.Change.DesiredValue} » vs « {b.Change.DesiredValue} »)."));
            }
        }

        return conflicts;
    }
}
