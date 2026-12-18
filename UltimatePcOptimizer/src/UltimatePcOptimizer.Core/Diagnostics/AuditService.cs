using UltimatePcOptimizer.Core.Abstractions;
using UltimatePcOptimizer.Core.Logging;
using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Orchestrates a full read-only audit (spec fiche 18 → 28): collect the inventory,
/// run the rule engine, assemble a prioritised <see cref="AuditReport"/>. This
/// service changes nothing on the system — it only produces a plan the user then
/// approves (fiche 01: aucun réglage appliqué au premier lancement).
/// </summary>
public sealed class AuditService
{
    private readonly ISystemInventoryProvider _inventory;
    private readonly RuleEngine _engine;
    private readonly IOperationLog _log;

    public AuditService(ISystemInventoryProvider inventory, RuleEngine engine, IOperationLog? log = null)
    {
        _inventory = inventory;
        _engine = engine;
        _log = log ?? NullOperationLog.Instance;
    }

    public async Task<AuditReport> RunAsync(
        UsageScenario scenario,
        IProgress<string>? progress = null,
        IReadOnlyCollection<string>? excludedRuleIds = null,
        CancellationToken ct = default)
    {
        var tx = Guid.NewGuid().ToString("N");
        _log.Write(LogLevel.Info, "audit.start", $"scenario={scenario}", tx);

        progress?.Report("Collecte de l'inventaire (lecture seule)…");
        var inventory = await _inventory.CollectAsync(progress, ct).ConfigureAwait(false);

        progress?.Report("Évaluation des règles…");
        var evaluation = _engine.Evaluate(new RuleContext(inventory, scenario));

        var findings = evaluation.Findings;
        var recommendations = evaluation.Recommendations;

        // Honor the user's excluded recommendations (fiche 12): set them aside WITHOUT
        // hiding the finding that justified them.
        if (excludedRuleIds is { Count: > 0 })
        {
            var excluded = excludedRuleIds.ToHashSet(StringComparer.Ordinal);
            foreach (var rec in recommendations)
                if (excluded.Contains(rec.RuleId))
                    rec.Decision = PlanDecision.Excluded;
        }

        // Conflicts become their own "to verify" findings so they are never hidden (fiche 12).
        if (evaluation.Conflicts.Count > 0)
        {
            findings = findings.Concat(evaluation.Conflicts.Select(c => new AuditFinding(
                $"CONFLICT.{c.RuleIdA}.{c.RuleIdB}",
                "Conflit entre deux recommandations",
                c.Reason,
                FindingStatus.ToVerify,
                FindingCategory.SafeTuning,
                new[] { c.RuleIdA, c.RuleIdB }))).ToList();
        }

        _log.Write(LogLevel.Info, "audit.done",
            $"findings={findings.Count} recommendations={recommendations.Count} " +
            $"conflicts={evaluation.Conflicts.Count} skipped={evaluation.SkippedReasons.Count}", tx);

        var ruleVersions = _engine.Rules.ToDictionary(r => r.Id, r => r.Version, StringComparer.Ordinal);

        return new AuditReport(inventory.AuditId, DateTimeOffset.UtcNow, inventory, findings, recommendations)
        {
            RuleVersions = ruleVersions,
            ScenarioLabel = scenario.ToString()
        };
    }
}
