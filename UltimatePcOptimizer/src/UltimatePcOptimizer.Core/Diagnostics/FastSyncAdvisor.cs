using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur Fast Sync (NVIDIA) / Enhanced Sync (AMD).</summary>
public enum FastSyncVerdict
{
    /// <summary>VRR active : Fast/Enhanced Sync redondant, de préférence désactivé.</summary>
    VrrPreferDisable,
    /// <summary>Sans VRR, pas assez de marge d'images : déconseillé (saccades).</summary>
    NoVrrInsufficientHeadroom,
    /// <summary>Sans VRR, grande marge, actuellement désactivé : option à essayer.</summary>
    NoVrrHighHeadroomOptional,
    /// <summary>Sans VRR, grande marge, activé : choix raisonnable (attention au micro-saccadement).</summary>
    EnabledHighHeadroomReasonable
}

/// <summary>Bilan de Fast Sync / Enhanced Sync + conseil guidé.</summary>
public sealed record FastSyncAdvice(
    FastSyncVerdict Verdict,
    bool ChangeSuggested,
    UsageScenario Scenario,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur FAST SYNC (NVIDIA) / ENHANCED SYNC (AMD) : un mode du pilote qui laisse le rendu
/// tourner SANS plafond puis n'affiche que l'image la plus récente terminée (les plus anciennes sont jetées),
/// offrant un rendu SANS déchirure et SANS la latence d'entrée du V-Sync classique (spec fiche 23/67 —
/// affichage + règle de vérité fiche 00).
///
/// <para>Complète le cluster de synchronisation : <see cref="AdaptiveSyncAdvisor"/> (VRR : G-Sync/FreeSync) et
/// <see cref="VSyncAdvisor"/> (V-Sync du pilote comme garde-fou). Ici il s'agit d'un mode DISTINCT, à réserver
/// aux cas SANS VRR.</para>
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Si la VRR est active, elle est la meilleure solution (sans déchirure, faible latence DANS sa plage) :
/// Fast/Enhanced Sync devient redondant et peut entrer en conflit → de préférence le laisser DÉSACTIVÉ et
/// s'appuyer sur la VRR (+ un plafond d'images).</item>
/// <item>Sans VRR, Fast/Enhanced Sync n'est propre que si le GPU rend un débit d'images BIEN AU-DESSUS de la
/// fréquence de l'écran ; sans cette marge, il saccade → déconseillé dans ce cas.</item>
/// <item>Avec une grande marge et sans VRR, c'est une OPTION valable (sans déchirure, latence plus faible que
/// le V-Sync classique), à surveiller pour un éventuel micro-saccadement de rythme d'images.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; cadré en déchirure/latence, jamais en nombre
/// d'images. Le changement n'est suggéré que pour DÉSACTIVER le mode quand il est inadapté (VRR présente, ou
/// marge insuffisante). Réglage guidé (panneau du pilote) ; l'application ne modifie rien. Le scénario n'ajuste
/// que la formulation.</para>
/// </summary>
public static class FastSyncAdvisor
{
    private const string Guidance =
        " Réglage guidé (panneau du pilote graphique : Fast Sync / Enhanced Sync), réversible ; l'application " +
        "ne modifie rien. Cadré en déchirure/latence, jamais en nombre d'images : aucune promesse de FPS.";

    public static FastSyncAdvice Advise(
        bool vrrActive, bool framerateWellAboveRefresh, bool fastSyncEnabled, UsageScenario scenario)
    {
        if (vrrActive)
        {
            return new FastSyncAdvice(FastSyncVerdict.VrrPreferDisable, fastSyncEnabled, scenario,
                "La synchronisation adaptative (VRR : G-Sync/FreeSync) est active : c'est la meilleure solution " +
                "sans déchirure et à faible latence dans sa plage. Fast Sync / Enhanced Sync y est redondant et " +
                "peut entrer en conflit — de préférence le laisser DÉSACTIVÉ et s'appuyer sur la VRR plus un " +
                "plafond d'images." + Guidance);
        }

        if (!framerateWellAboveRefresh)
        {
            return new FastSyncAdvice(FastSyncVerdict.NoVrrInsufficientHeadroom, fastSyncEnabled, scenario,
                "Sans VRR et sans grande marge d'images : Fast Sync / Enhanced Sync n'est propre que si le GPU " +
                "rend un débit d'images bien au-dessus de la fréquence de l'écran. Sans cette marge il saccade " +
                "— déconseillé ici (un plafond sous la fréquence avec V-Sync, ou le V-Sync désactivé, est plus " +
                "régulier)." + Guidance);
        }

        if (fastSyncEnabled)
        {
            return new FastSyncAdvice(FastSyncVerdict.EnabledHighHeadroomReasonable, false, scenario,
                "Sans VRR mais avec une grande marge d'images, Fast Sync / Enhanced Sync activé est un choix " +
                "raisonnable (sans déchirure, latence plus faible que le V-Sync classique). Surveillez un " +
                "éventuel micro-saccadement de rythme d'images." + Guidance);
        }

        string competitiveNote = scenario == UsageScenario.Competitive
            ? " En compétition sans VRR, c'est une option intéressante pour rester sans déchirure tout en " +
              "gardant une latence basse."
            : string.Empty;

        return new FastSyncAdvice(FastSyncVerdict.NoVrrHighHeadroomOptional, false, scenario,
            "Sans VRR et avec une grande marge d'images, Fast Sync / Enhanced Sync est une OPTION à essayer : " +
            "sans déchirure et latence plus faible que le V-Sync classique. À surveiller pour un éventuel " +
            "micro-saccadement." + competitiveNote + Guidance);
    }
}
