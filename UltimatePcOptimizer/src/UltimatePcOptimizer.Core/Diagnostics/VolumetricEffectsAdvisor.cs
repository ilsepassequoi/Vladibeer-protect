namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Qualité des effets volumétriques (brouillard / nuages / lumière volumétrique).</summary>
public enum VolumetricQuality
{
    /// <summary>Effets volumétriques désactivés.</summary>
    Off,
    /// <summary>Qualité basse.</summary>
    Low,
    /// <summary>Qualité moyenne.</summary>
    Medium,
    /// <summary>Qualité haute.</summary>
    High
}

/// <summary>Verdict sur les effets volumétriques.</summary>
public enum VolumetricEffectsVerdict
{
    /// <summary>Haute + GPU goulot : l'un des effets GPU les plus lourds, à baisser (bon levier).</summary>
    LowerFromHighBigLever,
    /// <summary>Moyenne + GPU goulot : baisser encore donne un gain plus modeste.</summary>
    LowerModest,
    /// <summary>Basse + GPU goulot : peu à récupérer ici, regarder les plus gros leviers.</summary>
    AlreadyLowLookElsewhere,
    /// <summary>Désactivés + GPU goulot : rien à récupérer ici.</summary>
    OffNothingToRecover,
    /// <summary>Désactivés + marge GPU : activer est optionnel, ajoute de l'atmosphère à coût notable.</summary>
    OffOptionalEnable,
    /// <summary>Actifs + marge GPU : garder pour l'atmosphère.</summary>
    HeadroomKeepForAtmosphere
}

/// <summary>Bilan des effets volumétriques + conseil guidé.</summary>
public sealed record VolumetricEffectsAdvice(
    VolumetricEffectsVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le réglage EFFETS VOLUMÉTRIQUES d'un jeu — brouillard, nuages et lumière
/// volumétrique (« god rays ») — selon leur qualité et le fait d'être limité par le GPU en voulant plus
/// d'images (spec fiches 53–62 — réglages graphiques + règle de vérité fiche 00).
///
/// <para>Position honnête : les effets volumétriques comptent parmi les effets GPU les plus LOURDS en qualité
/// haute, surtout avec un éclairage dynamique.
/// <list type="bullet">
/// <item>Sous contrainte GPU, baisser depuis « haute » est l'un des bons leviers (budget rendu sensible) ;
/// baisser encore depuis « moyenne » rapporte de façon plus modeste.</item>
/// <item>Déjà « basse » ou désactivés : peu ou rien à récupérer — regarder de plus gros leviers (ombres,
/// lancer de rayons, résolution).</item>
/// <item>Le compromis est l'ATMOSPHÈRE (ambiance brumeuse, rayons de lumière) : avec de la marge GPU, inutile
/// de les couper.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — c'est un arbitrage atmosphère contre budget
/// GPU, variable selon le jeu. Guidé (options du jeu) ; l'application ne modifie rien. À mettre en regard des
/// autres gros leviers GPU comme <see cref="ShadowQualityAdvisor"/> et du bilan
/// <see cref="GraphicsSettingsReport"/>.</para>
/// </summary>
public static class VolumetricEffectsAdvisor
{
    private const string Guidance =
        " Réglage guidé (options du jeu) ; l'application ne modifie rien. C'est un arbitrage atmosphère contre " +
        "budget GPU, variable selon le jeu : aucune promesse de FPS.";

    public static VolumetricEffectsAdvice Advise(VolumetricQuality quality, bool gpuBoundWantsMoreFrames)
    {
        if (!gpuBoundWantsMoreFrames)
        {
            return quality == VolumetricQuality.Off
                ? new VolumetricEffectsAdvice(VolumetricEffectsVerdict.OffOptionalEnable, false,
                    "Effets volumétriques désactivés : rien à faire pour la cadence. Les activer est optionnel " +
                    "et ajoute de l'atmosphère (brouillard, rayons de lumière) à un coût GPU notable ; à " +
                    "réserver si vous avez de la marge." + Guidance)
                : new VolumetricEffectsAdvice(VolumetricEffectsVerdict.HeadroomKeepForAtmosphere, false,
                    "Effets volumétriques actifs avec de la marge GPU : gardez-les, ils ajoutent de " +
                    "l'atmosphère. Surveillez simplement la cadence dans les scènes très brumeuses." + Guidance);
        }

        switch (quality)
        {
            case VolumetricQuality.High:
                return new VolumetricEffectsAdvice(VolumetricEffectsVerdict.LowerFromHighBigLever, true,
                    "Effets volumétriques en qualité haute sous contrainte GPU : c'est l'un des effets les " +
                    "plus lourds. Baissez-les (moyenne ou basse) pour rendre un budget GPU sensible tout en " +
                    "gardant un peu d'atmosphère. Compromis : ambiance brumeuse et rayons de lumière moins " +
                    "marqués." + Guidance);

            case VolumetricQuality.Medium:
                return new VolumetricEffectsAdvice(VolumetricEffectsVerdict.LowerModest, true,
                    "Effets volumétriques en qualité moyenne sous contrainte GPU : les baisser encore (basse " +
                    "ou désactivés) donne un gain plus modeste. Pesez-le contre la perte d'atmosphère." +
                    Guidance);

            case VolumetricQuality.Low:
                return new VolumetricEffectsAdvice(VolumetricEffectsVerdict.AlreadyLowLookElsewhere, false,
                    "Effets volumétriques déjà en qualité basse : il reste peu à récupérer ici. Regardez de " +
                    "plus gros leviers (ombres, lancer de rayons, résolution) avant de les désactiver tout à " +
                    "fait." + Guidance);

            default: // Off
                return new VolumetricEffectsAdvice(VolumetricEffectsVerdict.OffNothingToRecover, false,
                    "Effets volumétriques déjà désactivés : rien à récupérer ici. Cherchez le budget GPU " +
                    "ailleurs." + Guidance);
        }
    }
}
