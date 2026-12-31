namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur l'éclairage nocturne (filtre de lumière bleue) de Windows.</summary>
public enum NightLightVerdict
{
    /// <summary>Désactivé : couleurs neutres (activer pour le confort du soir, optionnel).</summary>
    DisabledNeutralColors,
    /// <summary>Actif alors que la justesse des couleurs prime : programmer / couper en compétition.</summary>
    EnabledButColorMattersConsiderSchedule,
    /// <summary>Actif pour le confort : parfaitement correct (couleurs réchauffées pour les yeux).</summary>
    EnabledForComfortFine
}

/// <summary>Bilan de l'éclairage nocturne + conseil guidé.</summary>
public sealed record NightLightAdvice(
    NightLightVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur l'ÉCLAIRAGE NOCTURNE de Windows (filtre de lumière bleue, « Night light ») —
/// fonctionnalité qui réchauffe la température de couleur de l'écran — d'après son activation et le fait que
/// la JUSTESSE DES COULEURS prime (compétition, travail couleur) (spec fiche 23 — affichage + règle de
/// vérité fiche 00).
///
/// <para>Position honnête : l'éclairage nocturne est une aide au CONFORT VISUEL (réduire la lumière bleue le
/// soir, fatigue oculaire), PAS un réglage de performance. Il réchauffe les couleurs (teinte orangée), ce
/// qui DÉGRADE la justesse des couleurs — gênant pour le travail couleur et pour repérer un adversaire à sa
/// couleur en compétition. Le bon compromis est de le PROGRAMMER (le soir seulement) plutôt que de le
/// laisser en permanence, et de le couper pour une session compétitive.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — c'est un arbitrage CONFORT vs justesse des
/// couleurs, sans aucun effet sur la cadence. Réglage guidé (Paramètres &gt; Système &gt; Affichage &gt;
/// Éclairage nocturne) et réversible ; l'application ne modifie rien. À mettre en regard des conseils de
/// couleur <see cref="SrgbClampAdvisor"/> (gamut) et <see cref="DigitalVibranceAdvisor"/> (saturation).</para>
/// </summary>
public static class NightLightAdvisor
{
    private const string Guidance =
        " Réglage guidé (Paramètres > Système > Affichage > Éclairage nocturne) et réversible ; l'application " +
        "ne modifie rien. Arbitrage confort vs justesse des couleurs, sans effet sur la cadence : aucune " +
        "promesse de FPS.";

    public static NightLightAdvice Advise(bool nightLightEnabled, bool prioritizeColorAccuracy)
    {
        if (!nightLightEnabled)
        {
            return new NightLightAdvice(NightLightVerdict.DisabledNeutralColors, false,
                "Éclairage nocturne désactivé : les couleurs sont neutres. Si la fatigue oculaire vous gêne le " +
                "soir, vous pouvez l'activer sur une PLAGE HORAIRE (le soir seulement) — c'est du confort, pas " +
                "de la performance." + Guidance);
        }

        if (prioritizeColorAccuracy)
        {
            return new NightLightAdvice(NightLightVerdict.EnabledButColorMattersConsiderSchedule, true,
                "Éclairage nocturne actif alors que la justesse des couleurs prime : il réchauffe les couleurs " +
                "(teinte orangée), ce qui nuit au travail couleur et au repérage d'un adversaire à sa couleur. " +
                "Coupez-le pour les sessions compétitives, ou limitez-le à une plage horaire du soir." + Guidance);
        }

        return new NightLightAdvice(NightLightVerdict.EnabledForComfortFine, false,
            "Éclairage nocturne actif pour le confort : c'est parfaitement correct, il réchauffe les couleurs " +
            "pour ménager les yeux. Si vous voulez des couleurs neutres en journée, programmez-le pour le soir " +
            "seulement." + Guidance);
    }
}
