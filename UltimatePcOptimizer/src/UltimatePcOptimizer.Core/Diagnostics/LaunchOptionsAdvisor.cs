namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur les options de lancement (paramètres de démarrage) d'un jeu.</summary>
public enum LaunchOptionsVerdict
{
    /// <summary>Aucune option de lancement : rien à faire, n'en ajoutez pas « pour le boost ».</summary>
    NoOptionsNothingNeeded,
    /// <summary>Options de priorité/affinité CPU présentes : les retirer (placebo, voire néfastes).</summary>
    RemovePriorityAffinityOptions,
    /// <summary>Seules des options de comportement : correct, elles ne « boostent » rien magiquement.</summary>
    BehaviorOptionsFine,
    /// <summary>Priorité/affinité ET comportement : garder le comportement, retirer la priorité/affinité.</summary>
    RemovePriorityAffinityKeepBehavior
}

/// <summary>Bilan des options de lancement + conseil guidé.</summary>
public sealed record LaunchOptionsAdvice(
    LaunchOptionsVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, de façon ANTI-PLACEBO, sur les OPTIONS DE LANCEMENT d'un jeu (paramètres de démarrage
/// Steam/Epic ou arguments de raccourci), d'après la présence d'options forçant la PRIORITÉ/AFFINITÉ CPU et
/// d'options de simple COMPORTEMENT (spec fiche 00 — règle de vérité, volet anti-placebo).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Beaucoup d'options de lancement « boost FPS » des guides vidéo sont du PLACEBO, voire NÉFASTES :
/// <c>-high</c> (forcer une priorité CPU haute) peut PRIVER le système/d'autres threads et provoquer des
/// SACCADES — l'ordonnanceur Windows gère déjà le premier plan ; <c>-threads N</c> /
/// <c>-USEALLAVAILABLECORES</c> bagarrent la détection de cœurs du moteur et n'aident en général pas ;
/// <c>-malloc=system</c> est spécifique au moteur et aide rarement sur Windows moderne.</item>
/// <item>Quelques options sont LÉGITIMES mais changent le COMPORTEMENT, elles n'ajoutent pas de cadence par
/// magie : <c>-novid</c>/<c>-nointro</c> (sauter les vidéos d'intro, gagne du temps de démarrage),
/// <c>-windowed</c>/<c>-fullscreen</c> et les drapeaux de résolution (mode d'affichage), <c>-console</c>
/// (confort).</item>
/// <item>Règle honnête : ne collez pas une liste « boost » trouvée en vidéo ; n'utilisez que les options dont
/// vous comprenez l'EFFET ; les options risquées de priorité/affinité sont à éviter.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS. Distinct de <see cref="ProcessPriorityAdvisor"/>
/// (priorité d'un processus — même logique que <c>-high</c>) et de <see cref="CpuAffinityAdvisor"/> (affinité —
/// même logique que <c>-threads</c>). Réglage guidé et réversible (champ d'options du lanceur / raccourci) ;
/// l'application ne modifie rien.</para>
/// </summary>
public static class LaunchOptionsAdvisor
{
    private const string Guidance =
        " Réglage guidé et réversible (champ « options de lancement » du lanceur ou arguments du raccourci) ; " +
        "l'application ne modifie rien. Aucune promesse de FPS.";

    public static LaunchOptionsAdvice Advise(bool hasPriorityOrAffinityOptions, bool hasBehaviorOptions)
    {
        if (hasPriorityOrAffinityOptions && hasBehaviorOptions)
        {
            return new LaunchOptionsAdvice(LaunchOptionsVerdict.RemovePriorityAffinityKeepBehavior, true,
                "Gardez les options de comportement (sauter l'intro, mode d'affichage, console) et RETIREZ les " +
                "options de priorité/affinité CPU (-high, -threads, -USEALLAVAILABLECORES) : ces dernières sont " +
                "du placebo au mieux et -high peut provoquer des saccades en privant le système." + Guidance);
        }

        if (hasPriorityOrAffinityOptions)
        {
            return new LaunchOptionsAdvice(LaunchOptionsVerdict.RemovePriorityAffinityOptions, true,
                "Retirez les options de priorité/affinité CPU (-high, -threads, -USEALLAVAILABLECORES) : elles " +
                "sont du placebo au mieux, et -high peut provoquer des SACCADES en privant le système et les " +
                "autres threads (Windows priorise déjà le premier plan). Si vous observez des saccades, c'est " +
                "un coupable probable." + Guidance);
        }

        if (hasBehaviorOptions)
        {
            return new LaunchOptionsAdvice(LaunchOptionsVerdict.BehaviorOptionsFine, false,
                "Uniquement des options de comportement (sauter l'intro, mode d'affichage, console) : c'est " +
                "correct. Elles changent le comportement ou le démarrage, elles n'ajoutent pas de cadence par " +
                "magie." + Guidance);
        }

        return new LaunchOptionsAdvice(LaunchOptionsVerdict.NoOptionsNothingNeeded, false,
            "Aucune option de lancement : rien à faire. Ne collez pas une liste « boost FPS » trouvée en " +
            "vidéo — les options de lancement n'ajoutent pas de cadence par magie, et les plus populaires sont " +
            "du placebo." + Guidance);
    }
}
