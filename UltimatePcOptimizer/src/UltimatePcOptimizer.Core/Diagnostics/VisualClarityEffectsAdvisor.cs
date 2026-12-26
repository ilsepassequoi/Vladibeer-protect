using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur les effets cosmétiques qui réduisent la lisibilité en jeu.</summary>
public enum VisualClarityVerdict
{
    /// <summary>Aucun effet activé : image déjà nette.</summary>
    NoneEnabledClear,
    /// <summary>Effets activés en compétition : envisager de les couper (lisibilité).</summary>
    EnabledCompetitiveConsiderOff,
    /// <summary>Effets activés hors compétition : affaire de goût.</summary>
    EnabledPreferenceModestGain
}

/// <summary>Bilan des effets cosmétiques + conseil guidé.</summary>
public sealed record VisualClarityAdvice(
    VisualClarityVerdict Verdict,
    bool ChangeSuggested,
    UsageScenario Scenario,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur les EFFETS COSMÉTIQUES de post-traitement en jeu qui réduisent la LISIBILITÉ — flou
/// de mouvement, profondeur de champ, grain de film, aberration chromatique — d'après le nombre de ces effets
/// actifs et le scénario (spec fiche 69 — profils par jeu + règle de vérité fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Ces effets sont une affaire de GOÛT (rendu cinématique). Ce ne sont PAS des fonctions de
/// performance : les couper ne libère qu'un PEU de GPU.</item>
/// <item>Leur vrai impact est sur la LISIBILITÉ : ils brouillent les contours et compliquent le suivi des
/// cibles dans le jeu rapide.</item>
/// <item>En compétition, les couper est un choix courant et raisonnable (image plus nette) ; en solo ou pour
/// profiter du rendu, les garder est parfaitement valable.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; le gain de performance est modeste, l'enjeu
/// principal est la lisibilité et le goût. Le changement n'est suggéré qu'en usage compétitif, et reste une
/// préférence. Réglage guidé (options graphiques du jeu) ; l'application ne modifie rien.</para>
/// </summary>
public static class VisualClarityEffectsAdvisor
{
    private const string Guidance =
        " Réglage guidé (options graphiques du jeu), réversible ; l'application ne modifie rien. Le gain de " +
        "performance est modeste, l'enjeu est la lisibilité et le goût : aucune promesse de FPS.";

    public static VisualClarityAdvice Advise(int clarityReducingEffectsEnabled, UsageScenario scenario)
    {
        if (clarityReducingEffectsEnabled <= 0)
        {
            return new VisualClarityAdvice(VisualClarityVerdict.NoneEnabledClear, false, scenario,
                "Aucun effet cosmétique brouillant la vue n'est activé (flou de mouvement, profondeur de champ, " +
                "grain, aberration chromatique) : l'image est déjà nette. Rien a changer." + Guidance);
        }

        string plural = clarityReducingEffectsEnabled >= 2
            ? "Plusieurs effets cosmétiques sont activés"
            : "Un effet cosmétique est activé";

        if (scenario is UsageScenario.Competitive)
        {
            return new VisualClarityAdvice(VisualClarityVerdict.EnabledCompetitiveConsiderOff, true, scenario,
                plural + " (flou de mouvement, profondeur de champ, grain, aberration chromatique). En usage " +
                "compétitif, les couper est un choix courant et raisonnable : l'image devient plus nette et le " +
                "suivi des cibles plus facile, avec en prime un léger allègement du GPU. Cela reste une " +
                "préférence, pas une obligation." + Guidance);
        }

        return new VisualClarityAdvice(VisualClarityVerdict.EnabledPreferenceModestGain, false, scenario,
            plural + " (flou de mouvement, profondeur de champ, grain, aberration chromatique) : c'est une " +
            "affaire de goût. Gardez-les si vous aimez le rendu ; les couper rend l'image plus nette et libère " +
            "un peu de GPU, mais c'est optionnel." + Guidance);
    }
}
