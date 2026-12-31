namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Réglage de vibrance numérique / saturation au niveau du pilote.</summary>
public enum VibranceSetting
{
    /// <summary>Valeur par défaut (couleurs fidèles).</summary>
    Default,
    /// <summary>Boost modéré.</summary>
    Raised,
    /// <summary>Poussé au maximum.</summary>
    Maxed
}

/// <summary>Verdict sur la vibrance numérique.</summary>
public enum DigitalVibranceVerdict
{
    /// <summary>Compétition + défaut : monter MODÉRÉMENT pour faire ressortir les ennemis.</summary>
    RaiseModeratelyForVisibility,
    /// <summary>Compétition + boost modéré : bon compromis, à garder.</summary>
    RaisedGoodCompetitiveBalance,
    /// <summary>Compétition + maximum : valable, mais adoucir est optionnel (distorsion/fatigue).</summary>
    MaxedOptionalEaseForComfort,
    /// <summary>Fidélité + défaut : couleurs fidèles, à garder.</summary>
    DefaultAccurateKeep,
    /// <summary>Fidélité + boosté : redescendre vers le défaut pour des couleurs fidèles.</summary>
    BoostedButWantAccuracyLower
}

/// <summary>Bilan de la vibrance numérique + conseil guidé.</summary>
public sealed record DigitalVibranceAdvice(
    DigitalVibranceVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la VIBRANCE NUMÉRIQUE (NVIDIA Digital Vibrance) / SATURATION (AMD) — réglage du
/// pilote qui renforce la saturation des couleurs — selon son niveau et la priorité donnée à la visibilité
/// compétitive ou à la fidélité des couleurs (spec fiches 53–62 / affichage + règle de vérité fiche 00).
///
/// <para>Position honnête : c'est une aide à la VISIBILITÉ et une PRÉFÉRENCE, PAS un réglage de performance.
/// Beaucoup de joueurs compétitifs montent la vibrance pour que les ennemis et les effets ressortent sur le
/// décor ; un boost MODÉRÉ est un bon compromis, alors que le maximum distord fortement les teintes et peut
/// fatiguer les yeux. À l'inverse, pour un travail où la couleur compte (photo, montage), la valeur par
/// défaut reste la plus fidèle.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — la vibrance ne coûte quasiment rien en
/// performance et n'« améliore pas la visée » (aide perceptive, sans gain garanti). Guidée (panneau du
/// pilote GPU) ; l'application ne modifie rien. Distincte du clamp sRGB (<see cref="SrgbClampAdvisor"/>) qui
/// vise la FIDÉLITÉ sur écran à large gamut ; pour la visibilité dans les zones sombres, voir
/// <see cref="ShadowBoostAdvisor"/>.</para>
/// </summary>
public static class DigitalVibranceAdvisor
{
    private const string Guidance =
        " Réglage guidé (panneau du pilote GPU) ; l'application ne modifie rien. Aide à la visibilité / " +
        "préférence, sans coût de performance : aucune promesse de FPS.";

    public static DigitalVibranceAdvice Advise(VibranceSetting setting, bool prioritizeCompetitiveVisibility)
    {
        if (prioritizeCompetitiveVisibility)
        {
            switch (setting)
            {
                case VibranceSetting.Default:
                    return new DigitalVibranceAdvice(DigitalVibranceVerdict.RaiseModeratelyForVisibility, true,
                        "Vibrance au défaut et vous visez la visibilité compétitive : un boost MODÉRÉ aide les " +
                        "ennemis et les effets à ressortir sur le décor. Ne poussez pas au maximum (teintes " +
                        "distordues, fatigue des yeux) ; un cran intermédiaire est le bon compromis." + Guidance);

                case VibranceSetting.Raised:
                    return new DigitalVibranceAdvice(DigitalVibranceVerdict.RaisedGoodCompetitiveBalance, false,
                        "Vibrance montée modérément : c'est un bon compromis pour la visibilité compétitive " +
                        "sans trop distordre les couleurs. Gardez ce réglage." + Guidance);

                default: // Maxed
                    return new DigitalVibranceAdvice(DigitalVibranceVerdict.MaxedOptionalEaseForComfort, false,
                        "Vibrance au maximum : c'est un choix compétitif valable, mais les teintes sont très " +
                        "distordues et cela peut fatiguer les yeux sur de longues sessions. Revenir à un cran " +
                        "intermédiaire est optionnel, selon votre confort." + Guidance);
            }
        }

        if (setting == VibranceSetting.Default)
        {
            return new DigitalVibranceAdvice(DigitalVibranceVerdict.DefaultAccurateKeep, false,
                "Vibrance au défaut et vous privilégiez la fidélité des couleurs : c'est la valeur la plus " +
                "juste, gardez-la (utile pour la photo, le montage, le travail couleur)." + Guidance);
        }

        return new DigitalVibranceAdvice(DigitalVibranceVerdict.BoostedButWantAccuracyLower, true,
            "Vibrance boostée alors que vous privilégiez la fidélité des couleurs : la saturation forcée " +
            "distord les teintes. Redescendez vers la valeur par défaut pour retrouver des couleurs fidèles." +
            Guidance);
    }
}
