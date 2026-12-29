namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Niveau de qualité de la physique (ragdolls, tissus, débris, destruction) en jeu.</summary>
public enum PhysicsQualityLevel
{
    /// <summary>Basse.</summary>
    Low,
    /// <summary>Moyenne.</summary>
    Medium,
    /// <summary>Haute.</summary>
    High,
    /// <summary>Niveau inconnu / non lu.</summary>
    Unknown
}

/// <summary>Verdict sur la qualité de la physique.</summary>
public enum PhysicsQualityVerdict
{
    /// <summary>Effets physiques avancés GPU (GPU PhysX) : coût GPU notable, repasser en physique standard.</summary>
    AdvancedGpuPhysicsHeavyConsiderStandard,
    /// <summary>CPU goulot + Haute : physique de base, levier CPU dans les scènes de destruction.</summary>
    LowerForCpuBoundInPhysicsScenes,
    /// <summary>CPU goulot + Moyenne : baisse possible mais modeste.</summary>
    LowerableModest,
    /// <summary>Basse : cosmétique, remonter seulement si marge.</summary>
    LowCosmeticRaiseIfHeadroom,
    /// <summary>Niveau raisonnable dans le contexte : à garder.</summary>
    ReasonableKeep,
    /// <summary>Niveau inconnu : pas de conseil.</summary>
    UnknownCannotJudge
}

/// <summary>Bilan de la qualité de la physique + conseil guidé.</summary>
public sealed record PhysicsQualityAdvice(
    PhysicsQualityVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la QUALITÉ DE LA PHYSIQUE en jeu (ragdolls, tissus, débris, destruction) — d'après
/// le niveau (Basse / Moyenne / Haute / Inconnu), le fait d'être CPU-goulot et le fait que des effets
/// physiques AVANCÉS soient déchargés sur le GPU (GPU PhysX) (spec fiches 53–62 — réglages graphiques + règle
/// de vérité fiche 00).
///
/// <para>Position honnête : la physique a DEUX natures distinctes. La physique DE BASE (ragdolls, débris,
/// destruction) est simulée par le CPU — c'est un levier à dominante CPU, utile dans les scènes de
/// destruction (explosions) quand le processeur est le goulot. Les effets physiques AVANCÉS (GPU PhysX :
/// fluides, particules de débris, tissus supplémentaires) sont au contraire déchargés sur le GPU et
/// constituent un coût GPU notable pour un supplément purement cosmétique. Hors goulot, c'est affaire de
/// goût ; aucun intérêt compétitif.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — le gain dépend du goulot (CPU pour la
/// physique de base, GPU pour les effets avancés) et se concentre sur les scènes physiquement chargées.
/// Réglage guidé (options du jeu) et réversible ; l'application oriente seulement. Complète
/// <see cref="CrowdDensityAdvisor"/> (autre levier de simulation CPU) et
/// <see cref="ParticleQualityAdvisor"/> (effets visuels) sur l'axe de la simulation physique.</para>
/// </summary>
public static class PhysicsQualityAdvisor
{
    private const string Guidance =
        " Réglage guidé (options du jeu) et réversible ; l'application oriente seulement. Gain dépendant du " +
        "goulot (CPU pour la physique de base, GPU pour les effets avancés) et concentré sur les scènes " +
        "physiquement chargées : aucune promesse de FPS.";

    public static PhysicsQualityAdvice Advise(
        PhysicsQualityLevel level,
        bool cpuBound,
        bool advancedGpuPhysicsEnabled)
    {
        if (level == PhysicsQualityLevel.Unknown)
        {
            return new PhysicsQualityAdvice(PhysicsQualityVerdict.UnknownCannotJudge, false,
                "Qualité de la physique inconnue (non lue) : impossible de conseiller sans la valeur réelle." +
                Guidance);
        }

        if (advancedGpuPhysicsEnabled && level == PhysicsQualityLevel.High)
        {
            return new PhysicsQualityAdvice(PhysicsQualityVerdict.AdvancedGpuPhysicsHeavyConsiderStandard, true,
                "Effets physiques avancés déchargés sur le GPU (GPU PhysX : fluides, débris, tissus " +
                "supplémentaires) : c'est un coût GPU notable pour un supplément purement cosmétique. Si les " +
                "images chutent, repassez en physique standard." + Guidance);
        }

        if (cpuBound && level == PhysicsQualityLevel.High)
        {
            return new PhysicsQualityAdvice(PhysicsQualityVerdict.LowerForCpuBoundInPhysicsScenes, true,
                "CPU en goulot avec la physique au maximum : la physique de base (ragdolls, débris, " +
                "destruction) est simulée par le CPU. La baisser est un levier CPU dans les scènes de " +
                "destruction (explosions)." + Guidance);
        }

        if (cpuBound && level == PhysicsQualityLevel.Medium)
        {
            return new PhysicsQualityAdvice(PhysicsQualityVerdict.LowerableModest, false,
                "CPU en goulot, physique déjà en « Moyenne » : baisser encore apporte un gain plus modeste. À " +
                "envisager seulement si les scènes très destructrices chutent encore." + Guidance);
        }

        if (level == PhysicsQualityLevel.Low)
        {
            return new PhysicsQualityAdvice(PhysicsQualityVerdict.LowCosmeticRaiseIfHeadroom, false,
                "Physique en « Basse » : ragdolls et débris sont simplifiés, c'est cosmétique. Vous pouvez " +
                "remonter si vous avez de la marge — ce n'est pas un réglage de performance." + Guidance);
        }

        return new PhysicsQualityAdvice(PhysicsQualityVerdict.ReasonableKeep, false,
            "Qualité de la physique raisonnable dans ce contexte (pas de goulot, pas d'effets GPU avancés " +
            "lourds) : à garder selon votre goût." + Guidance);
    }
}
