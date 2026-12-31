namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le mode d'interruptions par message (MSI) du GPU.</summary>
public enum MsiModeVerdict
{
    /// <summary>GPU déjà en MSI, sans symptôme : rien à faire.</summary>
    AlreadyMsiNothingToDo,
    /// <summary>GPU déjà en MSI mais latence DPC : le levier est ailleurs.</summary>
    AlreadyMsiLookElsewhere,
    /// <summary>GPU en mode ligne + symptôme : activer MSI prudemment (ciblé, non garanti).</summary>
    ConsiderEnablingMsiCautiously,
    /// <summary>GPU en mode ligne sans symptôme : ne pas forcer MSI « pour les FPS ».</summary>
    LineBasedButNoSymptomLeave
}

/// <summary>Bilan du mode MSI + conseil guidé.</summary>
public sealed record MsiModeAdvice(
    MsiModeVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, de façon ANTI-PLACEBO et pilotée par le SYMPTÔME, sur le mode d'INTERRUPTIONS PAR
/// MESSAGE (Message-Signaled Interrupts, MSI) du GPU — mode moderne de remise des interruptions, par
/// opposition au mode « ligne » hérité — selon que le GPU l'utilise déjà et qu'une latence DPC
/// (crachotements audio, micro-saccades) soit observée (spec fiche 27 — latence DPC + règle de vérité
/// fiche 00).
///
/// <para>Position honnête : la PLUPART des GPU modernes utilisent DÉJÀ le MSI par défaut (bon pour la latence
/// DPC) — il n'y a alors rien à faire. Forcer le MSI (clé de registre
/// `MessageSignaledInterruptProperties\MSISupported`) sur un périphérique resté en mode ligne PEUT réduire la
/// latence DPC sur certaines configurations, mais sur d'AUTRES cela ne change rien, voire empêche le
/// périphérique de démarrer. C'est un réglage de dépannage CIBLÉ et dépendant du matériel, PAS une
/// optimisation universelle.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — le MSI agit sur la LATENCE DPC (audio qui
/// crachote, micro-saccades), pas sur la cadence. On ne le force JAMAIS « par précaution » ou « pour les
/// FPS ». Réglage de registre administrateur, risqué si mal appliqué (sauvegarder, un périphérique à la
/// fois, réversible) ; l'application ne modifie rien et guide. À mettre en regard de
/// <see cref="DpcLatencyAdvisor"/> (diagnostic de la latence DPC) et <see cref="GpuSchedulingAdvisor"/>.</para>
/// </summary>
public static class MsiModeAdvisor
{
    private const string Guidance =
        " Réglage de registre administrateur, risqué si mal appliqué (sauvegarder, un périphérique à la fois, " +
        "réversible) ; l'application ne modifie rien et guide. Le MSI agit sur la latence DPC, pas la " +
        "cadence : aucune promesse de FPS.";

    public static MsiModeAdvice Advise(bool gpuAlreadyUsingMsi, bool dpcLatencyStutterObserved)
    {
        if (gpuAlreadyUsingMsi)
        {
            return dpcLatencyStutterObserved
                ? new MsiModeAdvice(MsiModeVerdict.AlreadyMsiLookElsewhere, false,
                    "Le GPU utilise déjà le MSI (le défaut moderne) mais vous observez une latence DPC " +
                    "(crachotements/micro-saccades) : le MSI n'est pas le levier ici. Cherchez le pilote " +
                    "fautif avec un outil de latence DPC, et regardez les pilotes récents et la gestion " +
                    "d'alimentation." + Guidance)
                : new MsiModeAdvice(MsiModeVerdict.AlreadyMsiNothingToDo, false,
                    "Le GPU utilise déjà le MSI (le défaut moderne) et aucune latence DPC n'est signalée : " +
                    "rien à faire de ce côté." + Guidance);
        }

        if (dpcLatencyStutterObserved)
        {
            return new MsiModeAdvice(MsiModeVerdict.ConsiderEnablingMsiCautiously, true,
                "Le GPU est en mode d'interruptions « ligne » hérité et vous observez une latence DPC " +
                "(crachotements/micro-saccades) : activer le MSI PEUT aider. Faites-le prudemment — " +
                "sauvegardez, un périphérique à la fois, et revenez en arrière si le périphérique ne démarre " +
                "plus. C'est ciblé et dépendant du matériel, sans garantie." + Guidance);
        }

        return new MsiModeAdvice(MsiModeVerdict.LineBasedButNoSymptomLeave, false,
            "Le GPU est en mode d'interruptions « ligne » hérité mais sans symptôme de latence DPC : ne " +
            "forcez PAS le MSI « pour les FPS ». C'est un réglage de latence, pas de performance, et le " +
            "forcer sans raison n'apporte rien tout en risquant l'instabilité." + Guidance);
    }
}
