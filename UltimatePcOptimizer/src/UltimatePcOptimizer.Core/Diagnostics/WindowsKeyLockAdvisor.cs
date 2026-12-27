namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le verrouillage de la touche Windows pendant le jeu.</summary>
public enum WindowsKeyLockVerdict
{
    /// <summary>Touche Windows déjà verrouillée pendant le jeu : rien à faire.</summary>
    AlreadyLockedFine,
    /// <summary>Pas de verrouillage, pas d'appui accidentel : optionnel, rien à changer.</summary>
    NoSymptomOptional,
    /// <summary>Appuis accidentels + mode Jeu clavier disponible : l'activer (route la moins invasive).</summary>
    UseKeyboardGameMode,
    /// <summary>Appuis accidentels sans bascule clavier : verrou logiciel pendant le jeu.</summary>
    SoftwareLockFallback
}

/// <summary>Bilan du verrouillage de la touche Windows + conseil guidé.</summary>
public sealed record WindowsKeyLockAdvice(
    WindowsKeyLockVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, piloté par le SYMPTÔME/la préférence, sur le verrouillage de la touche Windows pendant
/// le jeu, d'après l'occurrence d'appuis accidentels (qui minimisent le jeu / font perdre le focus), la
/// présence d'une bascule « Mode Jeu / Win Lock » sur le clavier et l'état actuel du verrouillage (spec
/// fiche 67 — périphériques + règle de vérité fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>En plein écran, un appui accidentel sur la touche Windows peut réduire le jeu ou lui faire perdre le
/// focus (interruption gênante à un moment critique).</item>
/// <item>Le verrouillage est une commodité PRÉVENTIVE, PAS un réglage de performance : il n'a d'intérêt que si
/// l'on appuie réellement sur la touche par accident.</item>
/// <item>La route la moins invasive est la bascule « Mode Jeu / Win Lock » du clavier ; à défaut, un verrou
/// LOGICIEL pendant le jeu (par ex. PowerToys Keyboard Manager) — on évite d'emblée une réécriture lourde de
/// la table des scancodes du registre.</item>
/// <item>Entièrement réversible ; penser à le désactiver pour retrouver les raccourcis Windows hors jeu.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — c'est du confort/anti-interruption, pas de la
/// cadence. Piloté par le symptôme : sans appui accidentel, rien à changer « par précaution ». Distinct de
/// <see cref="AccessibilityShortcutAdvisor"/> (touches rémanentes/filtres) et de <see cref="FocusAssistAdvisor"/>
/// (notifications). Réglage guidé et réversible ; l'application ne modifie rien.</para>
/// </summary>
public static class WindowsKeyLockAdvisor
{
    private const string Guidance =
        " Réglage guidé et réversible (bascule « Mode Jeu / Win Lock » du clavier, ou verrou logiciel pendant " +
        "le jeu ; à désactiver hors jeu pour retrouver les raccourcis Windows) ; l'application ne modifie rien. " +
        "C'est du confort, pas de la performance : aucune promesse de FPS.";

    public static WindowsKeyLockAdvice Advise(
        bool accidentalPressesOccur, bool gameModeLockAvailable, bool lockEnabled)
    {
        if (lockEnabled)
        {
            return new WindowsKeyLockAdvice(WindowsKeyLockVerdict.AlreadyLockedFine, false,
                "La touche Windows est déjà verrouillée pendant le jeu : rien à faire. Pensez simplement à la " +
                "déverrouiller hors jeu pour retrouver les raccourcis Windows." + Guidance);
        }

        if (!accidentalPressesOccur)
        {
            return new WindowsKeyLockAdvice(WindowsKeyLockVerdict.NoSymptomOptional, false,
                "Pas de verrouillage, mais vous n'appuyez pas sur la touche Windows par accident : c'est " +
                "optionnel, rien à changer « par précaution ». C'est du confort, pas un gain de performance." +
                Guidance);
        }

        if (gameModeLockAvailable)
        {
            return new WindowsKeyLockAdvice(WindowsKeyLockVerdict.UseKeyboardGameMode, true,
                "Vous appuyez sur la touche Windows par accident en jeu, et votre clavier propose une bascule " +
                "« Mode Jeu / Win Lock » : activez-la. C'est la route la moins invasive (propre au clavier, " +
                "réversible)." + Guidance);
        }

        return new WindowsKeyLockAdvice(WindowsKeyLockVerdict.SoftwareLockFallback, true,
            "Vous appuyez sur la touche Windows par accident en jeu, sans bascule dédiée sur le clavier : " +
            "utilisez un verrou LOGICIEL pendant le jeu (par ex. PowerToys Keyboard Manager). Évitez d'emblée " +
            "une réécriture lourde de la table des scancodes du registre ; gardez une solution réversible." +
            Guidance);
    }
}
