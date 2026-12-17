using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Rules.Catalog;

/// <summary>
/// Spec fiche 34 — Windows gaming settings. Proposes enabling Windows Game Mode
/// for competitive/mixed scenarios when it is currently off. Fully reversible via
/// a single HKCU value, low risk, no elevation, no reboot.
/// </summary>
public sealed class GameModeRule : IOptimizationRule
{
    public const string RegistryTarget = @"HKCU\Software\Microsoft\GameBar\AutoGameModeEnabled";
    public string Id => "WIN.GAME_MODE";
    public int Version => 1;
    public string Title => "Activer le mode Jeu de Windows";

    public RuleResult Evaluate(RuleContext context)
    {
        if (context.Scenario is UsageScenario.General)
            return RuleResult.NotApplicable("Pertinent seulement pour les profils jeu/streaming (fiche 34).");

        // We read current state from the inventory's startup/registry probe in a
        // real run. Here the inventory does not carry per-value registry reads, so
        // we model the rule as "propose, then the executor checks and skips if
        // already set" — the proposal remains honest and reversible.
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
            EvidenceSources = new[] { "Scénario sélectionné : " + context.Scenario },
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
