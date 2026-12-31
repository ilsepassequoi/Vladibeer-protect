using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Rules.Catalog;

/// <summary>
/// Thème paramètres gaming de Windows (section D, fiches 34–37). « Game DVR » / la capture
/// en arrière-plan de la Game Bar (<c>GameConfigStore\GameDVR_Enabled</c>) permet
/// l'enregistrement en tâche de fond pendant le jeu. Quand la capture tourne, elle consomme
/// du CPU/GPU et peut provoquer des micro-saccades. Cette règle propose de la désactiver
/// lorsqu'elle est active, pour un joueur compétitif qui n'enregistre pas.
///
/// Valeur HKCU unique, réversible, sans élévation. Honnête : l'effet dépend du fait que la
/// capture tournait réellement ; ce n'est pas un gain de FPS garanti, et l'on ne touche à
/// aucune fonction de sécurité (on ne désactive que de l'enregistrement non essentiel).
/// </summary>
public sealed class GameDvrRule : IOptimizationRule
{
    public const string Target = TuningKeys.GameDvrTarget;
    public string Id => "WIN.GAME_DVR_BACKGROUND";
    public int Version => 1;
    public string Title => "Désactiver l'enregistrement Game DVR en arrière-plan";

    public RuleResult Evaluate(RuleContext context)
    {
        var current = context.Inventory.Tuning.Get(TuningKeys.GameDvr);
        if (current == "0")
            return RuleResult.NotApplicable("L'enregistrement Game DVR en arrière-plan est déjà désactivé.");

        var rec = new Recommendation
        {
            RuleId = Id,
            Title = Title,
            Explanation =
                "Windows peut enregistrer votre jeu en arrière-plan via la Game Bar (Game DVR). " +
                "Si vous ne vous servez pas de la capture intégrée, la désactiver évite un travail " +
                "d'encodage superflu pendant que vous jouez. C'est un réglage non essentiel : la " +
                "sécurité du système n'est pas concernée, et vous pouvez toujours le réactiver.",
            ExpectedEffect =
                "Moins de travail en arrière-plan et moins de risque de micro-saccades quand la " +
                "capture était active. L'effet dépend de votre matériel et du fait que la capture " +
                "tournait réellement — ce n'est pas un gain de FPS garanti.",
            Risk = RiskLevel.Low,
            Prerequisites = new[] { "Compte utilisateur courant (HKCU)" },
            EvidenceSources = new[] { "État actuel : " + (current ?? "non défini") },
            RequiresElevation = false,
            RequiresReboot = false,
            RollbackPlan =
                $"Restaurer {Target} à sa valeur d'origine depuis la sauvegarde (réactive " +
                "l'enregistrement Game DVR en arrière-plan).",
            Change = new PlannedChange
            {
                Kind = ChangeKind.RegistryValue,
                Target = Target,
                DesiredValue = "0", // 0 = Game DVR background recording disabled
                BackupKey = Target
            }
        };

        return new RuleResult { Applicable = true, Recommendation = rec };
    }
}
