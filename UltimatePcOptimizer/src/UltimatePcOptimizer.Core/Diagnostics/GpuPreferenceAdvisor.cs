using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur la préférence de GPU par application (ordinateurs à double GPU).</summary>
public enum GpuPreferenceVerdict
{
    /// <summary>Un seul GPU (ou pas de graphismes commutables) : rien à assigner.</summary>
    SingleGpuNothingToDo,
    /// <summary>Double GPU + jeu non assigné au GPU dédié : l'assigner en « Hautes performances ».</summary>
    HybridAssignHighPerformance,
    /// <summary>Double GPU + jeu déjà sur le GPU dédié : configuration correcte.</summary>
    HybridAlreadyHighPerformance
}

/// <summary>Bilan de la préférence de GPU + conseil guidé.</summary>
public sealed record GpuPreferenceAdvice(
    GpuPreferenceVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la PRÉFÉRENCE DE GPU PAR APPLICATION sur les machines à graphismes commutables
/// (portables avec GPU intégré + GPU dédié), d'après la présence d'un double GPU et l'assignation éventuelle
/// du jeu au GPU « Hautes performances », plus le scénario (spec fiche 35/compl. — matériel graphique + règle
/// de vérité fiche 00).
///
/// <para>Position honnête — à la différence des conseils anti-placebo du catalogue, c'est ici un VRAI correctif :
/// <list type="bullet">
/// <item>Si un jeu 3D exigeant tourne par erreur sur le GPU INTÉGRÉ, l'assigner au GPU DÉDIÉ est un gain réel
/// et souvent important (pas un placebo). Windows récent route souvent déjà les jeux vers le GPU dédié, mais
/// la mauvaise assignation existe (lanceurs tiers, profil « Économie d'énergie »), d'où l'intérêt de vérifier
/// explicitement.</item>
/// <item>Contrepartie honnête : forcer le GPU dédié augmente la consommation et la chaleur, et réduit
/// l'autonomie sur batterie. On l'annonce.</item>
/// <item>Sur une machine à GPU unique (bureau courant), il n'y a rien à assigner.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS chiffrée (on dit « gain réel, souvent important »,
/// sans nombre). Le changement n'est suggéré que pour un double GPU dont le jeu n'est pas sur le GPU dédié.
/// Réglage guidé (Paramètres > Affichage > Graphiques, par application) ; l'application ne modifie rien. Le
/// scénario n'ajuste que la formulation.</para>
/// </summary>
public static class GpuPreferenceAdvisor
{
    private const string Guidance =
        " Réglage guidé (Paramètres > Affichage > Graphiques de Windows, par application) ; l'application ne " +
        "modifie rien. Aucune promesse de FPS.";

    private const string BatteryNote =
        " Contrepartie : le GPU dédié consomme plus et chauffe davantage — sur batterie, l'autonomie baisse.";

    public static GpuPreferenceAdvice Advise(
        bool hybridGraphics, bool gameAssignedHighPerformance, UsageScenario scenario)
    {
        if (!hybridGraphics)
        {
            return new GpuPreferenceAdvice(GpuPreferenceVerdict.SingleGpuNothingToDo, false,
                "Votre machine n'a pas de graphismes commutables (un seul GPU) : Windows l'utilise déjà, il " +
                "n'y a pas de préférence de GPU à assigner." + Guidance);
        }

        if (gameAssignedHighPerformance)
        {
            return new GpuPreferenceAdvice(GpuPreferenceVerdict.HybridAlreadyHighPerformance, false,
                "Votre jeu est déjà assigné au GPU dédié (« Hautes performances ») : c'est la bonne " +
                "configuration sur une machine à double GPU." + BatteryNote + Guidance);
        }

        string priorityNote = scenario is UsageScenario.Competitive or UsageScenario.Mixed
            ? " En compétition, c'est à vérifier en priorité."
            : string.Empty;

        return new GpuPreferenceAdvice(GpuPreferenceVerdict.HybridAssignHighPerformance, true,
            "Machine à double GPU : vérifiez que le jeu n'est pas lancé par erreur sur le GPU INTÉGRÉ. " +
            "L'assigner au GPU DÉDIÉ (« Hautes performances ») est un gain réel et souvent important — ce n'est " +
            "pas un placebo." + priorityNote + BatteryNote + Guidance);
    }
}
