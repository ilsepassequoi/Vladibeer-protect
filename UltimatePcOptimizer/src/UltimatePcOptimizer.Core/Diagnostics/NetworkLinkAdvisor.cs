namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>État du lien physique d'une carte réseau filaire.</summary>
public enum NetworkLinkVerdict
{
    /// <summary>Lien en semi-duplex : vrai problème (collisions, latence sous charge).</summary>
    HalfDuplexProblem,

    /// <summary>Débit de lien anormalement bas (10 Mbps) : câble/port probablement en cause.</summary>
    LowSpeed,

    /// <summary>Correct pour le jeu (100 Mbps full-duplex) ; le Gigabit sert surtout au débit.</summary>
    Acceptable,

    /// <summary>Lien optimal (Gigabit ou plus, full-duplex).</summary>
    Good
}

/// <summary>Résultat de <see cref="NetworkLinkAdvisor.Advise"/>.</summary>
/// <param name="Verdict">Semi-duplex / Débit bas / Correct / Optimal.</param>
/// <param name="LinkSpeedMbps">Débit de lien négocié (Mbps).</param>
/// <param name="FullDuplex">Vrai si le lien est en full-duplex.</param>
/// <param name="Advice">Explication honnête, guidée.</param>
public sealed record NetworkLinkAdvice(
    NetworkLinkVerdict Verdict,
    int LinkSpeedMbps,
    bool FullDuplex,
    string Advice);

/// <summary>
/// Évalue la santé du <b>lien physique</b> d'une carte réseau filaire (fiches 82/83). Honnête : pour
/// le jeu, c'est surtout le <b>semi-duplex</b> qui pose problème (collisions, latence sous charge) ;
/// le débit de lien (100 Mbps vs 1 Gbps) change surtout le <b>débit</b> (téléchargements, streaming),
/// pas la latence d'un jeu, tant qu'il reste au moins à 100 Mbps full-duplex. Un lien tombé à 10 Mbps
/// trahit généralement un câble ou un port défectueux.
///
/// <para>Logique pure et déterministe : elle raisonne sur un débit/duplex négociés lus ailleurs (côté
/// Windows 🔲) et ne change rien. Conseil <b>guidé</b> (vérifier câble/port, réglage de la carte) ;
/// aucune promesse de FPS. Le Wi-Fi, sans duplex au sens Ethernet, relève d'un autre conseil.</para>
/// </summary>
public static class NetworkLinkAdvisor
{
    /// <summary>Débit « Fast Ethernet » (Mbps) : seuil du correct pour la latence de jeu.</summary>
    public const int FastEthernetMbps = 100;

    /// <summary>Débit Gigabit (Mbps) : lien optimal.</summary>
    public const int GigabitMbps = 1000;

    /// <summary>Évalue un lien filaire.</summary>
    /// <param name="linkSpeedMbps">Débit de lien négocié en Mbps (&gt; 0).</param>
    /// <param name="fullDuplex">Vrai si le lien est en full-duplex.</param>
    public static NetworkLinkAdvice Advise(int linkSpeedMbps, bool fullDuplex)
    {
        if (linkSpeedMbps <= 0)
            throw new ArgumentOutOfRangeException(nameof(linkSpeedMbps), "Le débit de lien doit être strictement positif.");

        // Le semi-duplex prime : c'est le vrai drapeau rouge, quel que soit le débit.
        if (!fullDuplex)
        {
            return new NetworkLinkAdvice(
                NetworkLinkVerdict.HalfDuplexProblem,
                linkSpeedMbps,
                false,
                $"Lien en semi-duplex ({linkSpeedMbps} Mbps) : c'est un vrai problème — collisions et à-coups " +
                "de latence sous charge. Vérifiez le câble (au moins Cat 5e en bon état), le port du switch/box " +
                "et le réglage « Duplex » de la carte réseau (laissez-le sur négociation automatique). Sans lien " +
                "avec les FPS, mais pénalisant en ligne.");
        }

        NetworkLinkVerdict verdict =
            linkSpeedMbps < FastEthernetMbps ? NetworkLinkVerdict.LowSpeed
            : linkSpeedMbps < GigabitMbps ? NetworkLinkVerdict.Acceptable
            : NetworkLinkVerdict.Good;

        string advice = verdict switch
        {
            NetworkLinkVerdict.LowSpeed =>
                $"Lien à seulement {linkSpeedMbps} Mbps (full-duplex) : anormalement bas, souvent un câble " +
                "abîmé ou un port défectueux. Essayez un autre câble (Cat 5e/6) et un autre port. Pour le jeu, " +
                "la latence peut souffrir sous charge ; aucun effet sur les FPS.",
            NetworkLinkVerdict.Acceptable =>
                $"Lien à {linkSpeedMbps} Mbps full-duplex : suffisant pour la latence en jeu. Le Gigabit " +
                "apporterait surtout du débit (téléchargements, streaming local), pas moins de latence en jeu.",
            _ =>
                $"Lien à {linkSpeedMbps} Mbps full-duplex : optimal. Rien à faire."
        };

        return new NetworkLinkAdvice(verdict, linkSpeedMbps, true, advice);
    }
}
