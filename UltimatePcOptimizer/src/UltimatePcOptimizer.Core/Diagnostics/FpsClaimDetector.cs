using System.Text.RegularExpressions;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Détecteur canonique et réutilisable d'une <b>promesse chiffrée de FPS</b> (règle de vérité,
/// fiche 00). Le produit n'annonce jamais de nombre de FPS ; cette classe centralise la définition
/// de ce qui compte comme une telle promesse, pour que le validateur de recommandations
/// (<see cref="RecommendationContractValidator"/>) <i>et</i> la couche d'affichage puissent refuser
/// ou signaler, au même endroit, un texte malhonnête — plutôt que de disperser l'expression
/// régulière dans le code et les tests.
///
/// <para>Règle : un <b>chiffre immédiatement rattaché à « fps »</b> (par ex. « +30 fps », « 120 FPS »,
/// « 59,94 fps », « +15 % fps »). Une formulation honnête où le mot FPS n'est pas précédé d'un nombre
/// — « ce n'est pas un gain de FPS », « aucun nombre de FPS garanti », « limiter les FPS autour de
/// 60 » — n'est donc <b>pas</b> signalée. Limite assumée : un nombre écrit juste avant « fps » est
/// signalé même s'il désigne un plafond ; le style maison écrit alors « FPS … 60 », pas « 60 fps ».
/// La détection ne lit que du texte et ne change rien.</para>
/// </summary>
public static class FpsClaimDetector
{
    /// <summary>Expression régulière : un chiffre (signe +, décimale, espaces ou % éventuels) collé à « fps ».</summary>
    public const string Pattern = @"\+?\s*\d+([.,]\d+)?\s*%?\s*fps";

    private static readonly Regex Rx = new(
        Pattern,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>Vrai si <paramref name="text"/> contient une promesse chiffrée de FPS.</summary>
    public static bool ContainsClaim(string? text) =>
        !string.IsNullOrEmpty(text) && Rx.IsMatch(text);

    /// <summary>Le premier fragment ressemblant à une promesse chiffrée de FPS (rogné), ou null.</summary>
    public static string? FirstClaim(string? text)
    {
        if (string.IsNullOrEmpty(text)) return null;
        var m = Rx.Match(text);
        return m.Success ? m.Value.Trim() : null;
    }

    /// <summary>Tous les fragments ressemblant à une promesse chiffrée de FPS (rognés), dans l'ordre.</summary>
    public static IReadOnlyList<string> FindClaims(string? text)
    {
        if (string.IsNullOrEmpty(text)) return Array.Empty<string>();
        var list = new List<string>();
        foreach (Match m in Rx.Matches(text))
            list.Add(m.Value.Trim());
        return list;
    }
}
