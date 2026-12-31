namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur les atténuations CPU (Spectre / Meltdown / MDS).</summary>
public enum CpuMitigationsVerdict
{
    /// <summary>Atténuations activées (défaut) : à garder, elles protègent de failles réelles.</summary>
    EnabledKeepForSecurity,
    /// <summary>Désactivées sur un CPU avec correctifs matériels : gain faible, réactiver recommandé.</summary>
    DisabledReenableLittleGain,
    /// <summary>Désactivées sur un CPU plus ancien : vrai compromis, réactivation recommandée par défaut.</summary>
    DisabledTradeoffReenableRecommended
}

/// <summary>Bilan des atténuations CPU + conseil guidé.</summary>
public sealed record CpuMitigationsAdvice(
    CpuMitigationsVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur les ATTÉNUATIONS CPU contre les failles d'exécution spéculative (Spectre,
/// Meltdown, MDS…) — défenses de l'OS et du microcode — selon qu'elles soient désactivées (par un override
/// type `FeatureSettingsOverride`) et que le CPU dispose de correctifs matériels (spec fiche 22 —
/// durcissement/sécurité + règle de vérité fiche 00).
///
/// <para>Position honnête, à biais SÉCURITÉ (comme pour l'intégrité mémoire) : désactiver ces atténuations
/// peut récupérer un peu de performance CPU, mais expose la machine à des vulnérabilités RÉELLES et
/// documentées.
/// <list type="bullet">
/// <item>Sur un CPU récent doté de correctifs matériels, l'impact des atténuations est faible : le gain à les
/// couper est minime alors que la sécurité baisse — on recommande de les réactiver (défaut).</item>
/// <item>Sur un CPU plus ancien, couper peut rendre un peu de CPU, mais c'est un vrai compromis : par défaut
/// on recommande de garder la sécurité ; ne les laisser coupées que comme choix délibéré et informé, sur une
/// machine non sensible et hors ligne.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — c'est un arbitrage SÉCURITÉ contre
/// performance, pas un réglage de cadence, et le gain en jeu est en général faible. Réglage système
/// administrateur (registre `FeatureSettingsOverride`), guidé et réversible ; l'application ne modifie rien,
/// et ne recommande JAMAIS de désactiver par défaut. Même famille sécurité/performance que
/// <see cref="MemoryIntegrityAdvisor"/> et <see cref="SecureBootGamingAdvisor"/>.</para>
/// </summary>
public static class CpuMitigationsAdvisor
{
    private const string Guidance =
        " Réglage système administrateur (registre FeatureSettingsOverride), guidé et réversible ; " +
        "l'application ne modifie rien. Arbitrage sécurité contre performance, pas de cadence : aucune " +
        "promesse de FPS.";

    public static CpuMitigationsAdvice Advise(bool mitigationsDisabled, bool modernCpuWithHardwareFixes)
    {
        if (!mitigationsDisabled)
        {
            return new CpuMitigationsAdvice(CpuMitigationsVerdict.EnabledKeepForSecurity, false,
                "Les atténuations CPU (Spectre/Meltdown/MDS) sont activées, comme il se doit : elles " +
                "protègent de failles réelles et documentées. Sur un CPU moderne leur coût est faible — " +
                "gardez-les activées." + Guidance);
        }

        if (modernCpuWithHardwareFixes)
        {
            return new CpuMitigationsAdvice(CpuMitigationsVerdict.DisabledReenableLittleGain, true,
                "Les atténuations CPU sont désactivées, mais votre processeur dispose de correctifs matériels : " +
                "le gain de performance à les couper est minime, tandis que la sécurité est réduite. " +
                "Réactivez-les (revenez au défaut)." + Guidance);
        }

        return new CpuMitigationsAdvice(CpuMitigationsVerdict.DisabledTradeoffReenableRecommended, true,
            "Les atténuations CPU sont désactivées sur un processeur plus ancien : les couper a pu rendre un " +
            "peu de performance, mais cela expose la machine à des vulnérabilités réelles et documentées. Par " +
            "défaut nous recommandons de les réactiver ; ne les laissez coupées que comme choix délibéré et " +
            "informé, sur une machine non sensible et hors ligne." + Guidance);
    }
}
