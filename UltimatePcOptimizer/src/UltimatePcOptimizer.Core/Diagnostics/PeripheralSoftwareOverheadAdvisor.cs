namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur une suite logicielle de périphériques (RGB / macros / profils) en tâche de fond.</summary>
public enum PeripheralSoftwareOverheadVerdict
{
    /// <summary>Aucune suite de périphériques en tâche de fond : rien à alléger.</summary>
    NoSuiteNothingToTrim,
    /// <summary>Suite utilisée (profils, macros, éclairage, firmware) : à garder, coût marginal.</summary>
    KeepSuiteYouRelyOnIt,
    /// <summary>Suite non utilisée ET ressources vraiment justes : la fermer après avoir sauvegardé sur le périphérique.</summary>
    CloseRedundantSuiteResourcesTight,
    /// <summary>Suite non utilisée mais ressources suffisantes : fermeture optionnelle, gain marginal.</summary>
    SuiteOptionalCloseMarginal
}

/// <summary>Bilan de la surcharge d'une suite logicielle de périphériques + conseil guidé.</summary>
public sealed record PeripheralSoftwareOverheadAdvice(
    PeripheralSoftwareOverheadVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur une SUITE LOGICIELLE DE PÉRIPHÉRIQUES en tâche de fond (gestionnaires RGB / macros /
/// profils type iCUE, Synapse, G HUB, etc.) — d'après qu'une telle suite tourne, qu'on en DÉPENDE réellement
/// (profils DPI, macros, éclairage voulu, firmware) et que les RESSOURCES (CPU/RAM) soient vraiment justes
/// pendant le jeu (mesuré) — spec fiche 34 (charge des processus en arrière-plan) + règle de vérité fiche 00.
///
/// <para>Position honnête et ANTI-HYPE : fermer une suite de périphériques ne donne presque jamais le gain de
/// FPS que promettent les « optimiseurs ». Son coût de fond est généralement MARGINAL. On ne suggère donc de la
/// fermer que si (a) on ne s'en sert pas pour la configuration ET (b) les ressources sont réellement justes —
/// et même là, le bénéfice est de libérer un peu de charge de fond, pas un gain de cadence spectaculaire. Si
/// l'on s'en sert, la garder est le bon choix ; beaucoup de réglages (éclairage, profils) peuvent être
/// sauvegardés dans la MÉMOIRE INTERNE du périphérique pour que le démon n'ait plus besoin de rester résident.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — aucun réglage « placebo ». Complémentaire de la
/// charge au démarrage et des superpositions (<see cref="OverlayConflictAdvisor"/>). Action guidée (fermeture /
/// désactivation du service ou sauvegarde sur le périphérique faites par l'utilisateur), réversible ;
/// l'application ne modifie rien.</para>
/// </summary>
public static class PeripheralSoftwareOverheadAdvisor
{
    private const string Guidance =
        " Action guidée (l'utilisateur ferme/désactive le service ou sauvegarde les réglages sur le périphérique), " +
        "réversible ; l'application ne modifie rien. Aucun réglage placebo : le gain éventuel est un peu de charge " +
        "de fond libérée, pas une hausse de cadence — aucune promesse de FPS.";

    public static PeripheralSoftwareOverheadAdvice Advise(
        bool controlSuiteRunning,
        bool reliedUponForConfig,
        bool resourcesTight)
    {
        if (!controlSuiteRunning)
        {
            return new PeripheralSoftwareOverheadAdvice(PeripheralSoftwareOverheadVerdict.NoSuiteNothingToTrim, false,
                "Aucune suite de gestion de périphériques (RGB / macros / profils) ne tourne en tâche de fond : " +
                "il n'y a rien à alléger de ce côté." + Guidance);
        }

        if (reliedUponForConfig)
        {
            return new PeripheralSoftwareOverheadAdvice(PeripheralSoftwareOverheadVerdict.KeepSuiteYouRelyOnIt, false,
                "La suite tourne et vous vous en servez (profils DPI, macros, éclairage voulu, firmware) : gardez-la " +
                "— la fermer vous ferait perdre des réglages utiles, et son coût de fond est généralement marginal. " +
                "Si les ressources sont justes, regardez si ces réglages peuvent être sauvegardés dans la mémoire " +
                "interne du périphérique pour que le démon n'ait plus besoin de rester résident." + Guidance);
        }

        return resourcesTight
            ? new PeripheralSoftwareOverheadAdvice(PeripheralSoftwareOverheadVerdict.CloseRedundantSuiteResourcesTight, true,
                "La suite tourne, vous ne vous en servez pas pour la configuration, et les ressources sont " +
                "réellement justes pendant le jeu : fermez-la (ou désactivez son service toujours actif) pour " +
                "libérer cette charge de fond. Sauvegardez d'abord l'éclairage voulu dans la mémoire interne du " +
                "périphérique pour qu'il persiste sans le démon." + Guidance)
            : new PeripheralSoftwareOverheadAdvice(PeripheralSoftwareOverheadVerdict.SuiteOptionalCloseMarginal, false,
                "La suite tourne et vous ne vous en servez pas, mais les ressources ne sont pas justes : son coût " +
                "de fond étant généralement marginal, la fermer est optionnel. Attente honnête : faites-le par " +
                "propreté, pas pour un gain de cadence significatif." + Guidance);
    }
}
