using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur l'activation du lancer de rayons (ray tracing).</summary>
public enum RayTracingVerdict
{
    /// <summary>Non pris en charge (GPU ou jeu) : rien à faire.</summary>
    NotSupportedNothingToDo,
    /// <summary>Compétition + activé : le désactiver pour la cadence et la clarté.</summary>
    CompetitiveDisableForFrames,
    /// <summary>Compétition + déjà désactivé : bon choix, le garder désactivé.</summary>
    CompetitiveKeepOff,
    /// <summary>GPU goulot + activé : le désactiver / baisser est un gros levier (ou l'affranchir par upscaling).</summary>
    GpuBoundDisableOrLower,
    /// <summary>GPU goulot + déjà désactivé : bon choix pour la cadence.</summary>
    GpuBoundKeepOff,
    /// <summary>Marge GPU + activé (hors compétition) : profiter du rendu, garder.</summary>
    EnabledWithHeadroomFine,
    /// <summary>Marge GPU + désactivé (hors compétition) : option d'image, idéalement avec upscaling.</summary>
    DisabledOptionalEnableWithUpscaling
}

/// <summary>Bilan du lancer de rayons + conseil guidé.</summary>
public sealed record RayTracingAdvice(
    RayTracingVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur l'activation du LANCER DE RAYONS (ray tracing : reflets, éclairage global, ombres,
/// jusqu'au path tracing) d'un jeu — un rendu d'éclairage de meilleure qualité mais au coût GPU ÉLEVÉ —
/// d'après sa prise en charge (GPU + jeu), son état, le fait d'être limité par le GPU en voulant plus
/// d'images, et le scénario d'usage (spec fiches 53–62 — réglages graphiques + règle de vérité fiche 00).
///
/// <para>Position honnête : le lancer de rayons est une vraie montée en qualité visuelle, mais l'un des
/// réglages les plus coûteux — il peut réduire fortement la cadence.
/// <list type="bullet">
/// <item>En COMPÉTITION, où une cadence haute et stable et la clarté priment, il vaut mieux le désactiver.</item>
/// <item>Quand le GPU est le goulot et qu'on veut plus d'images, le désactiver (ou en baisser la qualité) est
/// l'un des plus gros leviers de récupération GPU ; pour le garder malgré tout, l'affranchir par une
/// reconstruction (DLSS/FSR) aide à en absorber le coût.</item>
/// <item>Avec de la marge GPU et hors compétition, c'est un bel ajout d'image à savourer.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS chiffrée — c'est un arbitrage qualité/coût, pas
/// un gain. Guidé (options du jeu) ; l'application ne modifie rien. Distinct de <see cref="UpscalingAdvisor"/>
/// (reconstruction qui aide à l'affranchir) et de <see cref="FrameGenerationAdvisor"/> (interpolation
/// d'images, qui ajoute de la latence).</para>
/// </summary>
public static class RayTracingAdvisor
{
    private const string Guidance =
        " Réglage guidé (options du jeu) ; l'application ne modifie rien. C'est un arbitrage qualité/coût, " +
        "sans promesse de FPS.";

    public static RayTracingAdvice Advise(
        bool supported, bool enabled, bool gpuBoundWantsMoreFrames, UsageScenario scenario)
    {
        if (!supported)
        {
            return new RayTracingAdvice(RayTracingVerdict.NotSupportedNothingToDo, false,
                "Lancer de rayons non pris en charge (par le GPU ou le jeu) : rien à faire." + Guidance);
        }

        if (scenario == UsageScenario.Competitive)
        {
            return enabled
                ? new RayTracingAdvice(RayTracingVerdict.CompetitiveDisableForFrames, true,
                    "Usage compétitif avec lancer de rayons activé : désactivez-le. Son coût pénalise la " +
                    "cadence haute et stable (et la clarté) dont la compétition a besoin ; le gain visuel ne " +
                    "vaut pas la perte de réactivité ici." + Guidance)
                : new RayTracingAdvice(RayTracingVerdict.CompetitiveKeepOff, false,
                    "Usage compétitif, lancer de rayons déjà désactivé : bon choix pour la cadence et la " +
                    "clarté, gardez-le ainsi." + Guidance);
        }

        if (gpuBoundWantsMoreFrames)
        {
            return enabled
                ? new RayTracingAdvice(RayTracingVerdict.GpuBoundDisableOrLower, true,
                    "GPU limitant et vous voulez plus d'images : désactiver (ou baisser la qualité du) lancer " +
                    "de rayons est l'un des plus gros leviers de récupération GPU. Pour le garder, affranchissez " +
                    "son coût avec une reconstruction (DLSS/FSR)." + Guidance)
                : new RayTracingAdvice(RayTracingVerdict.GpuBoundKeepOff, false,
                    "GPU limitant mais le lancer de rayons est déjà désactivé : bon choix pour la cadence. " +
                    "Cherchez les autres leviers (résolution de rendu, reconstruction, ombres/effets)." + Guidance);
        }

        return enabled
            ? new RayTracingAdvice(RayTracingVerdict.EnabledWithHeadroomFine, false,
                "Marge GPU et hors compétition, lancer de rayons activé : profitez-en, c'est un bel ajout " +
                "d'image. Gardez-le tant que la cadence reste confortable." + Guidance)
            : new RayTracingAdvice(RayTracingVerdict.DisabledOptionalEnableWithUpscaling, false,
                "Marge GPU et hors compétition, lancer de rayons désactivé : c'est une option d'image que " +
                "vous pouvez activer, idéalement en l'accompagnant d'une reconstruction (DLSS/FSR) pour en " +
                "absorber le coût." + Guidance);
    }
}
