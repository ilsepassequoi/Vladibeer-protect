namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur les trames géantes (jumbo frames / MTU de la carte réseau).</summary>
public enum JumboFramesVerdict
{
    /// <summary>MTU non lu / inconnu.</summary>
    Unknown,
    /// <summary>MTU standard (≈1500) : le bon choix.</summary>
    StandardHealthy,
    /// <summary>Jumbo avec un vrai besoin de transfert LAN en masse : raisonnable.</summary>
    JumboForBulkLanReasonable,
    /// <summary>Jumbo sans besoin LAN : placebo pour le jeu, à reconsidérer.</summary>
    JumboNoLanUseReconsider
}

/// <summary>Bilan des trames géantes + conseil guidé.</summary>
public sealed record JumboFramesAdvice(
    JumboFramesVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, en anti-placebo, sur les TRAMES GÉANTES (jumbo frames, soit un MTU bien au-dessus de
/// 1500, souvent 9000) de la carte réseau, d'après le MTU courant et l'existence ou non d'un vrai besoin de
/// transfert LAN en masse (spec fiche 83/84 — carte réseau + règle de vérité fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Le MTU standard (≈1500) est le bon choix pour le jeu en ligne et l'usage internet courant.</item>
/// <item>Les trames géantes réduisent le surcoût par paquet sur les GROS transferts d'un réseau LOCAL (NAS,
/// copies de fichiers), mais n'apportent RIEN au jeu en ligne (petits paquets sensibles à la latence).</item>
/// <item>Pire, si un seul maillon du chemin ne les gère pas (le chemin internet reste en 1500), elles causent
/// de la fragmentation ou des coupures. Les activer « pour le jeu » est un placebo qui peut nuire.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; le sujet est le débit de gros transferts LAN vs
/// la fiabilité, pas la cadence. Le changement n'est suggéré que pour revenir au MTU standard quand des trames
/// géantes sont actives SANS besoin LAN. Distinct de l'algorithme de Nagle (regroupement de petits paquets),
/// de l'index de limitation réseau et d'IPv6/DNS. Réglage guidé (propriétés avancées de la carte réseau),
/// réversible ; l'application ne modifie rien.</para>
/// </summary>
public static class JumboFramesAdvisor
{
    /// <summary>MTU standard de référence (Ethernet).</summary>
    public const int StandardMtu = 1500;

    private const string Guidance =
        " Réglage guidé (propriétés avancées de la carte réseau), réversible ; l'application ne modifie rien. " +
        "Le sujet est le débit de gros transferts LAN vs la fiabilité, pas la cadence : aucune promesse de FPS.";

    public static JumboFramesAdvice Advise(int mtu, bool bulkLanUseCase)
    {
        if (mtu <= 0)
        {
            return new JumboFramesAdvice(JumboFramesVerdict.Unknown, false,
                "MTU inconnu : impossible de conseiller sans la valeur." + Guidance);
        }

        if (mtu <= StandardMtu)
        {
            return new JumboFramesAdvice(JumboFramesVerdict.StandardHealthy, false,
                "MTU standard (environ 1500) : c'est le bon choix pour le jeu en ligne et l'usage internet " +
                "courant. Rien a changer." + Guidance);
        }

        // Trames géantes (MTU > 1500)
        if (bulkLanUseCase)
        {
            return new JumboFramesAdvice(JumboFramesVerdict.JumboForBulkLanReasonable, false,
                "Trames géantes actives avec un besoin réel de transfert LAN en masse (NAS, grosses copies) : " +
                "c'est raisonnable, à condition que TOUT le chemin local (carte, switch, destination) les " +
                "gère. À savoir : elles n'apportent rien au jeu en ligne." + Guidance);
        }

        return new JumboFramesAdvice(JumboFramesVerdict.JumboNoLanUseReconsider, true,
            "Trames géantes actives sans besoin de transfert LAN en masse : c'est un placebo pour le jeu (qui " +
            "repose sur de petits paquets) et, si un maillon du chemin ne les gère pas, une source de " +
            "fragmentation ou de coupures. Revenez au MTU standard (1500) sauf besoin LAN précis." + Guidance);
    }
}
