namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Endroit où un plafond de FPS est appliqué.</summary>
public enum FrameCapLocation
{
    /// <summary>Limiteur intégré au jeu.</summary>
    InGameLimiter,
    /// <summary>Limiteur externe (p. ex. RTSS).</summary>
    ExternalLimiter,
    /// <summary>Limiteur du pilote GPU / panneau de configuration.</summary>
    DriverLimiter
}

/// <summary>Verdict sur l'endroit où placer le plafond de FPS (latence).</summary>
public enum FrameCapMethodVerdict
{
    /// <summary>Aucun plafond actif : pas d'endroit à choisir ici.</summary>
    NoCapNoMethod,
    /// <summary>Plafond dans le jeu : latence la plus basse des méthodes manuelles. À garder.</summary>
    InGameLowestLatencyKeep,
    /// <summary>Plafond externe (RTSS) : très régulier mais ~1 image de latence en plus. Compromis assumé.</summary>
    ExternalConsistentTradeoff,
    /// <summary>Plafond dans le pilote : en général pas le meilleur pour la latence. Préférer le jeu ou RTSS.</summary>
    DriverCapPreferInGameOrExternal
}

/// <summary>Bilan de la méthode de plafonnement des FPS + conseil guidé.</summary>
public sealed record FrameCapMethodAdvice(
    FrameCapMethodVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur l'ENDROIT où appliquer un plafond de FPS déjà décidé — limiteur INTÉGRÉ au jeu,
/// limiteur EXTERNE (type RTSS) ou limiteur du PILOTE/panneau — du point de vue de la LATENCE d'entrée (spec
/// fiches 53/55/56 — synchronisation/latence + règle de vérité fiche 00). Distinct de la décision de PLAFONNER
/// (et à quelle valeur), qui relève du conseiller de plafond de FPS et de la synchro VRR, et des technologies de
/// latence dynamique (NVIDIA Reflex / AMD Anti-Lag).
///
/// <para>Repères honnêtes (d'après les mesures publiques de latence, qui varient selon le jeu) :
/// <list type="bullet">
/// <item>Le limiteur INTÉGRÉ au jeu donne en général la latence la plus basse des méthodes manuelles.</item>
/// <item>Le limiteur EXTERNE (RTSS) offre le rythme d'images le plus régulier, mais ajoute typiquement ~1 image
/// de latence : compromis assumé selon qu'on privilégie la latence ou la régularité.</item>
/// <item>Le limiteur du PILOTE/panneau est un repli correct mais, en général, pas le meilleur pour la latence —
/// préférer le jeu ou RTSS.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — on ne change pas la cadence, on choisit OÙ vit le
/// plafond pour la latence ; les écarts varient selon le jeu, d'où un ton prudent et un seul cas signalé (le
/// pilote). Si une techno de latence dynamique (Reflex / Anti-Lag) est disponible, elle gère cap + rythme mieux
/// qu'un plafond manuel (voir les conseillers dédiés). Réglage guidé (là où le plafond est posé), réversible ;
/// l'application ne modifie rien.</para>
/// </summary>
public static class FrameCapMethodAdvisor
{
    private const string Guidance =
        " Réglage guidé (là où le plafond est posé : jeu / RTSS / pilote), réversible ; l'application ne modifie " +
        "rien. On choisit OÙ vit le plafond pour la latence, on ne change pas la cadence : aucune promesse de FPS.";

    public static FrameCapMethodAdvice Advise(bool fpsCapInUse, FrameCapLocation location)
    {
        if (!fpsCapInUse)
        {
            return new FrameCapMethodAdvice(FrameCapMethodVerdict.NoCapNoMethod, false,
                "Aucun plafond de FPS n'est actif : il n'y a pas d'endroit à choisir ici. La décision de " +
                "plafonner (et à quelle valeur) relève du conseiller de plafond de FPS et de la synchro VRR ; " +
                "une techno de latence dynamique (Reflex / Anti-Lag) gère la latence sans plafond manuel." + Guidance);
        }

        switch (location)
        {
            case FrameCapLocation.InGameLimiter:
                return new FrameCapMethodAdvice(FrameCapMethodVerdict.InGameLowestLatencyKeep, false,
                    "Le plafond est posé dans le limiteur INTÉGRÉ au jeu : c'est en général la latence la plus " +
                    "basse des méthodes manuelles. À garder ; si le rythme d'images est irrégulier, un limiteur " +
                    "externe comme RTSS échange un peu de latence contre un rythme plus régulier." + Guidance);

            case FrameCapLocation.ExternalLimiter:
                return new FrameCapMethodAdvice(FrameCapMethodVerdict.ExternalConsistentTradeoff, false,
                    "Le plafond est posé dans un limiteur EXTERNE (type RTSS) : rythme d'images très régulier, " +
                    "mais typiquement ~1 image de latence en plus que le limiteur du jeu. Compromis assumé : si " +
                    "la latence prime et que le jeu a un limiteur fiable, essayez de le poser dans le jeu ; si " +
                    "vous tenez au rythme le plus stable, gardez-le ici." + Guidance);

            default: // DriverLimiter
                return new FrameCapMethodAdvice(FrameCapMethodVerdict.DriverCapPreferInGameOrExternal, true,
                    "Le plafond est posé dans le PILOTE GPU / panneau de configuration : en général ce n'est pas " +
                    "le meilleur pour la latence (les mesures varient selon le jeu). Préférez le limiteur intégré " +
                    "au jeu (latence la plus basse) ou un limiteur externe comme RTSS (rythme le plus régulier)." + Guidance);
        }
    }
}
