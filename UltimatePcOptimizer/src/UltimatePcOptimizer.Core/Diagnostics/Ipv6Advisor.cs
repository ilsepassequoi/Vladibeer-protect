namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur l'état d'IPv6 vis-à-vis du mythe « le désactiver baisse le ping ».</summary>
public enum Ipv6Verdict
{
    /// <summary>IPv6 activé (défaut) : à laisser.</summary>
    EnabledDefaultHealthy,
    /// <summary>IPv6 désactivé pour « gagner du ping » : placebo, à réactiver.</summary>
    DisabledPlaceboReenable
}

/// <summary>Bilan d'IPv6 + conseil guidé.</summary>
public sealed record Ipv6Advice(
    Ipv6Verdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, de façon anti-placebo, sur l'état d'IPv6 de la carte réseau, d'après qu'il est activé
/// ou non (spec fiche 00 — anti-placebo, thème réseau). Débunke le mythe répandu « désactiver IPv6 pour
/// baisser le ping en jeu ».
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Le ping en jeu dépend du routage et du FAI, PAS de la version du protocole IP : désactiver IPv6 ne
/// réduit pas la latence.</item>
/// <item>IPv6 est activé par défaut et attendu par Windows ; le désactiver peut au contraire gêner certaines
/// fonctions (réseau Xbox/jeu, Teredo pour du pair-à-pair, services qui le préfèrent).</item>
/// <item>Le désactiver n'est qu'une étape de dépannage étroite pour une mauvaise configuration précise, pas
/// une optimisation. En règle générale : le laisser activé.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; le sujet est la LATENCE réseau et la
/// compatibilité, jamais la cadence. Distinct de <see cref="DnsResolverAdvisor"/> (résolution de noms) et du
/// conseil sur l'algorithme de Nagle. Le changement n'est suggéré que lorsque IPv6 a été désactivé. Réglage
/// guidé (propriétés de la carte réseau, administrateur, réversible) ; l'application ne modifie rien. Entrée
/// booléenne toujours valide.</para>
/// </summary>
public static class Ipv6Advisor
{
    private const string Guidance =
        " Réglage guidé (propriétés de la carte réseau, administrateur, réversible) ; l'application ne modifie " +
        "rien. Le sujet est la latence/compatibilité, pas la cadence : aucune promesse de FPS.";

    public static Ipv6Advice Advise(bool ipv6Enabled)
    {
        if (ipv6Enabled)
        {
            return new Ipv6Advice(Ipv6Verdict.EnabledDefaultHealthy, false,
                "IPv6 est activé (le défaut de Windows) : c'est le bon état. Le ping en jeu dépend du routage " +
                "et du FAI, pas de la version du protocole IP — il n'y a rien à désactiver ici." + Guidance);
        }

        return new Ipv6Advice(Ipv6Verdict.DisabledPlaceboReenable, true,
            "IPv6 est désactivé. Si c'était pour « gagner du ping », c'est un placebo : la latence dépend du " +
            "routage et du FAI, pas de la version du protocole IP. Le désactiver peut même gêner certaines " +
            "fonctions (réseau Xbox/jeu, pair-à-pair, services qui préfèrent IPv6). Réactivez-le, sauf besoin " +
            "de dépannage précis." + Guidance);
    }
}
