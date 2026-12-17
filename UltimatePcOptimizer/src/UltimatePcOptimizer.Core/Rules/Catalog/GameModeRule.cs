using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Rules.Catalog;

/// <summary>
/// Spec fiche 34 — Windows gaming settings. Proposes enabling Windows Game Mode for
/// competitive/mixed scenarios when it is currently off. Conditional on the tuning
/// snapshot (fiche 12): if already enabled, the rule does not apply. Fully reversible
/// via a single HKCU value, low risk, no elevation, no reboot.
/// </summary>
public sealed class GameModeRule : IOptimizationRule
{
    public const string RegistryTarget = TuningKeys.GameModeTarget;
    public string Id => "WIN.GAME_MODE";
    public int Version => 2;
    public string Title => "Activer le mode Jeu de Windows";

    public RuleResult Evaluate(RuleContext context)
    {
        if (context.Scenario is UsageScenario.General)
            return RuleResult.NotApplicable("Pertinent seulement pour les profils jeu/streaming (fiche 34).");

        var current = context.Inventory.Tuning.Get(TuningKeys.GameMode);
        if (current == "1")
            return RuleResult.NotApplicable("Le mode Jeu est déjà activé.");

        var rec = new Recommendation
        {
            RuleId = Id,
            Title = Title,
            Explanation =
                "Le mode Jeu limite certaines interruptions en arrière-plan pendant qu'un jeu " +
                "est au premier plan. L'effet varie selon la machine et le jeu.",
            ExpectedEffect =
                "Peut réduire de petites saccades liées à des tâches de fond. Aucun gain de FPS garanti.",
            Risk = RiskLevel.Low,
            Prerequisites = new[] { "Windows 11", "Compte utilisateur courant (HKCU)" },
            EvidenceSources = new[] { "État actuel : " + (current ?? "non défini"), "Scénario : " + context.Scenario },
            RequiresElevation = false,
            RequiresReboot = false,
            RollbackPlan =
                $"Restaurer la valeur d'origine de {RegistryTarget} depuis la sauvegarde créée avant application.",
            Change = new PlannedChange
            {
                Kind = ChangeKind.RegistryValue,
                Target = RegistryTarget,
                DesiredValue = "1",
                BackupKey = RegistryTarget
            }
        };

        return new RuleResult { Applicable = true, Recommendation = rec };
    }
}
