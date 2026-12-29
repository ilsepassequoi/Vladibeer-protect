namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur l'accélération matérielle (GPU) d'une application de fond / compagnon.</summary>
public enum HardwareAccelerationVerdict
{
    /// <summary>Activée sans conflit : la garder ; fermer l'appli est un meilleur levier que la couper.</summary>
    KeepEnabledClosingAppsIsBetterLever,
    /// <summary>Activée mais une appli précise entre en conflit avec le jeu : la couper pour celle-ci.</summary>
    DisableForConflictingApp,
    /// <summary>Désactivée sans conflit : la réactiver ; la couper « pour les FPS » est un placebo.</summary>
    ReenableNoGamingReasonToKeepOff,
    /// <summary>Désactivée pour une appli en conflit connu : choix délibéré raisonnable, à laisser.</summary>
    DisabledForKnownConflictFine
}

/// <summary>Bilan de l'accélération matérielle d'une application + conseil guidé.</summary>
public sealed record HardwareAccelerationAdvice(
    HardwareAccelerationVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, en anti-placebo, sur l'ACCÉLÉRATION MATÉRIELLE (GPU) d'une APPLICATION de fond ou
/// compagnon — navigateur (Chrome/Edge), Discord, clients Electron, lecteurs vidéo — à ne PAS confondre avec
/// l'accélération matérielle du PILOTE GPU, d'après qu'elle est activée et qu'une application précise entre en
/// conflit avec le jeu (spec fiche 32 — applications de fond + règle de vérité fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Désactiver l'accélération matérielle d'une application « pour gagner des FPS » est un MYTHE : elle
/// DÉCHARGE le rendu de l'application du CPU vers le GPU, donc la couper fait généralement MONTER l'usage CPU
/// et rend l'appli plus saccadée.</item>
/// <item>Pendant le jeu, l'usage GPU d'une appli compagnon ne concurrence le jeu que FAIBLEMENT ; le bien
/// meilleur levier est de FERMER l'application (ou son overlay en jeu), pas de la brider.</item>
/// <item>La couper n'est justifié que pour une application PRÉCISE dont l'usage GPU ou l'overlay crée des
/// saccades ou des plantages avec le jeu.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS. Distinct de la planification GPU matérielle de
/// Windows (<see cref="GpuSchedulingAdvisor"/>, « HAGS ») et des conflits d'injection d'overlay
/// (<see cref="OverlayConflictAdvisor"/>) ; le levier « fermer les applications de fond » relève de la règle
/// d'applications d'arrière-plan. Réglage guidé (paramètres de chaque application) et réversible ;
/// l'application ne modifie rien, elle oriente.</para>
/// </summary>
public static class HardwareAccelerationAdvisor
{
    private const string Guidance =
        " Réglage guidé (paramètres de chaque application) et réversible ; l'application ne modifie rien, elle " +
        "oriente. À ne pas confondre avec l'accélération du pilote GPU : aucune promesse de FPS.";

    public static HardwareAccelerationAdvice Advise(
        bool appHardwareAccelerationEnabled,
        bool specificAppConflictsWithGame)
    {
        if (appHardwareAccelerationEnabled)
        {
            return specificAppConflictsWithGame
                ? new HardwareAccelerationAdvice(HardwareAccelerationVerdict.DisableForConflictingApp, true,
                    "Une application précise (overlay/usage GPU) crée des saccades ou des plantages avec le jeu : " +
                    "désactiver SON accélération matérielle (ou son overlay) est un correctif ciblé légitime. " +
                    "Laissez les autres applications l'utiliser." + Guidance)
                : new HardwareAccelerationAdvice(HardwareAccelerationVerdict.KeepEnabledClosingAppsIsBetterLever, false,
                    "Accélération matérielle des applications active sans conflit : gardez-la. La couper fait " +
                    "généralement MONTER l'usage CPU (le rendu retombe sur le processeur) et n'apporte pas de FPS. " +
                    "Pour libérer du GPU en jouant, FERMEZ l'application de fond ou son overlay plutôt que de la " +
                    "brider." + Guidance);
        }

        return specificAppConflictsWithGame
            ? new HardwareAccelerationAdvice(HardwareAccelerationVerdict.DisabledForKnownConflictFine, false,
                "Accélération matérielle déjà désactivée pour une application en conflit connu avec le jeu : " +
                "c'est un choix délibéré raisonnable, à laisser ainsi pour cette application." + Guidance)
            : new HardwareAccelerationAdvice(HardwareAccelerationVerdict.ReenableNoGamingReasonToKeepOff, true,
                "Accélération matérielle désactivée sans conflit identifié : la couper « pour gagner des FPS » " +
                "est un placebo qui ne fait que reporter le rendu de l'application sur le CPU. Réactivez-la sauf " +
                "si une application précise posait problème." + Guidance);
    }
}
