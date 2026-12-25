using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur la V-Sync au niveau du pilote, selon l'état VRR et un plafond d'images.</summary>
public enum VSyncVerdict
{
    /// <summary>VRR + plafond sous la fréquence max + V-Sync pilote active : configuration optimale.</summary>
    VrrOptimalCapPlusVsync,
    /// <summary>VRR mais plafond manquant ou V-Sync pilote absente : compléter la config sans déchirure.</summary>
    VrrAddCapAndVsyncBackstop,
    /// <summary>Sans VRR, V-Sync désactivée : latence minimale mais déchirure (arbitrage).</summary>
    NoVrrVsyncOffTearingTradeoff,
    /// <summary>Sans VRR, V-Sync activée : pas de déchirure mais latence ajoutée (arbitrage).</summary>
    NoVrrVsyncOnLatencyTradeoff
}

/// <summary>Bilan de la V-Sync + conseil guidé.</summary>
public sealed record VSyncAdvice(
    VSyncVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la V-SYNC AU NIVEAU DU PILOTE, en fonction de l'état de la synchronisation adaptative
/// (VRR : G-Sync/FreeSync) et de la présence d'un plafond d'images sous la fréquence max de l'écran (spec
/// fiche 23/67 — affichage + règle de vérité fiche 00). Complète deux éléments existants :
/// <c>AdaptiveSyncAdvisor</c> (ACTIVER la VRR) et <c>GameRenderModeRule</c> (désactiver la V-Sync INTÉGRÉE au
/// jeu). Ici on parle de la V-Sync du PILOTE, utilisée comme simple plafond anti-déchirure quand la VRR est
/// active ; la V-Sync intégrée au jeu, elle, reste désactivée (cf. <c>GameRenderModeRule</c>).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Config sans déchirure et à faible latence avec VRR = plafonner les images quelques unités sous la
/// fréquence max ET activer la V-Sync du PILOTE comme garde-fou de plafond. Le plafond gardant le flux DANS
/// la fenêtre VRR, la V-Sync pilote n'agit qu'en butée haute, avec une latence négligeable.</item>
/// <item>Sans VRR, c'est un VRAI arbitrage : V-Sync désactivée = latence minimale mais déchirure ; V-Sync
/// activée = pas de déchirure mais latence ajoutée (et chute marquée des images en cas de manqué sans triple
/// buffering). On l'annonce comme une préférence, pas comme un réglage « gratuit ».</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS chiffrée ; cadré en déchirure/latence, pas en
/// nombre d'images. Le changement n'est suggéré que pour COMPLÉTER une config VRR incomplète ; les cas sans
/// VRR sont des préférences assumées (pas de changement imposé). Réglages guidés (V-Sync du pilote, plafond
/// d'images, limiteur intégré/Reflex) ; l'application ne modifie rien, elle oriente. Le scénario n'ajuste que
/// la formulation.</para>
/// </summary>
public static class VSyncAdvisor
{
    private const string Guidance =
        " Réglages guidés (V-Sync du pilote, plafond d'images, limiteur intégré/Reflex) ; l'application ne " +
        "modifie rien, elle oriente. Aucune promesse de FPS.";

    public static VSyncAdvice Advise(
        bool vrrActive, bool driverVsyncEnabled, bool frameRateCappedBelowRefresh, UsageScenario scenario)
    {
        if (vrrActive)
        {
            if (driverVsyncEnabled && frameRateCappedBelowRefresh)
            {
                return new VSyncAdvice(VSyncVerdict.VrrOptimalCapPlusVsync, false,
                    "Configuration VRR optimale : plafond d'images sous la fréquence max + V-Sync du pilote en " +
                    "garde-fou. Vous êtes sans déchirure et à faible latence ; la V-Sync intégrée au jeu doit " +
                    "rester désactivée (cf. mode de rendu). Rien à changer." + Guidance);
            }

            string missing = !frameRateCappedBelowRefresh && !driverVsyncEnabled
                ? "le plafond d'images ET la V-Sync du pilote manquent"
                : !frameRateCappedBelowRefresh
                    ? "le plafond d'images manque"
                    : "la V-Sync du pilote est désactivée";
            return new VSyncAdvice(VSyncVerdict.VrrAddCapAndVsyncBackstop, true,
                $"La VRR est active mais {missing}. Pour une image sans déchirure et à faible latence, plafonnez " +
                "les images quelques unités sous la fréquence max ET activez la V-Sync du PILOTE en garde-fou de " +
                "plafond (latence négligeable car le plafond garde le flux dans la fenêtre VRR). Laissez la " +
                "V-Sync intégrée au jeu désactivée." + Guidance);
        }

        string compNote = scenario is UsageScenario.Competitive or UsageScenario.Mixed
            ? " En compétition, la latence prime souvent sur la déchirure."
            : string.Empty;

        if (driverVsyncEnabled)
        {
            return new VSyncAdvice(VSyncVerdict.NoVrrVsyncOnLatencyTradeoff, false,
                "Sans VRR, V-Sync activée : pas de déchirure, mais une latence d'entrée ajoutée (et une chute " +
                "marquée des images en cas de manqué sans triple buffering). C'est un arbitrage de préférence ; " +
                "pour viser la latence, envisagez de la désactiver ou d'activer la VRR (cf. synchro adaptative) " +
                "avec un plafond." + compNote + Guidance);
        }

        return new VSyncAdvice(VSyncVerdict.NoVrrVsyncOffTearingTradeoff, false,
            "Sans VRR, V-Sync désactivée : latence minimale, mais déchirure visible. Beaucoup de joueurs " +
            "compétitifs l'acceptent ; si la déchirure vous gêne, activez la VRR (cf. synchro adaptative) avec " +
            "un plafond d'images, ou la V-Sync en acceptant un peu de latence. C'est un arbitrage de " +
            "préférence." + compNote + Guidance);
    }
}
