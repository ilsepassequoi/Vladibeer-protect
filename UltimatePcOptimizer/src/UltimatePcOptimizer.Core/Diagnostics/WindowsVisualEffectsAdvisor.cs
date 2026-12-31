namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Réglage « Effets visuels » / « Performances » de Windows.</summary>
public enum VisualEffectsSetting
{
    /// <summary>Ajuster pour une meilleure apparence (toutes les animations/ombres).</summary>
    BestAppearance,
    /// <summary>Équilibré / personnalisé (par défaut selon le matériel).</summary>
    Balanced,
    /// <summary>Ajuster pour de meilleures performances (animations coupées).</summary>
    BestPerformance
}

/// <summary>Verdict sur les effets visuels de Windows.</summary>
public enum VisualEffectsVerdict
{
    /// <summary>Déjà minimal : préférence de réactivité du bureau, aucun gain en jeu.</summary>
    MinimizedPreferenceNoFpsGain,
    /// <summary>Apparence/équilibré sur GPU dédié : aucun effet sur les FPS en jeu.</summary>
    AppearanceOnDedicatedNoFpsImpact,
    /// <summary>Apparence/équilibré sur GPU intégré d'entrée de gamme : peut fluidifier le BUREAU.</summary>
    AppearanceOnLowEndDesktopOnly
}

/// <summary>Bilan des effets visuels de Windows + conseil guidé.</summary>
public sealed record VisualEffectsAdvice(
    VisualEffectsVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, en anti-placebo, sur les EFFETS VISUELS de Windows (Options de performances : « Ajuster
/// pour de meilleures performances / une meilleure apparence » — animations de fenêtres, ombres, miniatures),
/// d'après le réglage courant et le type de GPU (spec fiche 34 — paramètres Windows + règle de vérité fiche
/// 00). Ces effets concernent le BUREAU, pas le rendu en jeu.
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Mythe visé : « passer en meilleures performances pour gagner des images ». C'est faux : un jeu rend
/// en plein écran, les animations du bureau ne tournent pas pendant le jeu — aucun gain de FPS.</item>
/// <item>Couper les animations peut rendre le BUREAU plus réactif (fenêtres instantanées) : c'est une
/// préférence de confort, pas un levier de jeu.</item>
/// <item>Nuance honnête : sur un GPU INTÉGRÉ d'entrée de gamme, le compositeur du bureau (DWM) coûte un peu ;
/// y trimer les animations peut fluidifier le bureau. Sur une machine à GPU dédié, l'effet en jeu est nul.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; le sujet est la réactivité du bureau et une
/// préférence, pas la cadence en jeu. Aucun changement n'est suggéré « pour la performance » — ce conseiller ne
/// fait que lever le mythe. Distinct de <see cref="DisplayScalingAdvisor"/> (échelle du bureau) et de
/// <see cref="VisualClarityEffectsAdvisor"/> (effets de post-traitement EN JEU). Réglage guidé (Options de
/// performances de Windows) ; l'application ne modifie rien.</para>
/// </summary>
public static class WindowsVisualEffectsAdvisor
{
    private const string Guidance =
        " Réglage guidé (Options de performances de Windows), réversible ; l'application ne modifie rien. Le " +
        "sujet est la réactivité du bureau, pas la cadence en jeu : aucune promesse de FPS.";

    public static VisualEffectsAdvice Advise(VisualEffectsSetting setting, bool lowEndIntegratedGpu)
    {
        if (setting == VisualEffectsSetting.BestPerformance)
        {
            return new VisualEffectsAdvice(VisualEffectsVerdict.MinimizedPreferenceNoFpsGain, false,
                "Effets visuels réglés sur « meilleures performances » (animations coupées) : c'est une " +
                "préférence de réactivité du bureau, parfaitement valable. À savoir — cela n'ajoute aucune " +
                "image en jeu (le jeu rend en plein écran, sans les animations du bureau)." + Guidance);
        }

        if (lowEndIntegratedGpu)
        {
            return new VisualEffectsAdvice(VisualEffectsVerdict.AppearanceOnLowEndDesktopOnly, false,
                "Effets visuels sur « apparence » / équilibré avec un GPU intégré d'entrée de gamme : couper " +
                "les animations peut rendre le BUREAU plus fluide (le compositeur DWM coûte un peu sur ce type " +
                "de machine). Cela reste du confort de bureau — aucun gain de FPS en jeu. Gardez ce qui vous " +
                "convient." + Guidance);
        }

        return new VisualEffectsAdvice(VisualEffectsVerdict.AppearanceOnDedicatedNoFpsImpact, false,
            "Effets visuels sur « apparence » / équilibré avec un GPU dédié : aucun effet sur les images en " +
            "jeu. Ne passez pas en « meilleures performances » en espérant plus de FPS, c'est un placebo ; " +
            "c'est une préférence de bureau, gardez ce qui vous plaît." + Guidance);
    }
}
