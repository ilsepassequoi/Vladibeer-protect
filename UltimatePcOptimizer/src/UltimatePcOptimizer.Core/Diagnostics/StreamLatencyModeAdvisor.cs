namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le mode de latence de la plateforme (faible latence vs normale).</summary>
public enum StreamLatencyModeVerdict
{
    /// <summary>Faible latence active et les spectateurs mettent en tampon : repasser en latence normale.</summary>
    DisableLowLatencyForBuffering,
    /// <summary>Faible latence active, interaction temps réel utile, pas de tampon : fait son office. À garder.</summary>
    LowLatencyFineInteractive,
    /// <summary>Faible latence active sans besoin de temps réel : correct, mais la normale donnerait plus de marge.</summary>
    LowLatencyOkButOptional,
    /// <summary>Latence normale, interaction temps réel utile, pas de tampon : envisager la faible latence.</summary>
    ConsiderLowLatencyForInteraction,
    /// <summary>Latence normale : tampon spectateur plus large, lecture plus résistante. Défaut sûr, à garder.</summary>
    NormalLatencyFineResilient
}

/// <summary>Bilan du mode de latence de la plateforme + conseil guidé.</summary>
public sealed record StreamLatencyModeAdvice(
    StreamLatencyModeVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le MODE DE LATENCE de la plateforme (p. ex. « faible latence » vs « latence normale »
/// côté Twitch/YouTube) — d'après que le mode faible latence soit actif, que l'INTERACTION en temps réel compte
/// (questions-réponses du chat, contenu réactif) et que des SPECTATEURS signalent de la mise en mémoire tampon —
/// spec fiches 76/78 (streaming) + règle de vérité fiche 00.
///
/// <para>Position honnête, sans dogme : le mode FAIBLE LATENCE réduit le décalage entre le streamer et les
/// spectateurs (bon pour l'interactivité), mais il laisse un TAMPON côté spectateur plus PETIT, donc une lecture
/// plus fragile sur les connexions instables (davantage de mise en tampon). La latence NORMALE donne un tampon
/// plus GRAND, une lecture plus résistante, au prix d'un décalage plus long. C'est un arbitrage immédiateté vs
/// robustesse de lecture, pas un réglage de performance.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — ce mode touche l'expérience des SPECTATEURS
/// (décalage et fluidité de lecture), pas la cadence du jeu. Ce levier est DISTINCT du délai de diffusion
/// anti-sniping (<see cref="StreamDelayAdvisor"/>, qui AJOUTE volontairement du décalage) et complète
/// <see cref="StreamHealthAdvisor"/>. Réglage guidé (tableau de bord de la plateforme / paramètres de flux),
/// réversible ; l'application ne modifie rien.</para>
/// </summary>
public static class StreamLatencyModeAdvisor
{
    private const string Guidance =
        " Réglage guidé (tableau de bord de la plateforme / paramètres de flux), réversible ; l'application ne " +
        "modifie rien. Ce mode touche l'expérience des spectateurs (décalage et fluidité de lecture), pas la " +
        "cadence du jeu : aucune promesse de FPS.";

    public static StreamLatencyModeAdvice Advise(
        bool lowLatencyModeOn,
        bool realTimeInteractionImportant,
        bool viewersReportBuffering)
    {
        if (lowLatencyModeOn)
        {
            if (viewersReportBuffering)
            {
                return new StreamLatencyModeAdvice(StreamLatencyModeVerdict.DisableLowLatencyForBuffering, true,
                    "Le mode faible latence est actif et des spectateurs signalent de la mise en mémoire tampon : " +
                    "le petit tampon de ce mode peine sur les connexions instables. Repassez en latence NORMALE " +
                    "pour offrir un tampon plus large et une lecture plus fluide, au prix d'un décalage un peu " +
                    "plus long." + Guidance);
            }

            return realTimeInteractionImportant
                ? new StreamLatencyModeAdvice(StreamLatencyModeVerdict.LowLatencyFineInteractive, false,
                    "Le mode faible latence est actif, l'interaction en temps réel compte (questions-réponses du " +
                    "chat) et aucun spectateur ne signale de tampon : il fait exactement son office. À garder." + Guidance)
                : new StreamLatencyModeAdvice(StreamLatencyModeVerdict.LowLatencyOkButOptional, false,
                    "Le mode faible latence est actif sans mise en tampon signalée, mais vous ne dépendez pas de " +
                    "l'interaction en temps réel : c'est correct à garder ; la latence normale donnerait aux " +
                    "spectateurs un peu plus de marge de tampon si vous préférez la robustesse à l'immédiateté." + Guidance);
        }

        return realTimeInteractionImportant && !viewersReportBuffering
            ? new StreamLatencyModeAdvice(StreamLatencyModeVerdict.ConsiderLowLatencyForInteraction, true,
                "Latence normale, l'interaction en temps réel compte et aucun problème de tampon n'est signalé : " +
                "envisagez d'activer la faible latence pour réduire le décalage lors des questions-réponses du " +
                "chat ; surveillez ensuite d'éventuelles mises en tampon chez les spectateurs." + Guidance)
            : new StreamLatencyModeAdvice(StreamLatencyModeVerdict.NormalLatencyFineResilient, false,
                "Latence normale : tampon spectateur plus large et lecture plus résistante. Sans réel besoin " +
                "d'interaction en temps réel (ou en présence de mise en tampon), c'est le défaut le plus sûr. " +
                "À garder." + Guidance);
    }
}
