using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Bande radio du lien Wi-Fi.</summary>
public enum WifiBand
{
    /// <summary>2,4 GHz : portée élevée mais encombrée et sujette aux interférences.</summary>
    TwoPointFourGhz,
    /// <summary>5 GHz : bon compromis portée / latence pour le jeu.</summary>
    FiveGhz,
    /// <summary>6 GHz (Wi-Fi 6E) : la moins encombrée.</summary>
    SixGhz,
    /// <summary>Bande non déterminée.</summary>
    Unknown
}

/// <summary>Verdict sur la force du signal Wi-Fi (RSSI).</summary>
public enum WifiSignalVerdict { Strong, Adequate, Weak, VeryWeak }

/// <summary>
/// Conseil guidé sur la qualité d'un lien Wi-Fi EXISTANT à partir de sa force de signal (RSSI en dBm)
/// et de sa bande (spec fiches 82/83). Distinct de <see cref="ConnectionMediumAdvisor"/> (filaire vs
/// sans-fil) et de <see cref="NetworkLinkAdvisor"/> (débit/duplex d'un lien filaire) : ici on raisonne
/// sur la stabilité d'un Wi-Fi déjà en place.
///
/// <para><b>Honnêteté (fiche 00) :</b> le signal Wi-Fi agit sur la latence, la gigue et les pertes de
/// paquets — jamais directement sur les FPS. Conseil GUIDÉ : l'outil ne change aucun réglage radio,
/// ne bascule pas de bande, ne déconnecte aucune carte ; il explique quoi faire. Le relevé du RSSI et
/// de la bande est une étape Windows (🔲) ; cet avis ne raisonne que sur ce qu'on lui donne.</para>
/// </summary>
public static class WifiLinkAdvisor
{
    /// <summary>Au-dessus (plus proche de 0) : signal fort.</summary>
    public const int StrongMinDbm = -60;
    /// <summary>Entre ceci et <see cref="StrongMinDbm"/> : signal correct.</summary>
    public const int AdequateMinDbm = -67;
    /// <summary>Entre ceci et <see cref="AdequateMinDbm"/> : signal faible ; en dessous : très faible.</summary>
    public const int WeakMinDbm = -75;

    public static WifiLinkAdvice Advise(int rssiDbm, WifiBand band, UsageScenario scenario)
    {
        if (rssiDbm > 0 || rssiDbm < -100)
            throw new ArgumentOutOfRangeException(nameof(rssiDbm), rssiDbm,
                "Le RSSI doit être exprimé en dBm, entre -100 et 0.");

        var verdict = Classify(rssiDbm);
        bool demanding = scenario is UsageScenario.Competitive or UsageScenario.Streaming or UsageScenario.Mixed;
        bool signalProblem = verdict is WifiSignalVerdict.Weak or WifiSignalVerdict.VeryWeak;
        bool bandSwitchUseful = band == WifiBand.TwoPointFourGhz && demanding;
        bool changeRecommended = signalProblem || bandSwitchUseful;

        var parts = new List<string>();

        parts.Add(verdict switch
        {
            WifiSignalVerdict.Strong => $"Signal Wi-Fi fort ({rssiDbm} dBm) : bon pour une liaison sans fil.",
            WifiSignalVerdict.Adequate => $"Signal Wi-Fi correct ({rssiDbm} dBm) : utilisable ; surveillez la gigue aux heures chargées.",
            WifiSignalVerdict.Weak => $"Signal Wi-Fi faible ({rssiDbm} dBm) : latence et gigue irrégulières probables. Rapprochez-vous du point d'accès ou réduisez les obstacles.",
            _ => $"Signal Wi-Fi très faible ({rssiDbm} dBm) : pertes de paquets et pics de latence attendus. Rapprochez-vous nettement du point d'accès, ajoutez un répéteur/point d'accès, ou passez en filaire.",
        });

        parts.Add(band switch
        {
            WifiBand.TwoPointFourGhz when demanding =>
                "La bande 2,4 GHz est encombrée et sensible aux interférences ; si la carte et le point d'accès le permettent, préférez le 5 GHz (ou le 6 GHz) pour une latence plus régulière.",
            WifiBand.TwoPointFourGhz =>
                "La bande 2,4 GHz porte loin mais reste encombrée ; le 5 GHz est plus régulier si la portée le permet.",
            WifiBand.FiveGhz => "La bande 5 GHz est un bon choix pour la régularité de la latence.",
            WifiBand.SixGhz => "La bande 6 GHz (Wi-Fi 6E) est la moins encombrée, idéale pour la stabilité à courte portée.",
            _ => "Bande radio non déterminée.",
        });

        if (demanding)
            parts.Add("Pour le jeu compétitif ou le streaming, une connexion filaire (Ethernet) reste la plus stable.");

        parts.Add("Le signal Wi-Fi joue sur la latence, la gigue et les pertes de paquets, pas sur les FPS.");

        return new WifiLinkAdvice(verdict, band, rssiDbm, changeRecommended, string.Join(" ", parts));
    }

    private static WifiSignalVerdict Classify(int rssiDbm) =>
        rssiDbm >= StrongMinDbm ? WifiSignalVerdict.Strong :
        rssiDbm >= AdequateMinDbm ? WifiSignalVerdict.Adequate :
        rssiDbm >= WeakMinDbm ? WifiSignalVerdict.Weak :
        WifiSignalVerdict.VeryWeak;
}

/// <summary>Résultat de <see cref="WifiLinkAdvisor.Advise"/>. <see cref="Advice"/> est une phrase française prête à afficher.</summary>
public sealed record WifiLinkAdvice(
    WifiSignalVerdict Verdict,
    WifiBand Band,
    int RssiDbm,
    bool ChangeRecommended,
    string Advice);
