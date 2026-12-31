namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>État global de la chaîne d'entrée (souris) pour la visée compétitive.</summary>
public enum InputReadiness
{
    /// <summary>Rien à changer côté entrée.</summary>
    Ready,
    /// <summary>Un réglage optionnel possible, sans urgence.</summary>
    MinorTweaks,
    /// <summary>Un réglage recommandé avant la compétition.</summary>
    NeedsAttention
}

/// <summary>Synthèse de la chaîne d'entrée + actions ordonnées.</summary>
public sealed record InputLatencySummary(
    InputReadiness Overall,
    MousePollingVerdict Polling,
    PointerPrecisionVerdict Pointer,
    IReadOnlyList<string> Actions,
    string Summary);

/// <summary>
/// Synthétise PUREMENT les conseils d'ENTRÉE (taux de scrutation souris <see cref="MouseInputAdvisor"/> et
/// accélération <see cref="PointerPrecisionAdvisor"/>) en UN état de chaîne d'entrée pour la visée
/// compétitive, avec une liste d'actions ordonnée par priorité. Ne refait aucun calcul : compose les
/// verdicts déjà produits.
///
/// <para><b>Honnêteté (fiche 00) :</b> tout est cadré en LATENCE et CONSTANCE DE VISÉE, jamais en FPS ;
/// l'état global suit le point le plus faible (on ne masque pas un réglage à faire derrière un autre déjà
/// bon) ; chaque action reste GUIDÉE (réglée dans le logiciel de la souris ou les paramètres Windows),
/// l'application ne change rien. Un « choix personnel » (accélération hors compétition) n'est jamais
/// compté comme une action à faire.</para>
/// </summary>
public static class InputLatencyReport
{
    public static InputLatencySummary Evaluate(MouseInputAdvice polling, PointerPrecisionAdvice pointer)
    {
        ArgumentNullException.ThrowIfNull(polling);
        ArgumentNullException.ThrowIfNull(pointer);

        var items = new List<(int Weight, string Action)>();

        // Accélération d'abord (constance de visée 1:1), puis taux de scrutation.
        if (pointer.Verdict == PointerPrecisionVerdict.DisableRecommended)
            items.Add((2, "Désactiver « Améliorer la précision du pointeur » pour une visée 1:1."));

        switch (polling.Verdict)
        {
            case MousePollingVerdict.TooLow:
                items.Add((2, "Augmenter le taux de scrutation de la souris (viser 500–1000 Hz) dans son logiciel."));
                break;
            case MousePollingVerdict.Acceptable:
                items.Add((1, "Optionnel : monter le taux de scrutation vers 1000 Hz."));
                break;
        }

        int worst = items.Count == 0 ? 0 : items.Max(i => i.Weight);
        var overall = worst switch
        {
            2 => InputReadiness.NeedsAttention,
            1 => InputReadiness.MinorTweaks,
            _ => InputReadiness.Ready
        };

        // Actions ordonnées : poids décroissant, en conservant l'ordre d'insertion à poids égal.
        var actions = items
            .OrderByDescending(i => i.Weight)
            .Select(i => i.Action)
            .ToArray();

        return new InputLatencySummary(overall, polling.Verdict, pointer.Verdict, actions,
            Summary(overall, actions));
    }

    private static string Summary(InputReadiness overall, IReadOnlyList<string> actions) => overall switch
    {
        InputReadiness.Ready =>
            "Chaîne d'entrée prête pour la visée compétitive : rien à changer côté souris.",
        InputReadiness.MinorTweaks =>
            $"Chaîne d'entrée correcte ; réglage optionnel possible : {actions[0]}",
        _ =>
            actions.Count > 1
                ? $"Chaîne d'entrée à régler avant la compétition : {actions[0]} (+ {actions.Count - 1} autre.)"
                : $"Chaîne d'entrée à régler avant la compétition : {actions[0]}"
    };
}
