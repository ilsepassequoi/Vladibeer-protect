namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le « palier DPI natif » du capteur de la souris.</summary>
public enum MouseDpiStepVerdict
{
    /// <summary>Capteur moderne : tout palier DPI est natif, le mythe ne s'applique pas.</summary>
    ModernAnyStepFine,
    /// <summary>Capteur ancien déjà sur un palier natif : rien à changer.</summary>
    OldSensorOnNativeStep,
    /// <summary>Capteur ancien hors palier natif : risque d'interpolation, viser le palier le plus proche.</summary>
    OldSensorOffNativeStep
}

/// <summary>Bilan du palier DPI + conseil guidé.</summary>
public sealed record MouseDpiStepAdvice(
    MouseDpiStepVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, de façon ANTI-PLACEBO, sur le mythe du « palier DPI natif » du capteur de la souris,
/// d'après le fait que le capteur soit moderne et que le DPI réglé tombe ou non sur un palier natif (spec
/// fiche 67 — périphériques + règle de vérité fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Les capteurs optiques MODERNES (PixArt 3360/3389/3395 et équivalents) sont NATIFS à chaque pas de
/// DPI : n'importe quelle valeur est précise. La règle « n'utilise que des paliers natifs (400/800/1600) »
/// est un héritage des VIEUX capteurs qui n'avaient que quelques paliers matériels et interpolaient entre
/// eux.</item>
/// <item>Sur une souris moderne, chasser un DPI « magique » est du PLACEBO : ce qui compte est un eDPI
/// confortable (DPI × sensibilité en jeu) et CONSTANT.</item>
/// <item>Sur un vieux capteur, rester sur un palier natif évite une légère interpolation.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — il s'agit de précision/constance de la visée,
/// pas de cadence. On débunke le mythe pour le matériel moderne tout en respectant le cas des vieux capteurs.
/// Distinct de <see cref="PointerSpeedAdvisor"/> (curseur Windows) et de <see cref="RawInputAdvisor"/> (entrée
/// brute en jeu). Réglage guidé et réversible (logiciel de la souris) ; l'application ne modifie rien.</para>
/// </summary>
public static class MouseDpiStepAdvisor
{
    private const string Guidance =
        " Réglage guidé et réversible (logiciel de la souris / mémoire interne) ; l'application ne modifie rien. " +
        "Il s'agit de précision de visée, pas de performance : aucune promesse de FPS.";

    public static MouseDpiStepAdvice Advise(bool modernSensor, bool dpiIsNativeStep)
    {
        if (modernSensor)
        {
            return new MouseDpiStepAdvice(MouseDpiStepVerdict.ModernAnyStepFine, false,
                "Capteur moderne : chaque pas de DPI est natif, donc n'importe quelle valeur est précise. La " +
                "règle « n'utilise que des paliers natifs » ne s'applique pas ici — c'est un héritage des vieux " +
                "capteurs. Choisissez un eDPI confortable et gardez-le CONSTANT ; chasser un DPI « magique » est " +
                "du placebo." + Guidance);
        }

        if (dpiIsNativeStep)
        {
            return new MouseDpiStepAdvice(MouseDpiStepVerdict.OldSensorOnNativeStep, false,
                "Capteur plus ancien, déjà réglé sur un palier natif : rien à changer. Gardez un eDPI " +
                "confortable et constant." + Guidance);
        }

        return new MouseDpiStepAdvice(MouseDpiStepVerdict.OldSensorOffNativeStep, true,
            "Capteur plus ancien réglé HORS d'un palier natif : il peut interpoler et introduire une légère " +
            "imprécision. Visez le palier natif le plus proche du capteur, puis ajustez la sensibilité en jeu " +
            "pour retrouver votre eDPI." + Guidance);
    }
}
