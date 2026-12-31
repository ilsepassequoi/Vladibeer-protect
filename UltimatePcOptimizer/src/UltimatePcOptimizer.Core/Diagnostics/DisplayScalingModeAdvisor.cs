using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Mode de mise à l'échelle appliqué quand on affiche une résolution non native.</summary>
public enum DisplayScalingMode
{
    /// <summary>Conserver le rapport d'image (barres noires, géométrie correcte).</summary>
    AspectRatio,
    /// <summary>Plein écran étiré (remplit la dalle, géométrie déformée).</summary>
    FullScreenStretch,
    /// <summary>Sans mise à l'échelle, image centrée 1:1 (bordure noire).</summary>
    NoScalingCentered
}

/// <summary>Verdict sur le mode de mise à l'échelle de l'affichage.</summary>
public enum DisplayScalingModeVerdict
{
    /// <summary>Résolution native : aucune mise à l'échelle en jeu, réglage sans effet.</summary>
    NativeNoScalingActive,
    /// <summary>Rapport d'image conservé : géométrie correcte.</summary>
    AspectRatioCorrectGeometry,
    /// <summary>Étiré en usage compétitif : préférence assumée.</summary>
    StretchedCompetitivePreference,
    /// <summary>Étiré hors compétition : déforme sans bénéfice.</summary>
    StretchedNonCompetitiveDistorts,
    /// <summary>Centré 1:1 : net mais petit, choix délibéré.</summary>
    NoScalingCenteredDeliberate
}

/// <summary>Bilan du mode de mise à l'échelle + conseil guidé.</summary>
public sealed record DisplayScalingModeAdvice(
    DisplayScalingModeVerdict Verdict,
    bool ChangeSuggested,
    UsageScenario Scenario,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le MODE DE MISE À L'ÉCHELLE de l'affichage quand une résolution NON NATIVE est
/// utilisée — Conserver le rapport d'image / Plein écran étiré / Sans mise à l'échelle (centré) —, d'après
/// l'affichage ou non en natif et le scénario (spec fiche 23/67 — écrans/rendu + règle de vérité fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>En résolution native, aucune mise à l'échelle n'a lieu : ce réglage est alors sans effet.</item>
/// <item>« Conserver le rapport d'image » garde une géométrie correcte (barres noires) — bon défaut.</item>
/// <item>Le « plein écran étiré » d'une résolution plus basse (ex. 4:3 étiré) est une PRÉFÉRENCE compétitive
/// connue (modèles plus larges), pas un avantage garanti : la géométrie est déformée. Hors de cet usage, c'est
/// une déformation sans bénéfice.</item>
/// <item>« Sans mise à l'échelle » (centré 1:1) donne l'image la plus nette (aucun rééchantillonnage) mais
/// petite ; c'est un choix délibéré.</item>
/// <item>À titre indicatif : effectuer la mise à l'échelle côté GPU donne le contrôle du rapport d'image, et
/// certaines dalles la font avec un peu moins de latence — à vérifier au cas par cas.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ni d'avantage de visée — il s'agit de géométrie,
/// de netteté et accessoirement de latence d'affichage. Le changement n'est suggéré que pour l'étirement HORS
/// contexte compétitif (déformation sans raison). Distinct de <see cref="ResolutionScalingAdvisor"/> (résolution
/// de RENDU) et de <see cref="DisplayScalingAdvisor"/> (échelle DPI du bureau). Réglage guidé (pilote graphique
/// « Ajuster la taille et la position du bureau », ou menu de l'écran) ; l'application ne modifie rien.</para>
/// </summary>
public static class DisplayScalingModeAdvisor
{
    private const string Guidance =
        " Réglage guidé (pilote graphique « Ajuster la taille et la position du bureau », ou menu/OSD de " +
        "l'écran), réversible ; l'application ne modifie rien. Il s'agit de géométrie/netteté/latence " +
        "d'affichage, pas de cadence : aucune promesse de FPS.";

    public static DisplayScalingModeAdvice Advise(
        bool atNativeResolution, DisplayScalingMode mode, UsageScenario scenario)
    {
        if (atNativeResolution)
        {
            return new DisplayScalingModeAdvice(DisplayScalingModeVerdict.NativeNoScalingActive, false, scenario,
                "Vous affichez la résolution native : aucune mise à l'échelle n'a lieu, ce réglage est sans " +
                "effet pour l'instant. Il ne compte que si vous jouez sous la résolution native." + Guidance);
        }

        switch (mode)
        {
            case DisplayScalingMode.AspectRatio:
                return new DisplayScalingModeAdvice(
                    DisplayScalingModeVerdict.AspectRatioCorrectGeometry, false, scenario,
                    "Résolution non native avec le rapport d'image conservé (barres noires) : la géométrie reste " +
                    "correcte — c'est le bon défaut. Rien a changer." + Guidance);

            case DisplayScalingMode.NoScalingCentered:
                return new DisplayScalingModeAdvice(
                    DisplayScalingModeVerdict.NoScalingCenteredDeliberate, false, scenario,
                    "Résolution non native affichée sans mise à l'échelle (image centrée 1:1, bordure noire) : " +
                    "c'est l'image la plus nette (aucun rééchantillonnage) mais plus petite — un choix délibéré, " +
                    "à garder si c'est voulu." + Guidance);

            case DisplayScalingMode.FullScreenStretch:
            default:
                if (scenario is UsageScenario.Competitive or UsageScenario.Mixed)
                {
                    return new DisplayScalingModeAdvice(
                        DisplayScalingModeVerdict.StretchedCompetitivePreference, false, scenario,
                        "Résolution plus basse étirée en plein écran, en usage compétitif : c'est une PRÉFÉRENCE " +
                        "connue (modèles plus larges), pas un avantage garanti — la géométrie est déformée. À " +
                        "garder uniquement si vous préférez ce rendu." + Guidance);
                }

                return new DisplayScalingModeAdvice(
                    DisplayScalingModeVerdict.StretchedNonCompetitiveDistorts, true, scenario,
                    "Résolution non native étirée en plein écran hors contexte compétitif : cela déforme la " +
                    "géométrie (les cercles deviennent des ovales) sans bénéfice. Préférez « Conserver le rapport " +
                    "d'image » pour des proportions correctes." + Guidance);
        }
    }
}
