using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le réglage « autoriser les applications à prendre le contrôle exclusif ».</summary>
public enum AudioExclusiveVerdict
{
    /// <summary>Contrôle exclusif autorisé (défaut Windows) et adapté au profil.</summary>
    DefaultFine,
    /// <summary>Contrôle exclusif autorisé alors que le profil a besoin de mixage : à revoir.</summary>
    MixingAtRisk,
    /// <summary>Contrôle exclusif désactivé : mode partagé, mixage garanti.</summary>
    SharedForMixing
}

/// <summary>Bilan du mode audio exclusif/partagé + conseil guidé.</summary>
public sealed record AudioExclusiveAdvice(
    AudioExclusiveVerdict Verdict,
    bool ExclusiveControlAllowed,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le réglage Windows « Autoriser les applications à prendre le contrôle exclusif de
/// ce périphérique » (mode exclusif WASAPI) selon le scénario d'usage (spec fiches 73/74, audio). C'est un
/// VRAI compromis, pas un gain universel :
/// <list type="bullet">
/// <item>Le mode exclusif donne à une application un accès bas niveau potentiellement à plus faible latence,
/// MAIS empêche le mixage : pendant qu'un jeu détient le contrôle exclusif, Discord, les alertes, le retour
/// casque d'OBS ou d'autres applications peuvent perdre le son.</item>
/// <item>Pour un streamer (ou un usage mixte) qui dépend du mixage, laisser le contrôle exclusif autorisé
/// expose à une coupure du son des autres applications ; le désactiver garantit le mixage.</item>
/// <item>La plupart des jeux utilisent de toute façon le mode partagé ; l'écart de latence est faible.</item>
/// </list>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucun gain de FPS n'est promis (cela concerne le son, pas l'image) ;
/// l'application ne modifie pas le réglage — elle oriente vers le panneau Son, de façon guidée et
/// réversible. L'entrée booléenne est toujours valide : pas d'état « inconnu ».</para>
/// </summary>
public static class AudioExclusiveModeAdvisor
{
    public static AudioExclusiveAdvice Advise(bool exclusiveControlAllowed, UsageScenario scenario)
    {
        bool needsMixing = scenario is UsageScenario.Streaming or UsageScenario.Mixed;

        if (!exclusiveControlAllowed)
        {
            var sharedAdvice = needsMixing
                ? "Le contrôle exclusif est désactivé : le son reste en mode partagé, donc le mixage (Discord, " +
                  "alertes, retour casque d'OBS) est garanti même quand un jeu tourne. Idéal pour le streaming. " +
                  "Aucune promesse de FPS."
                : "Le contrôle exclusif est désactivé : le son reste en mode partagé. C'est sans risque ; vous " +
                  "renoncez seulement à l'option de latence exclusive (marginale, et que peu de jeux utilisent). " +
                  "Aucune promesse de FPS.";
            return new AudioExclusiveAdvice(AudioExclusiveVerdict.SharedForMixing, exclusiveControlAllowed, false,
                sharedAdvice);
        }

        if (needsMixing)
        {
            return new AudioExclusiveAdvice(AudioExclusiveVerdict.MixingAtRisk, exclusiveControlAllowed, true,
                "Le contrôle exclusif est autorisé (défaut Windows) : une application qui le prend peut couper le " +
                "son des autres (Discord, alertes, retour casque d'OBS). Pour un usage streaming/mixte qui dépend " +
                "du mixage, envisager de décocher « Autoriser les applications à prendre le contrôle exclusif » " +
                "dans le panneau Son pour garantir le mixage. Guidé — l'application ne modifie pas le réglage. " +
                "Aucune promesse de FPS.");
        }

        return new AudioExclusiveAdvice(AudioExclusiveVerdict.DefaultFine, exclusiveControlAllowed, false,
            "Le contrôle exclusif est autorisé : c'est le défaut Windows et c'est adapté à un usage sans mixage. " +
            "La plupart des jeux utilisent le mode partagé de toute façon ; le mode exclusif peut réduire " +
            "marginalement la latence pour les applications qui l'emploient. Rien à changer. Aucune promesse de FPS.");
    }
}
