using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Rules.Catalog;

/// <summary>
/// Spec fiche 35 — Hardware-Accelerated GPU Scheduling (HAGS). Proposes enabling it
/// when off, for competitive/mixed scenarios. HKLM + reboot, so elevation is required.
/// Reversible (backup of HwSchMode). The effect is mixed by design, stated honestly.
/// </summary>
public sealed class HagsRule : IOptimizationRule
{
    public string Id => "WIN.HAGS";
    public int Version => 1;
    public string Title => "Activer la planification GPU matérielle (HAGS)";

    public RuleResult Evaluate(RuleContext context)
    {
        if (context.Scenario is UsageScenario.General)
            return RuleResult.NotApplicable("Pertinent pour les profils jeu/streaming (fiche 35).");

        if (!Diagnostics.CompatibilityMatrix.SupportsHags(context.Inventory.Windows))
            return RuleResult.NotApplicable("HAGS non disponible sur cette version de Windows (build < 19041, fiche 15).");

        var current = context.Inventory.Tuning.Get(TuningKeys.Hags);
        if (current is null)
            return RuleResult.NotApplicable("État HAGS non lisible (HwSchMode indisponible).");
        if (current == "2")
            return RuleResult.NotApplicable("HAGS est déjà activé.");

        var rec = new Recommendation
        {
            RuleId = Id,
            Title = Title,
            Explanation =
                "La planification GPU matérielle peut réduire la latence sur certaines configurations " +
                "récentes. Son effet est variable : bénéfique sur certains systèmes, neutre sur d'autres.",
            ExpectedEffect = "Latence parfois réduite. À mesurer avant/après ; aucun gain garanti.",
            Risk = RiskLevel.Low,
            Prerequisites = new[] { "GPU et pilote compatibles", "Redémarrage requis" },
            EvidenceSources = new[] { "HwSchMode actuel : " + current },
            RequiresElevation = true,
            RequiresReboot = true,
            RollbackPlan = $"Restaurer {TuningKeys.HagsTarget} à sa valeur d'origine depuis la sauvegarde, puis redémarrer.",
            Change = new PlannedChange
            {
                Kind = ChangeKind.RegistryValue,
                Target = TuningKeys.HagsTarget,
                DesiredValue = "2", // 2 = enabled, 1 = disabled
                BackupKey = TuningKeys.HagsTarget
            }
        };
        return new RuleResult { Applicable = true, Recommendation = rec };
    }
}

/// <summary>
/// Spec fiche 37 — visual effects. For competitive/mixed, proposes "adjust for best
/// performance" (VisualFXSetting = 2) when not already set. HKCU, low risk, reversible.
/// Honest about the sign-out/restart needed for full effect.
/// </summary>
public sealed class VisualEffectsRule : IOptimizationRule
{
    public string Id => "WIN.VISUAL_FX";
    public int Version => 1;
    public string Title => "Réduire les animations et effets visuels";

    public RuleResult Evaluate(RuleContext context)
    {
        if (context.Scenario is not (UsageScenario.Competitive or UsageScenario.Mixed))
            return RuleResult.NotApplicable("Proposé pour les profils compétition/mixte (fiche 37).");

        var current = context.Inventory.Tuning.Get(TuningKeys.VisualFx);
        if (current == "2")
            return RuleResult.NotApplicable("Les effets visuels sont déjà réglés sur « performances ».");

        var rec = new Recommendation
        {
            RuleId = Id,
            Title = Title,
            Explanation =
                "Simplifier les animations de l'interface Windows libère un peu de ressources et " +
                "peut rendre le bureau plus réactif. N'affecte pas directement les FPS en jeu.",
            ExpectedEffect = "Bureau plus réactif. Une déconnexion/redémarrage peut être nécessaire pour un effet complet.",
            Risk = RiskLevel.Low,
            Prerequisites = new[] { "Compte utilisateur courant (HKCU)" },
            EvidenceSources = new[] { "VisualFXSetting actuel : " + (current ?? "non défini") },
            RequiresElevation = false,
            RequiresReboot = false,
            RollbackPlan = $"Restaurer {TuningKeys.VisualFxTarget} à sa valeur d'origine depuis la sauvegarde.",
            Change = new PlannedChange
            {
                Kind = ChangeKind.RegistryValue,
                Target = TuningKeys.VisualFxTarget,
                DesiredValue = "2", // 2 = adjust for best performance
                BackupKey = TuningKeys.VisualFxTarget
            }
        };
        return new RuleResult { Applicable = true, Recommendation = rec };
    }
}

/// <summary>
/// Spec fiche 36 — power plan. Proposes the built-in "High performance" scheme for
/// competitive/mixed when another plan is active. Reversible (restore prior GUID).
/// Not imposed: the spec says "sélectionner un plan adapté sans imposer".
/// </summary>
public sealed class PowerPlanRule : IOptimizationRule
{
    public string Id => "WIN.POWER_PLAN";
    public int Version => 1;
    public string Title => "Passer au plan d'alimentation « Performances élevées »";

    public RuleResult Evaluate(RuleContext context)
    {
        if (context.Scenario is not (UsageScenario.Competitive or UsageScenario.Mixed))
            return RuleResult.NotApplicable("Proposé pour les profils compétition/mixte (fiche 36).");

        var current = context.Inventory.Tuning.Get(TuningKeys.ActivePowerPlan);
        if (current is null)
            return RuleResult.NotApplicable("Plan d'alimentation actif non lisible.");
        if (string.Equals(current, TuningKeys.HighPerformancePlanGuid, StringComparison.OrdinalIgnoreCase))
            return RuleResult.NotApplicable("Le plan « Performances élevées » est déjà actif.");

        var rec = new Recommendation
        {
            RuleId = Id,
            Title = Title,
            Explanation =
                "Le plan « Performances élevées » évite que le processeur réduise sa fréquence au repos, " +
                "ce qui peut stabiliser les temps de réponse. Sur portable, augmente la consommation.",
            ExpectedEffect = "Fréquences CPU plus constantes. Sur portable : autonomie réduite, chaleur accrue.",
            Risk = RiskLevel.Low,
            Prerequisites = new[] { "Plan « Performances élevées » disponible sur la machine" },
            EvidenceSources = new[] { "Plan actif : " + current },
            RequiresElevation = false,
            RequiresReboot = false,
            RollbackPlan = "Réactiver le plan d'alimentation précédent depuis la sauvegarde.",
            Change = new PlannedChange
            {
                Kind = ChangeKind.PowerPlan,
                Target = TuningKeys.HighPerformancePlanGuid,
                DesiredValue = TuningKeys.HighPerformancePlanGuid,
                BackupKey = TuningKeys.ActivePowerPlan
            }
        };
        return new RuleResult { Applicable = true, Recommendation = rec };
    }
}
