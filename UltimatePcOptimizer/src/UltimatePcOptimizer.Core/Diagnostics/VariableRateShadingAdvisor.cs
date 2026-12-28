namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Réglage d'ombrage à taux variable (Variable Rate Shading, VRS) en jeu.</summary>
public enum VrsSetting
{
    /// <summary>Désactivé : image pleine résolution d'ombrage.</summary>
    Off,
    /// <summary>Qualité : VRS conservateur (perte visuelle minime).</summary>
    Quality,
    /// <summary>Performance : VRS agressif (économie maximale, risque d'artefacts).</summary>
    Performance,
    /// <summary>Réglage inconnu / non lu.</summary>
    Unknown
}

/// <summary>Verdict sur l'ombrage à taux variable.</summary>
public enum VariableRateShadingVerdict
{
    /// <summary>Artefacts visibles : réduire le niveau ou désactiver.</summary>
    ReduceOrDisableForArtifacts,
    /// <summary>GPU goulot + désactivé : essayer le niveau Qualité pour récupérer du temps GPU.</summary>
    EnableQualityForBoundGpu,
    /// <summary>Désactivé sans goulot GPU : laisser ainsi (meilleure image).</summary>
    OffFineNotBound,
    /// <summary>Qualité sans artefact : économie raisonnable à faible risque, à garder.</summary>
    QualityReasonableKeep,
    /// <summary>Performance sous goulot GPU : acceptable, surveiller la qualité.</summary>
    PerformanceAcceptableUnderConstraint,
    /// <summary>Performance sans goulot GPU : redescendre vers Qualité/Off (risque image inutile).</summary>
    PerformanceUnneededStepToQuality,
    /// <summary>Réglage inconnu : pas de conseil.</summary>
    UnknownCannotJudge
}

/// <summary>Bilan de l'ombrage à taux variable + conseil guidé.</summary>
public sealed record VariableRateShadingAdvice(
    VariableRateShadingVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur l'OMBRAGE À TAUX VARIABLE (Variable Rate Shading, VRS) en jeu — technique qui
/// ombre certaines zones de l'écran à un taux RÉDUIT (périphérie, aplats peu contrastés) pour rendre du temps
/// GPU — d'après le niveau (Désactivé / Qualité / Performance / Inconnu), le fait d'être GPU-goulot et la
/// présence d'artefacts visibles (flou, scintillement dans les zones concernées) (spec fiches 53–62 —
/// réglages graphiques + règle de vérité fiche 00).
///
/// <para>Position honnête : le VRS est un LEVIER DE TEMPS GPU avec un ARBITRAGE de qualité d'image. Bien
/// implémenté et conservateur (« Qualité »), il économise un peu de GPU avec une perte quasi invisible ;
/// agressif (« Performance »), il économise davantage mais peut dégrader l'image dans les zones à faible
/// détail (flou/scintillement). Son intérêt dépend du fait d'être GPU-goulot : hors goulot GPU il n'apporte
/// presque rien, et pousser un niveau agressif ne fait alors que risquer l'image sans gain utile.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — l'économie dépend du goulot GPU et de
/// l'implémentation, au prix d'un possible recul d'image. Réglage guidé (options du jeu ou du pilote) et
/// réversible ; l'application oriente seulement. Distinct de <see cref="UpscalingAdvisor"/> (reconstruction
/// à plus basse résolution), autre levier de temps GPU.</para>
/// </summary>
public static class VariableRateShadingAdvisor
{
    private const string Guidance =
        " Réglage guidé (options du jeu ou panneau du pilote) et réversible ; l'application oriente seulement. " +
        "L'économie dépend du goulot GPU et de l'implémentation, au prix d'un possible recul d'image : aucune " +
        "promesse de FPS.";

    public static VariableRateShadingAdvice Advise(VrsSetting setting, bool gpuBound, bool visibleArtifacts)
    {
        if (setting == VrsSetting.Unknown)
        {
            return new VariableRateShadingAdvice(VariableRateShadingVerdict.UnknownCannotJudge, false,
                "Réglage VRS inconnu (non lu) : impossible de conseiller sans la valeur réelle." + Guidance);
        }

        if (visibleArtifacts && setting is VrsSetting.Quality or VrsSetting.Performance)
        {
            return new VariableRateShadingAdvice(VariableRateShadingVerdict.ReduceOrDisableForArtifacts, true,
                "Le VRS provoque des artefacts visibles (flou/scintillement dans certaines zones) : " +
                "redescendez d'un niveau (Performance vers Qualité) ou désactivez-le. La qualité d'image passe " +
                "avant une économie GPU modeste." + Guidance);
        }

        switch (setting)
        {
            case VrsSetting.Off:
                return gpuBound
                    ? new VariableRateShadingAdvice(VariableRateShadingVerdict.EnableQualityForBoundGpu, true,
                        "GPU en goulot et VRS désactivé : un niveau conservateur (« Qualité ») peut récupérer " +
                        "un peu de temps GPU avec une perte d'image quasi invisible. À essayer, et à vérifier à " +
                        "l'œil." + Guidance)
                    : new VariableRateShadingAdvice(VariableRateShadingVerdict.OffFineNotBound, false,
                        "VRS désactivé sans goulot GPU : laissez ainsi — vous avez la meilleure image et le VRS " +
                        "n'apporterait presque rien ici." + Guidance);

            case VrsSetting.Quality:
                return new VariableRateShadingAdvice(VariableRateShadingVerdict.QualityReasonableKeep, false,
                    "VRS sur « Qualité » sans artefact : c'est une économie GPU raisonnable à faible risque " +
                    "visuel. À garder." + Guidance);

            default: // Performance
                return gpuBound
                    ? new VariableRateShadingAdvice(
                        VariableRateShadingVerdict.PerformanceAcceptableUnderConstraint, false,
                        "VRS sur « Performance » sous goulot GPU : c'est l'économie maximale, acceptable sous " +
                        "forte contrainte — surveillez le flou/scintillement dans les zones à faible détail et " +
                        "redescendez vers « Qualité » si cela vous gêne." + Guidance)
                    : new VariableRateShadingAdvice(
                        VariableRateShadingVerdict.PerformanceUnneededStepToQuality, true,
                        "VRS sur « Performance » sans goulot GPU : vous prenez un risque d'image (flou/" +
                        "scintillement) sans gain utile. Redescendez vers « Qualité » ou désactivez-le." +
                        Guidance);
        }
    }
}
