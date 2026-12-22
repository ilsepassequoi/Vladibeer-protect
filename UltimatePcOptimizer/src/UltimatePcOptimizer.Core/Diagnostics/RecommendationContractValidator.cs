using System.Text.RegularExpressions;
using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>The kind of honesty-contract breach a recommendation can have.</summary>
public enum ContractViolationKind
{
    /// <summary>The recommendation carries no rule id.</summary>
    EmptyRuleId,

    /// <summary>The recommendation states no expected effect.</summary>
    EmptyExpectedEffect,

    /// <summary>An automatic change with no rollback plan — it could not be undone.</summary>
    MissingRollback,

    /// <summary>An automatic change with no backup key — the prior value could not be snapshot.</summary>
    MissingBackupKey,

    /// <summary>The expected effect cites an FPS figure — the product never promises FPS numbers.</summary>
    FpsPromise
}

/// <summary>One contract breach found on a recommendation.</summary>
/// <param name="RuleId">The offending rule id (or "(sans id)" when it is itself empty).</param>
/// <param name="Kind">What was breached.</param>
/// <param name="Detail">A short, human-readable explanation.</param>
public sealed record ContractViolation(string RuleId, ContractViolationKind Kind, string Detail);

/// <summary>
/// Runtime guard for the "règle de vérité" (spec fiche 00, reinforced by fiche 12). The test
/// suite asserts the current catalog is honest; this is the shipping equivalent the app can run
/// on ANY set of recommendations — including ones built dynamically or by a future rule — to
/// refuse, or flag, anything that breaks the contract:
/// <list type="bullet">
///   <item>every recommendation names its rule and states an expected effect;</item>
///   <item>an automatic change must be undoable — it must carry a rollback plan and a backup key;</item>
///   <item>no expected effect may cite an FPS figure (the product never promises FPS numbers).</item>
/// </list>
///
/// <para>The FPS check looks only for a <b>number next to "fps"</b> (e.g. "+30 fps", "120 FPS"),
/// so honest wording such as "ce n'est pas un gain de FPS" is never flagged. The validator reads
/// recommendations and reports; it changes nothing.</para>
/// </summary>
public static class RecommendationContractValidator
{
    // A digit (optionally with +, decimals, spaces or a % between) immediately tied to "fps".
    private static readonly Regex FpsFigure = new(
        @"\+?\s*\d+([.,]\d+)?\s*%?\s*fps",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>Validates <paramref name="recommendations"/>; an empty result means all are honest.</summary>
    public static IReadOnlyList<ContractViolation> Validate(IEnumerable<Recommendation> recommendations)
    {
        ArgumentNullException.ThrowIfNull(recommendations);

        var violations = new List<ContractViolation>();
        foreach (var r in recommendations)
        {
            if (r is null) throw new ArgumentException("Une recommandation est nulle.", nameof(recommendations));

            string id = string.IsNullOrWhiteSpace(r.RuleId) ? "(sans id)" : r.RuleId;

            if (string.IsNullOrWhiteSpace(r.RuleId))
                violations.Add(new(id, ContractViolationKind.EmptyRuleId,
                    "La recommandation ne nomme pas sa règle."));

            if (string.IsNullOrWhiteSpace(r.ExpectedEffect))
                violations.Add(new(id, ContractViolationKind.EmptyExpectedEffect,
                    "Aucun effet attendu n'est indiqué."));
            else if (FpsFigure.IsMatch(r.ExpectedEffect))
                violations.Add(new(id, ContractViolationKind.FpsPromise,
                    "L'effet attendu cite un nombre de FPS, ce que le produit ne promet jamais."));

            if (r.Change is not null)
            {
                if (string.IsNullOrWhiteSpace(r.RollbackPlan))
                    violations.Add(new(id, ContractViolationKind.MissingRollback,
                        "Un changement automatique sans plan de restauration ne serait pas réversible."));
                if (string.IsNullOrWhiteSpace(r.Change.BackupKey))
                    violations.Add(new(id, ContractViolationKind.MissingBackupKey,
                        "Un changement automatique sans clé de sauvegarde ne pourrait pas être annulé."));
            }
        }
        return violations;
    }

    /// <summary>True when every recommendation honors the contract.</summary>
    public static bool IsHonest(IEnumerable<Recommendation> recommendations) =>
        Validate(recommendations).Count == 0;
}
