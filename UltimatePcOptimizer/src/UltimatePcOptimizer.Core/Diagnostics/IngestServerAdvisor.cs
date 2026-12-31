namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le choix du serveur d'ingestion (point d'envoi du flux).</summary>
public enum IngestServerVerdict
{
    /// <summary>Images réseau perdues avec un serveur épinglé non testé : tester et basculer vers le meilleur.</summary>
    TestAndSwitchServer,
    /// <summary>Images réseau perdues en sélection auto : tester et épingler le serveur le plus stable.</summary>
    PinTestedServerIfAutoDrops,
    /// <summary>Images perdues malgré le meilleur serveur testé : le problème est en amont du choix de serveur.</summary>
    DroppedFramesLookBeyondServer,
    /// <summary>Pas de perte mais serveur épinglé jamais vérifié : à comparer si des pertes apparaissent.</summary>
    VerifyPinnedServerNoSymptom,
    /// <summary>Pas de perte et sélection saine (auto ou testée) : rien à changer.</summary>
    ServerSelectionFine
}

/// <summary>Bilan du choix du serveur d'ingestion + conseil guidé.</summary>
public sealed record IngestServerAdvice(
    IngestServerVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le CHOIX DU SERVEUR D'INGESTION (le point d'envoi du flux, côté plateforme) — d'après
/// qu'OBS signale des IMAGES PERDUES au RÉSEAU, qu'un serveur soit ÉPINGLÉ manuellement (plutôt qu'en « auto »)
/// et qu'il ait été VÉRIFIÉ comme le meilleur (test de bande passante / Twitch Inspector) — spec fiches 76/78
/// (streaming) + règle de vérité fiche 00.
///
/// <para>Position honnête : le bon serveur d'ingestion réduit les IMAGES PERDUES dues à une mauvaise route
/// jusqu'à la plateforme. Mais le serveur le plus PROCHE sur la carte n'est pas toujours la meilleure route : le
/// vrai critère est le PING et la STABILITÉ mesurés (test de bande passante, Twitch Inspector, auto-config
/// d'OBS). La sélection « auto » est souvent correcte, mais peut tomber sur un nœud encombré ; un serveur
/// épinglé « à la main » (p. ex. resté d'un déplacement) peut au contraire être trop loin.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — choisir le bon serveur réduit les images
/// PERDUES à l'envoi, cela n'« ajoute » pas d'images par seconde au jeu. Si les pertes persistent malgré le
/// meilleur serveur, la cause est en amont (upload saturé, Wi-Fi, route FAI) : voir
/// <see cref="NetworkReadinessReport"/> et <see cref="StreamHealthAdvisor"/>. Réglage guidé (paramètres de flux
/// d'OBS/Streamlabs), réversible ; l'application ne modifie rien.</para>
/// </summary>
public static class IngestServerAdvisor
{
    private const string Guidance =
        " Réglage guidé (paramètres de flux d'OBS/Streamlabs), réversible ; l'application ne modifie rien. Le bon " +
        "serveur réduit les images perdues à l'envoi, il n'ajoute pas d'images au jeu : aucune promesse de FPS.";

    public static IngestServerAdvice Advise(
        bool networkDroppedFrames,
        bool serverManuallyPinned,
        bool serverTestedAsBest)
    {
        if (networkDroppedFrames)
        {
            if (!serverManuallyPinned)
            {
                return new IngestServerAdvice(IngestServerVerdict.PinTestedServerIfAutoDrops, true,
                    "Des images sont perdues au réseau alors que la sélection du serveur est en « auto » : l'auto " +
                    "peut tomber sur un nœud encombré. Lancez un test de bande passante (Twitch Inspector, " +
                    "auto-config d'OBS, outil de bande passante) et ÉPINGLEZ le serveur au ping le plus bas et le " +
                    "plus stable." + Guidance);
            }

            return serverTestedAsBest
                ? new IngestServerAdvice(IngestServerVerdict.DroppedFramesLookBeyondServer, false,
                    "Vous avez déjà épinglé le meilleur serveur testé et des images sont pourtant perdues : le " +
                    "problème est EN AMONT du choix de serveur (upload local saturé, Wi-Fi instable, route FAI). " +
                    "Baissez le débit et situez le goulot avec `NetworkReadinessReport` / `StreamHealthAdvisor`." + Guidance)
                : new IngestServerAdvice(IngestServerVerdict.TestAndSwitchServer, true,
                    "Des images sont perdues au réseau avec un serveur épinglé manuellement et jamais vérifié : " +
                    "le plus proche sur la carte n'est pas toujours la meilleure route. Lancez un test de bande " +
                    "passante et basculez vers le serveur au ping le plus bas et le plus stable." + Guidance);
        }

        return serverManuallyPinned && !serverTestedAsBest
            ? new IngestServerAdvice(IngestServerVerdict.VerifyPinnedServerNoSymptom, false,
                "Aucune image perdue pour l'instant, mais un serveur est épinglé manuellement sans avoir été " +
                "vérifié : rien à changer tant que tout va bien ; si des pertes apparaissent, comparez-le au " +
                "meilleur serveur par un test de bande passante." + Guidance)
            : new IngestServerAdvice(IngestServerVerdict.ServerSelectionFine, false,
                "Aucune image perdue au réseau et sélection de serveur saine (auto, ou serveur testé comme le " +
                "meilleur) : rien à changer côté serveur d'ingestion." + Guidance);
    }
}
