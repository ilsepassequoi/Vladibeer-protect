namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict global sur le profil multimédia MMCSS (clé SystemProfile).</summary>
public enum MmcssProfileReadiness
{
    /// <summary>Sain : les deux valeurs sont à leurs défauts.</summary>
    Clean,
    /// <summary>Retouché mais sans risque : valeur(s) non standard, placebo/marginal.</summary>
    MinorTweaksPresent,
    /// <summary>À revoir : au moins une valeur risquée ou anormale à restaurer.</summary>
    NeedsAttention
}

/// <summary>Synthèse du profil multimédia MMCSS + l'action la plus utile.</summary>
public sealed record MmcssProfileResult(
    MmcssProfileReadiness Readiness,
    MmcssResponsivenessVerdict ResponsivenessVerdict,
    NetworkThrottlingVerdict NetworkThrottlingVerdict,
    string PrimaryStep,
    string Summary);

/// <summary>
/// Compose PUREMENT les deux conseillers anti-placebo qui portent sur la MÊME clé de registre — le profil
/// multimédia MMCSS, HKLM\...\Multimedia\SystemProfile : <see cref="MmcssResponsivenessAdvisor"/>
/// (valeur <c>SystemResponsiveness</c>) et <see cref="NetworkThrottlingIndexAdvisor"/> (valeur
/// <c>NetworkThrottlingIndex</c>) — en UN état « ce profil a-t-il été bricolé ? » et UNE action prioritaire,
/// à l'image de <see cref="NetworkReadinessReport"/>. Ces deux valeurs sont les cibles classiques des
/// « optimiseurs » sur cette clé ; les regrouper évite à l'utilisateur de lire deux verdicts séparés. Ce
/// rapport ne recalcule rien : il reçoit les deux conseils déjà produits et les agrège.
///
/// <para><b>Honnêteté (fiche 00) :</b> l'état suit la valeur la PLUS préoccupante (une mise à 0 risquée de
/// SystemResponsiveness, ou un NetworkThrottlingIndex sous le défaut, suffit à faire basculer « à revoir »,
/// même si l'autre est au vert) ; l'étape prioritaire REPREND mot pour mot le conseil du sous-axe dominant
/// (aucune nouvelle affirmation) ; en cas d'égalité de gravité, SystemResponsiveness prime car son cas
/// risqué a une conséquence concrète (craquements audio). Aucune de ces valeurs n'augmente les FPS — elles
/// concernent la réserve CPU et le traitement des paquets réseau pendant la lecture multimédia. Aucune action
/// n'est appliquée (réglages laissés à l'utilisateur, registre HKLM administrateur).</para>
/// </summary>
public static class MmcssProfileReport
{
    public static MmcssProfileResult Evaluate(
        MmcssResponsivenessAdvice responsiveness,
        NetworkThrottlingIndexAdvice networkThrottling)
    {
        ArgumentNullException.ThrowIfNull(responsiveness);
        ArgumentNullException.ThrowIfNull(networkThrottling);

        int respRank = responsiveness.Verdict switch
        {
            MmcssResponsivenessVerdict.DefaultHealthy => 0,
            MmcssResponsivenessVerdict.LoweredModestly => 1,
            _ => 2 // SetToZeroRisky, UnusualValue
        };
        int netRank = networkThrottling.Verdict switch
        {
            NetworkThrottlingVerdict.DefaultHealthy => 0,
            NetworkThrottlingVerdict.DisabledPlacebo => 1,
            NetworkThrottlingVerdict.RaisedModestly => 1,
            _ => 2 // LoweredBelowDefault, OutOfRange
        };

        int worst = Math.Max(respRank, netRank);
        var readiness = worst switch
        {
            0 => MmcssProfileReadiness.Clean,
            1 => MmcssProfileReadiness.MinorTweaksPresent,
            _ => MmcssProfileReadiness.NeedsAttention
        };

        // Valeur dominante → une seule étape prioritaire, reprise du conseil concerné.
        // À gravité égale, SystemResponsiveness prime (conséquence audio concrète du cas risqué).
        string step;
        if (worst == 0)
            step = "Rien à faire : les deux valeurs du profil multimédia (SystemResponsiveness et " +
                "NetworkThrottlingIndex) sont à leurs défauts sains. Ne les passez pas à 0 ni à 0xFFFFFFFF " +
                "« pour la perf » — elles n'augmentent pas les images par seconde.";
        else if (respRank >= netRank)
            step = responsiveness.Advice;
        else
            step = networkThrottling.Advice;

        return new MmcssProfileResult(readiness, responsiveness.Verdict, networkThrottling.Verdict, step,
            BuildSummary(readiness, responsiveness.Verdict, networkThrottling.Verdict));
    }

    private static string BuildSummary(
        MmcssProfileReadiness readiness,
        MmcssResponsivenessVerdict responsiveness,
        NetworkThrottlingVerdict networkThrottling)
    {
        var verdict = readiness switch
        {
            MmcssProfileReadiness.Clean => "Profil multimédia sain",
            MmcssProfileReadiness.MinorTweaksPresent => "Profil multimédia retouché (mineur)",
            _ => "Profil multimédia à revoir"
        };
        return $"{verdict} : SystemResponsiveness {responsiveness}, NetworkThrottlingIndex {networkThrottling}. " +
            "Le verdict suit la valeur la plus préoccupante. Ces réglages n'augmentent pas les FPS — ils " +
            "concernent la réserve CPU et le traitement réseau pendant la lecture multimédia.";
    }
}
