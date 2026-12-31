namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>État global de la chaîne « sans déchirure et à faible latence ».</summary>
public enum TearFreeReadiness
{
    /// <summary>VRR active + V-Sync pilote en garde-fou + plafond : sans déchirure, faible latence.</summary>
    Ready,
    /// <summary>Une action concrète compléterait la configuration (activer la VRR ou la compléter).</summary>
    ActionWouldImprove,
    /// <summary>Pas de VRR matérielle : il ne reste qu'un arbitrage de préférence (déchirure vs latence).</summary>
    HardwareLimitedTradeoff
}

/// <summary>Bilan composite de la chaîne anti-déchirure.</summary>
public sealed record TearFreeReadinessAssessment(
    TearFreeReadiness Readiness,
    string PrimaryStep,
    string Summary);

/// <summary>
/// COMPOSE, sans rien recalculer, deux conseils déjà produits — la synchronisation adaptative
/// (<see cref="AdaptiveSyncAdvisor"/> : faut-il ACTIVER la VRR ?) et la V-Sync du pilote
/// (<see cref="VSyncAdvisor"/> : la config VRR est-elle complète, ou quel arbitrage sans VRR ?) — en UN
/// état lisible pour la chaîne « sans déchirure et à faible latence » (spec fiche 23/67 — affichage +
/// règle de vérité fiche 00). Les deux conseils doivent décrire la même machine.
///
/// <para>Logique : la VRR est l'étage fondateur (on l'active d'abord), puis la V-Sync du pilote complète la
/// config (plafond + garde-fou). D'où l'ordre de priorité de l'étape mise en avant :
/// <list type="number">
/// <item>Pas de VRR matérielle → arbitrage limité par le matériel ; l'étape reprend le conseil V-Sync (sans
/// VRR, V-Sync on = pas de déchirure mais latence ; off = latence minimale mais déchirure).</item>
/// <item>VRR prise en charge mais désactivée → activer la VRR d'abord (étape = conseil synchro adaptative).</item>
/// <item>VRR active mais config incomplète → compléter (plafond + V-Sync pilote en garde-fou ; étape =
/// conseil V-Sync).</item>
/// <item>Sinon → prêt : sans déchirure et à faible latence (étape = message V-Sync optimal).</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> l'étape mise en avant REPREND mot pour mot le conseil dominant déjà
/// vérifié (aucune promesse de FPS n'y est introduite) ; le résumé n'énumère que des verdicts. Rien n'est
/// modifié par l'application ; tout reste guidé et réversible. Ce rapport n'est pas un conseiller (il n'est
/// donc pas au garde-fou de catalogue), mais il porte son propre test anti-promesse de FPS.</para>
/// </summary>
public static class TearFreeReadinessReport
{
    public static TearFreeReadinessAssessment Evaluate(AdaptiveSyncAdvice adaptiveSync, VSyncAdvice vSync)
    {
        ArgumentNullException.ThrowIfNull(adaptiveSync);
        ArgumentNullException.ThrowIfNull(vSync);

        TearFreeReadiness readiness;
        string primaryStep;

        if (adaptiveSync.Verdict == AdaptiveSyncVerdict.NotSupported)
        {
            readiness = TearFreeReadiness.HardwareLimitedTradeoff;
            primaryStep = vSync.Advice;
        }
        else if (adaptiveSync.ChangeRecommended)
        {
            // VRR prise en charge mais désactivée : l'activer est l'étage fondateur.
            readiness = TearFreeReadiness.ActionWouldImprove;
            primaryStep = adaptiveSync.Advice;
        }
        else if (vSync.ChangeSuggested)
        {
            // VRR active mais config V-Sync/plafond à compléter.
            readiness = TearFreeReadiness.ActionWouldImprove;
            primaryStep = vSync.Advice;
        }
        else
        {
            readiness = TearFreeReadiness.Ready;
            primaryStep = vSync.Advice;
        }

        return new TearFreeReadinessAssessment(readiness, primaryStep, BuildSummary(adaptiveSync, vSync, readiness));
    }

    private static string BuildSummary(AdaptiveSyncAdvice adaptiveSync, VSyncAdvice vSync, TearFreeReadiness readiness)
    {
        string vrr = adaptiveSync.Verdict switch
        {
            AdaptiveSyncVerdict.NotSupported => "non prise en charge",
            AdaptiveSyncVerdict.EnableRecommended => "à activer",
            AdaptiveSyncVerdict.AlreadyEnabled => "active",
            _ => adaptiveSync.Verdict.ToString()
        };

        string sync = vSync.Verdict switch
        {
            VSyncVerdict.VrrOptimalCapPlusVsync => "config VRR optimale",
            VSyncVerdict.VrrAddCapAndVsyncBackstop => "config VRR à compléter",
            VSyncVerdict.NoVrrVsyncOffTearingTradeoff => "sans VRR, V-Sync off",
            VSyncVerdict.NoVrrVsyncOnLatencyTradeoff => "sans VRR, V-Sync on",
            _ => vSync.Verdict.ToString()
        };

        string overall = readiness switch
        {
            TearFreeReadiness.Ready => "prêt (sans déchirure, faible latence)",
            TearFreeReadiness.ActionWouldImprove => "une action améliorerait la chaîne",
            TearFreeReadiness.HardwareLimitedTradeoff => "limité par le matériel (arbitrage de préférence)",
            _ => readiness.ToString()
        };

        return $"Synchro adaptative : {vrr} · V-Sync : {sync} → {overall}.";
    }
}
