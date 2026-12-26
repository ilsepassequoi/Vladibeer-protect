using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Mode de qualité d'une mise à l'échelle par reconstruction (DLSS / FSR / XeSS).</summary>
public enum UpscalingQualityMode
{
    /// <summary>Désactivée.</summary>
    Off,
    /// <summary>Qualité (résolution interne la plus haute).</summary>
    Quality,
    /// <summary>Équilibré.</summary>
    Balanced,
    /// <summary>Performance (résolution interne basse).</summary>
    Performance,
    /// <summary>Ultra Performance (résolution interne très basse).</summary>
    UltraPerformance
}

/// <summary>Verdict sur la mise à l'échelle par reconstruction.</summary>
public enum UpscalingVerdict
{
    /// <summary>Le jeu ne propose pas DLSS/FSR/XeSS : rien à activer ici.</summary>
    NotSupportedByGame,
    /// <summary>Pris en charge mais goulot CPU : gain limité attendu, traiter le CPU d'abord.</summary>
    SupportedCpuBoundLimited,
    /// <summary>Pris en charge, goulot GPU, désactivée : essayer le mode « Qualité ».</summary>
    SupportedOffTryQuality,
    /// <summary>Activée sur un mode préservant la qualité : bon équilibre.</summary>
    EnabledQualityGoodChoice,
    /// <summary>Activée sur un mode agressif : plus d'images mais image plus molle (arbitrage).</summary>
    EnabledAggressiveModeTradeoff
}

/// <summary>Bilan de la mise à l'échelle par reconstruction + conseil guidé.</summary>
public sealed record UpscalingAdvice(
    UpscalingVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la MISE À L'ÉCHELLE PAR RECONSTRUCTION (DLSS, FSR, XeSS) — le jeu rend à une
/// résolution interne plus basse puis reconstruit vers la résolution de sortie — d'après la prise en charge
/// par le jeu, le goulot (GPU vs CPU), le mode de qualité choisi et le scénario (spec fiche 23/67 — affichage
/// + règle de vérité fiche 00). Distinct de <see cref="ResolutionScalingAdvisor"/> (résolution brute + échelle
/// entière) et de la GÉNÉRATION d'images (qui interpole des images et ajoute de la latence — hors de ce
/// conseil).
///
/// <para>Position honnête — c'est un VRAI levier, pas un placebo, mais sous conditions :
/// <list type="bullet">
/// <item>Quand le GPU est le goulot, la reconstruction donne un gain d'images réel, avec une qualité souvent
/// bonne (surtout en « Qualité » à 1440p/4K). On l'annonce sans chiffre de FPS.</item>
/// <item>Quand le CPU est le goulot, elle allège le GPU mais ne lève pas le plafond CPU : gain limité ; mieux
/// vaut traiter le CPU.</item>
/// <item>Les modes agressifs (Performance / Ultra Performance) donnent plus d'images mais une image plus molle
/// et plus d'artefacts (résolution interne basse) : « Qualité » est le point d'équilibre.</item>
/// <item>C'est dépendant du jeu (doit être pris en charge) et du fournisseur (DLSS : RTX ; FSR : large ;
/// XeSS : Arc/large). À ne pas confondre avec la génération d'images, qui ajoute de la latence — en
/// compétition, préférer reconstruction + réducteur de latence.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS chiffrée ; le gain est réel mais conditionnel
/// (GPU-bound) et la contrepartie de qualité des modes agressifs est dite. Le changement n'est suggéré que
/// lorsque le jeu le prend en charge, que le GPU est le goulot et que c'est désactivé. Réglage guidé (options
/// graphiques du jeu) ; l'application ne modifie rien. Le scénario n'ajuste que la formulation.</para>
/// </summary>
public static class UpscalingAdvisor
{
    private const string Guidance =
        " Réglage guidé (options graphiques du jeu) ; l'application ne modifie rien. Aucune promesse de FPS.";

    public static UpscalingAdvice Advise(
        bool gameSupportsUpscaling, bool gpuBound, UpscalingQualityMode mode, UsageScenario scenario)
    {
        if (!gameSupportsUpscaling)
        {
            return new UpscalingAdvice(UpscalingVerdict.NotSupportedByGame, false,
                "Ce jeu ne propose pas de mise à l'échelle par reconstruction (DLSS / FSR / XeSS) : il n'y a " +
                "rien à activer ici. Certains pilotes peuvent en forcer une, mais la qualité varie selon le " +
                "titre." + Guidance);
        }

        if (!gpuBound)
        {
            return new UpscalingAdvice(UpscalingVerdict.SupportedCpuBoundLimited, false,
                "Le jeu prend en charge la reconstruction, mais votre goulot est le CPU : elle allège le GPU " +
                "sans lever le plafond CPU, donc attendez-vous à un gain limité. Traitez plutôt le côté CPU " +
                "(réglages de simulation, résolution sans effet ici)." + Guidance);
        }

        string competitiveNote = scenario is UsageScenario.Competitive or UsageScenario.Mixed
            ? " À ne pas confondre avec la génération d'images, qui ajoute de la latence : en compétition, " +
              "préférez la reconstruction associée à un réducteur de latence."
            : string.Empty;

        if (mode == UpscalingQualityMode.Off)
        {
            return new UpscalingAdvice(UpscalingVerdict.SupportedOffTryQuality, true,
                "Le GPU est le goulot et la reconstruction est désactivée : essayez le mode « Qualité ». Le jeu " +
                "rend à une résolution interne plus basse puis reconstruit — un gain d'images réel (pas un " +
                "placebo), avec une qualité souvent bonne, surtout à 1440p/4K." + competitiveNote + Guidance);
        }

        if (mode is UpscalingQualityMode.Quality or UpscalingQualityMode.Balanced)
        {
            return new UpscalingAdvice(UpscalingVerdict.EnabledQualityGoodChoice, false,
                "La reconstruction est active sur un mode préservant la qualité (« Qualité » / « Équilibré ») : " +
                "bon équilibre entre gain d'images et netteté de l'image." + competitiveNote + Guidance);
        }

        return new UpscalingAdvice(UpscalingVerdict.EnabledAggressiveModeTradeoff, false,
            "La reconstruction est active sur un mode agressif (« Performance » / « Ultra Performance ») : plus " +
            "d'images, mais une image plus molle et davantage d'artefacts (résolution interne basse). Si l'image " +
            "vous gêne, revenez vers « Qualité » ou « Équilibré »." + competitiveNote + Guidance);
    }
}
