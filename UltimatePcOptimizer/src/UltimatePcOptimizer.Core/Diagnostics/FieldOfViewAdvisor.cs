using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le champ de vision (FOV) en jeu.</summary>
public enum FieldOfViewVerdict
{
    /// <summary>Distorsion / mal des transports : baisser le FOV pour le confort.</summary>
    LowerForComfort,
    /// <summary>Compétition : un FOV plus large aide la vision périphérique (préférence, coût mineur).</summary>
    RaiseForAwarenessPreference,
    /// <summary>Système très limité : baisser le FOV est un levier FPS faible, en dernier recours.</summary>
    LowerableTinyGainLastResort,
    /// <summary>Usage général : affaire de préférence, pas un levier de performance.</summary>
    PreferenceNoPerfLever
}

/// <summary>Bilan du champ de vision + conseil guidé.</summary>
public sealed record FieldOfViewAdvice(
    FieldOfViewVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le CHAMP DE VISION (Field of View, FOV) réglé en jeu — angle de scène rendu à
/// l'écran — d'après le scénario d'usage, le fait qu'une distorsion (effet « fish-eye ») ou un mal des
/// transports gêne, et le fait que le système soit SÉVÈREMENT limité (spec fiches 53–62 — réglages
/// graphiques / jouabilité + règle de vérité fiche 00).
///
/// <para>Position honnête : le FOV est avant tout une affaire de PRÉFÉRENCE et d'ARBITRAGE
/// confort/conscience périphérique, PAS un levier de performance fiable. Un FOV plus large montre davantage
/// de la scène (utile pour repérer sur les côtés en compétition) mais rend plus de géométrie — d'où un coût
/// GPU/CPU MINEUR et non garanti — et accentue la distorsion en bord d'écran. Un FOV plus étroit rend un peu
/// moins mais crée une vision « tunnel ». « Baisser le FOV pour gagner des FPS » est un levier faible : on
/// épuise d'abord les vrais réglages (résolution, reconstruction, ombres). « Mettre le FOV au maximum » n'est
/// pas toujours mieux : distorsion et mal des transports sont de vrais inconvénients.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — le coût du FOV est mineur et non garanti, et
/// le réglage reste une préférence. Réglage guidé (options du jeu) et réversible ; l'application oriente
/// seulement. Distinct de <see cref="DrawDistanceAdvisor"/> (distance d'affichage des objets, autre réglage
/// de portée du rendu).</para>
/// </summary>
public static class FieldOfViewAdvisor
{
    private const string Guidance =
        " Réglage guidé (options du jeu) et réversible ; l'application oriente seulement. Le FOV est une " +
        "préférence au coût de rendu mineur et non garanti : aucune promesse de FPS.";

    public static FieldOfViewAdvice Advise(
        UsageScenario scenario,
        bool distortionOrMotionSicknessBothers,
        bool severelyPerformanceLimited)
    {
        if (distortionOrMotionSicknessBothers)
        {
            return new FieldOfViewAdvice(FieldOfViewVerdict.LowerForComfort, true,
                "Un FOV large provoque chez vous de la distorsion (effet « fish-eye ») ou un mal des " +
                "transports : baissez-le vers une valeur plus confortable. Le confort passe avant une " +
                "éventuelle conscience périphérique." + Guidance);
        }

        if (severelyPerformanceLimited)
        {
            return new FieldOfViewAdvice(FieldOfViewVerdict.LowerableTinyGainLastResort, false,
                "Système très limité : un FOV plus large coûte un peu à rendre, mais le baisser est un levier " +
                "de performance FAIBLE. Épuisez d'abord les vrais réglages (résolution, reconstruction, " +
                "ombres) ; ne touchez au FOV qu'en dernier recours, et selon votre confort." + Guidance);
        }

        if (scenario == UsageScenario.Competitive)
        {
            return new FieldOfViewAdvice(FieldOfViewVerdict.RaiseForAwarenessPreference, false,
                "En compétition, un FOV plus large aide la vision périphérique (repérer sur les côtés) ; le " +
                "coût de rendu est mineur. C'est une préférence à ajuster à votre confort, pas un levier de " +
                "performance." + Guidance);
        }

        return new FieldOfViewAdvice(FieldOfViewVerdict.PreferenceNoPerfLever, false,
            "Réglez le FOV à votre goût : c'est un arbitrage confort / conscience périphérique, avec un coût " +
            "de rendu seulement mineur — ce n'est pas un levier de FPS." + Guidance);
    }
}
