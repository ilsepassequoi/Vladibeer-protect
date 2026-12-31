namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le délai de diffusion (broadcast delay) du flux.</summary>
public enum StreamDelayVerdict
{
    /// <summary>Jeu compétitif à risque de stream sniping sans délai : ajouter un délai de diffusion.</summary>
    AddDelayForSnipingProtection,
    /// <summary>Délai actif en compétitif : protège du sniping. À garder (interactivité réduite assumée).</summary>
    DelayProtectingKeep,
    /// <summary>Pas de risque de sniping, interactivité importante, mais délai actif : l'enlever pour la réactivité.</summary>
    RemoveDelayForInteractivity,
    /// <summary>Délai actif sans risque de sniping ni besoin de temps réel : sans grande conséquence, optionnel.</summary>
    DelayHarmlessOptional,
    /// <summary>Pas de délai et pas de risque de sniping : défaut réactif pour un stream interactif. À garder.</summary>
    NoDelayFineInteractive
}

/// <summary>Bilan du délai de diffusion + conseil guidé.</summary>
public sealed record StreamDelayAdvice(
    StreamDelayVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le DÉLAI DE DIFFUSION (broadcast delay) du flux — d'après un risque de STREAM SNIPING
/// (jeu compétitif / classé où des adversaires peuvent regarder le direct pour connaître votre position), la
/// présence d'un délai configuré, et l'importance de l'INTERACTIVITÉ en temps réel avec les spectateurs — spec
/// fiches 76/78 (streaming) + règle de vérité fiche 00.
///
/// <para>Position honnête, sans dogme : un délai de diffusion PROTÈGE du stream sniping (les adversaires ne
/// voient votre position qu'avec retard, trop tard pour agir), mais il AJOUTE de la latence à TOUTE interaction
/// avec les spectateurs (chat, réactions). C'est un arbitrage protection vs interactivité, décidé par le
/// contexte : utile en compétitif, pénalisant pour un stream « just chatting » ou collaboratif. Ce n'est pas un
/// réglage de performance.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — le délai ne touche ni la cadence du jeu ni celle
/// du flux, seulement le décalage entre l'action et sa diffusion. Le « mode faible latence » de la plateforme
/// est le levier inverse (réduire le décalage pour l'interactivité) et ne protège pas du sniping. Réglage guidé
/// (paramètres de flux d'OBS/Streamlabs ou du tableau de bord de la plateforme), réversible ; l'application ne
/// modifie rien.</para>
/// </summary>
public static class StreamDelayAdvisor
{
    private const string Guidance =
        " Réglage guidé (paramètres de flux d'OBS/Streamlabs ou tableau de bord de la plateforme), réversible ; " +
        "l'application ne modifie rien. Le délai ne touche pas la cadence, seulement le décalage de diffusion : " +
        "aucune promesse de FPS.";

    public static StreamDelayAdvice Advise(
        bool competitiveSnipingRisk,
        bool delayEnabled,
        bool interactivityImportant)
    {
        if (competitiveSnipingRisk)
        {
            return delayEnabled
                ? new StreamDelayAdvice(StreamDelayVerdict.DelayProtectingKeep, false,
                    "Un délai de diffusion est actif en contexte compétitif : il protège du stream sniping (vos " +
                    "adversaires ne voient votre position qu'avec retard). À garder ; l'interactivité réduite avec " +
                    "le chat est le prix assumé de cette protection." + Guidance)
                : new StreamDelayAdvice(StreamDelayVerdict.AddDelayForSnipingProtection, true,
                    "Jeu compétitif avec risque de stream sniping et aucun délai de diffusion : ajoutez un délai " +
                    "(quelques minutes) pour que des adversaires ne puissent pas agir sur votre position en " +
                    "direct. Le « mode faible latence » de la plateforme réduit le décalage de base ; le délai " +
                    "manuel s'ajoute par-dessus." + Guidance);
        }

        if (!delayEnabled)
        {
            return new StreamDelayAdvice(StreamDelayVerdict.NoDelayFineInteractive, false,
                "Aucun délai de diffusion et aucun risque de sniping : c'est le défaut réactif, adapté à un " +
                "stream interactif (chat en temps réel). Rien à changer." + Guidance);
        }

        return interactivityImportant
            ? new StreamDelayAdvice(StreamDelayVerdict.RemoveDelayForInteractivity, true,
                "Un délai de diffusion est actif alors qu'il n'y a pas de risque de sniping et que l'interaction " +
                "en temps réel compte : ce délai ajoute de la latence au chat sans bénéfice protecteur ici. " +
                "Enlevez-le (ou réduisez-le) pour retrouver de la réactivité avec les spectateurs." + Guidance)
            : new StreamDelayAdvice(StreamDelayVerdict.DelayHarmlessOptional, false,
                "Un délai de diffusion est actif sans risque de sniping, mais l'interaction en temps réel n'est " +
                "pas un enjeu pour vous : ce délai ne porte pas à conséquence. À garder ou enlever selon votre " +
                "préférence, sans urgence." + Guidance);
    }
}
