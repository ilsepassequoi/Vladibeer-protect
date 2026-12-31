namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Réglage « Optimisation des threads » (Threaded Optimization) du pilote NVIDIA.</summary>
public enum ThreadedOptimizationSetting
{
    /// <summary>Auto : le pilote décide (défaut recommandé).</summary>
    Auto,
    /// <summary>Forcé sur Activé.</summary>
    ForcedOn,
    /// <summary>Forcé sur Désactivé.</summary>
    ForcedOff,
    /// <summary>Réglage inconnu / non lu.</summary>
    Unknown
}

/// <summary>Verdict sur l'optimisation des threads du pilote.</summary>
public enum ThreadedOptimizationVerdict
{
    /// <summary>Auto : défaut recommandé, rien à faire.</summary>
    AutoRecommendedKeep,
    /// <summary>Forcé Activé sans raison : revenir à Auto.</summary>
    ForcedOnReturnToAuto,
    /// <summary>Forcé Désactivé sans raison : revenir à Auto.</summary>
    ForcedOffReturnToAuto,
    /// <summary>Forçage délibéré en dépannage d'un jeu précis : accepté temporairement.</summary>
    ForcedOverrideWhileTroubleshooting,
    /// <summary>Réglage inconnu : pas de conseil.</summary>
    UnknownCannotJudge
}

/// <summary>Bilan de l'optimisation des threads + conseil guidé.</summary>
public sealed record ThreadedOptimizationAdvice(
    ThreadedOptimizationVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, de façon ANTI-PLACEBO, sur le réglage « Optimisation des threads » (Threaded
/// Optimization) du panneau NVIDIA — qui autorise le pilote à répartir son travail sur plusieurs cœurs CPU —
/// d'après sa valeur (Auto / Forcé Activé / Forcé Désactivé / Inconnu) et le fait qu'on soit en train de
/// DÉPANNER un jeu précis (spec fiches 53–62 — pilote graphique + règle de vérité fiche 00).
///
/// <para>Position honnête : « Auto » est le défaut et le BON choix — le pilote active déjà le travail
/// multithread là où c'est utile et le laisse de côté pour les titres qui n'en profitent pas. Le forcer sur
/// « Activé » n'apporte pas de gain fiable par rapport à Auto et peut provoquer des à-coups dans quelques
/// vieux jeux mal threadés ; le forcer sur « Désactivé » jette les gains multicœur du pilote. Le seul usage
/// légitime d'un forçage est un OVERRIDE PAR JEU, temporaire, pour diagnostiquer un problème précis — après
/// quoi on revient à Auto.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — Auto gère déjà le multithread du pilote au
/// mieux ; forcer n'est pas un gain fiable et peut régresser certains titres. Réglage guidé (panneau de
/// configuration NVIDIA &gt; Gérer les paramètres 3D) et réversible ; l'application oriente seulement.
/// Distinct de <see cref="GpuSchedulingAdvisor"/> (planification GPU matérielle) et de
/// <see cref="ProcessPriorityAdvisor"/> (priorité du processus de jeu).</para>
/// </summary>
public static class ThreadedOptimizationAdvisor
{
    private const string Guidance =
        " Réglage guidé (panneau NVIDIA > Gérer les paramètres 3D > Optimisation des threads) et réversible ; " +
        "l'application oriente seulement. Auto gère déjà le multithread du pilote : aucune promesse de FPS.";

    public static ThreadedOptimizationAdvice Advise(
        ThreadedOptimizationSetting setting,
        bool troubleshootingSpecificGame)
    {
        switch (setting)
        {
            case ThreadedOptimizationSetting.Auto:
                return new ThreadedOptimizationAdvice(ThreadedOptimizationVerdict.AutoRecommendedKeep, false,
                    "Optimisation des threads sur « Auto » : c'est le défaut recommandé. Le pilote active le " +
                    "travail multithread là où c'est utile et s'abstient ailleurs. Rien à faire." + Guidance);

            case ThreadedOptimizationSetting.Unknown:
                return new ThreadedOptimizationAdvice(ThreadedOptimizationVerdict.UnknownCannotJudge, false,
                    "Réglage « Optimisation des threads » inconnu (non lu) : impossible de conseiller sans la " +
                    "valeur réelle." + Guidance);

            case ThreadedOptimizationSetting.ForcedOn:
                return troubleshootingSpecificGame
                    ? new ThreadedOptimizationAdvice(
                        ThreadedOptimizationVerdict.ForcedOverrideWhileTroubleshooting, false,
                        "Optimisation des threads forcée sur « Activé » en dépannage d'un jeu précis : un " +
                        "override par jeu, temporaire, est un test légitime — revenez à « Auto » ensuite." +
                        Guidance)
                    : new ThreadedOptimizationAdvice(ThreadedOptimizationVerdict.ForcedOnReturnToAuto, true,
                        "Optimisation des threads forcée sur « Activé » sans raison : aucun gain fiable par " +
                        "rapport à Auto, et cela peut provoquer des à-coups dans quelques vieux jeux mal " +
                        "threadés. Revenez à « Auto »." + Guidance);

            default: // ForcedOff
                return troubleshootingSpecificGame
                    ? new ThreadedOptimizationAdvice(
                        ThreadedOptimizationVerdict.ForcedOverrideWhileTroubleshooting, false,
                        "Optimisation des threads forcée sur « Désactivé » en dépannage d'un jeu précis : un " +
                        "override par jeu, temporaire, est un test légitime — revenez à « Auto » ensuite." +
                        Guidance)
                    : new ThreadedOptimizationAdvice(ThreadedOptimizationVerdict.ForcedOffReturnToAuto, true,
                        "Optimisation des threads forcée sur « Désactivé » sans raison : cela jette les gains " +
                        "multicœur que le pilote apporte à de nombreux jeux. Revenez à « Auto »." + Guidance);
        }
    }
}
