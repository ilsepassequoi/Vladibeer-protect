namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le choix de la région / du serveur en ligne.</summary>
public enum ServerRegionVerdict
{
    /// <summary>Ping correct : laisser la région (la sélection auto est généralement bonne).</summary>
    PingFineNoChange,
    /// <summary>Ping élevé et pas sur la région la plus proche : sélectionner la plus proche.</summary>
    SwitchToNearest,
    /// <summary>Ping élevé mais déjà sur la plus proche : la région n'est pas en cause.</summary>
    NearestButHighPingLookElsewhere
}

/// <summary>Bilan du choix de région + conseil guidé.</summary>
public sealed record ServerRegionAdvice(
    ServerRegionVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, piloté par le SYMPTÔME, sur le CHOIX de la RÉGION / du centre de données du serveur en
/// ligne, d'après un ping élevé ou du « rubber-banding » observé et le fait d'être déjà connecté à la région
/// géographiquement la plus proche (spec fiche 82/83 — réseau + règle de vérité fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>La région du serveur fixe la distance réseau, donc le PING de base : plus le centre de données est
/// proche, plus le ping et la réactivité en ligne sont bons.</item>
/// <item>La sélection automatique est généralement correcte, mais elle peut se tromper, et rejoindre le
/// groupe d'un ami peut vous placer sur une région lointaine.</item>
/// <item>Cela concerne le PING / la réactivité en ligne, PAS les FPS : changer de région ne modifie pas la
/// cadence produite par la machine.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS. Piloté par le symptôme : sans ping élevé, on ne
/// « chasse » pas une meilleure région. Guidé (menu du jeu) ; l'application ne modifie rien. Distinct de
/// <see cref="NatTypeAdvisor"/> (joignabilité/matchmaking) et de <see cref="ConnectionMediumAdvisor"/>
/// (support de connexion, filaire vs sans-fil) — ici la distance au serveur.</para>
/// </summary>
public static class ServerRegionAdvisor
{
    private const string Guidance =
        " Réglage guidé (menu du jeu) ; l'application ne modifie rien. Cela concerne le ping / la réactivité en " +
        "ligne, pas la cadence : aucune promesse de FPS.";

    public static ServerRegionAdvice Advise(bool highPingOrRubberbandingObserved, bool onNearestRegion)
    {
        if (!highPingOrRubberbandingObserved)
        {
            return new ServerRegionAdvice(ServerRegionVerdict.PingFineNoChange, false,
                "Ping correct : laissez la région telle quelle. La sélection automatique est généralement " +
                "bonne ; ne « chassez » pas une meilleure région sans symptôme." + Guidance);
        }

        if (!onNearestRegion)
        {
            return new ServerRegionAdvice(ServerRegionVerdict.SwitchToNearest, true,
                "Ping élevé / rubber-banding et vous n'êtes pas sur la région la plus proche : sélectionnez " +
                "manuellement la région la plus proche (au plus faible ping). La sélection auto ou le fait de " +
                "suivre le groupe d'un ami peut vous avoir placé sur une région lointaine." + Guidance);
        }

        return new ServerRegionAdvice(ServerRegionVerdict.NearestButHighPingLookElsewhere, false,
            "Ping élevé alors que vous êtes déjà sur la région la plus proche : la région n'est pas en cause. " +
            "Regardez votre connexion (filaire plutôt que Wi-Fi, saturation/bufferbloat, routage du FAI) ou " +
            "l'état des serveurs du jeu." + Guidance);
    }
}
