namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le réglage de zone morte des sticks analogiques d'une manette.</summary>
public enum ControllerDeadzoneVerdict
{
    /// <summary>Ni dérive ni manque de réactivité : zone morte bien réglée.</summary>
    BalancedNoSymptom,
    /// <summary>Dérive stick au repos : augmenter légèrement la zone morte.</summary>
    DriftOnly,
    /// <summary>Manque de réactivité près du centre, sans dérive : réduire la zone morte.</summary>
    SluggishOnly,
    /// <summary>Dérive ET manque de réactivité : signe d'un stick usé (matériel), pas un réglage.</summary>
    BothWornStickHardware
}

/// <summary>Bilan de la zone morte de la manette + conseil guidé.</summary>
public sealed record ControllerDeadzoneAdvice(
    ControllerDeadzoneVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, piloté par le SYMPTÔME, sur la ZONE MORTE des sticks analogiques d'une manette (région
/// centrale où le mouvement du stick est ignoré), d'après la présence d'une dérive au repos et/ou d'un manque
/// de réactivité près du centre (spec fiche 67 — périphériques + règle de vérité fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Une zone morte TROP GRANDE rend le stick mou près du centre et fait perdre les petits mouvements
/// (vise fine dégradée).</item>
/// <item>Une zone morte TROP PETITE laisse la dérive/le bruit du stick provoquer un mouvement non voulu quand
/// le stick est relâché (surtout sur un stick usé).</item>
/// <item>La cible honnête est la plus petite zone morte qui supprime la dérive — juste AU-DESSUS de la dérive
/// réelle du stick.</item>
/// <item>Quand la dérive ET le manque de réactivité coexistent, la fenêtre utile s'est effondrée : c'est un
/// stick USÉ (matériel), pas une valeur magique à trouver.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — il s'agit de précision/ressenti d'entrée, pas
/// de cadence. Piloté par le symptôme : sans dérive ni manque de réactivité, on ne touche à rien. Le cas
/// « les deux » renvoie au MATÉRIEL (stick usé), pas à un réglage. Distinct de
/// <see cref="ControllerConnectionAdvisor"/> (latence de connexion de la manette). Réglage guidé et réversible
/// (configuration du jeu ou du logiciel de la manette / Steam) ; l'application ne modifie rien.</para>
/// </summary>
public static class ControllerDeadzoneAdvisor
{
    private const string Guidance =
        " Réglage guidé et réversible (zone morte dans les options du jeu, ou le logiciel de la manette / la " +
        "configuration Steam) ; l'application ne modifie rien. Il s'agit de précision d'entrée, pas de " +
        "performance : aucune promesse de FPS.";

    public static ControllerDeadzoneAdvice Advise(bool driftObserved, bool sluggishNearCenter)
    {
        if (driftObserved && sluggishNearCenter)
        {
            return new ControllerDeadzoneAdvice(ControllerDeadzoneVerdict.BothWornStickHardware, true,
                "Dérive au repos ET manque de réactivité près du centre en même temps : la fenêtre utile de la " +
                "zone morte s'est effondrée. C'est le signe classique d'un stick USÉ — on ne peut pas à la fois " +
                "monter la zone morte (contre la dérive) et la baisser (contre le manque de réactivité). Le " +
                "correctif est MATÉRIEL : réparer/remplacer le stick, ou passer à une manette à sticks à effet " +
                "Hall ; aucun réglage ne le résout." + Guidance);
        }

        if (driftObserved)
        {
            return new ControllerDeadzoneAdvice(ControllerDeadzoneVerdict.DriftOnly, true,
                "Dérive quand le stick est relâché : augmentez LÉGÈREMENT la zone morte, juste au-dessus de la " +
                "dérive réelle (la plus petite valeur qui la supprime). Si la dérive persiste à une zone morte " +
                "raisonnable, le stick est usé (matériel), pas un réglage." + Guidance);
        }

        if (sluggishNearCenter)
        {
            return new ControllerDeadzoneAdvice(ControllerDeadzoneVerdict.SluggishOnly, true,
                "Manque de réactivité près du centre, sans dérive : la zone morte est plus grande que " +
                "nécessaire. Réduisez-la pour retrouver les petits mouvements et la vise fine, en restant juste " +
                "au-dessus du seuil où la dérive apparaît." + Guidance);
        }

        return new ControllerDeadzoneAdvice(ControllerDeadzoneVerdict.BalancedNoSymptom, false,
            "Ni dérive au repos ni manque de réactivité près du centre : la zone morte est bien réglée, rien à " +
            "changer." + Guidance);
    }
}
