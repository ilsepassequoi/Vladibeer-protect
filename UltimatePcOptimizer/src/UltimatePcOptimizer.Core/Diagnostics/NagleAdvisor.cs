using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict du conseiller sur l'algorithme de Nagle (regroupement des petits paquets TCP).</summary>
public enum NagleRecommendation
{
    /// <summary>Nagle est déjà désactivé sur l'interface : rien à faire.</summary>
    AlreadyDisabled,

    /// <summary>Usage très sensible à la latence : essai de désactivation conseillé (guidé), avec réserves.</summary>
    ConsiderDisabling,

    /// <summary>Gain incertain et dépendant du jeu : à considérer seulement si vous testez l'effet.</summary>
    OptionalGameDependent
}

/// <summary>
/// Conseiller <b>honnête</b> sur l'algorithme de Nagle (thème réseau, section I ; règle de vérité,
/// fiche 00). Désactiver Nagle (clés <c>TcpAckFrequency</c>/<c>TCPNoDelay</c> par interface) est un
/// « tweak » très répandu en jeu compétitif : il réduit le temps pendant lequel les petits paquets
/// sont regroupés avant envoi, ce qui <i>peut</i> abaisser la latence réseau sur certains jeux. Mais
/// l'effet dépend du jeu et du moteur réseau, n'est pas garanti, et augmente légèrement la surcharge
/// (plus de petits paquets). Ce conseiller refuse donc de le vendre comme un gain sûr : il explique
/// le compromis et laisse l'utilisateur tester.
///
/// <para>Logique pure : il raisonne sur l'état lu ailleurs (côté Windows, par interface, marqué 🔲).
/// Toute modification reste <b>guidée et réversible</b> — l'application ne touche pas au registre
/// réseau d'elle-même (la cible dépend du GUID de l'interface). Aucune promesse de FPS : c'est de la
/// latence réseau pour de petits paquets, pas du rendu.</para>
/// </summary>
public static class NagleAdvisor
{
    /// <summary>
    /// Conseille sur l'algorithme de Nagle pour le scénario <paramref name="scenario"/>.
    /// </summary>
    /// <param name="nagleAlreadyDisabled">
    /// Vrai si l'interface a déjà Nagle désactivé (TcpAckFrequency = 1 ET TCPNoDelay = 1).
    /// </param>
    /// <param name="scenario">Profil d'usage (le jeu compétitif est le plus concerné).</param>
    public static NagleAdvice Advise(bool nagleAlreadyDisabled, UsageScenario scenario)
    {
        if (nagleAlreadyDisabled)
        {
            return new NagleAdvice(
                NagleRecommendation.AlreadyDisabled,
                ChangeSuggested: false,
                scenario,
                "L'algorithme de Nagle est déjà désactivé sur cette interface. Rien à changer. " +
                "Si vous constatez des problèmes réseau, sachez que ce réglage est réversible " +
                "(restauration des valeurs d'origine depuis la sauvegarde).");
        }

        // Le jeu purement compétitif (et mixte) est le cas où l'essai se justifie le plus.
        bool highlySensitive = scenario is UsageScenario.Competitive or UsageScenario.Mixed;

        if (highlySensitive)
        {
            return new NagleAdvice(
                NagleRecommendation.ConsiderDisabling,
                ChangeSuggested: true,
                scenario,
                "Pour un usage compétitif, vous pouvez essayer de désactiver l'algorithme de Nagle : " +
                "les petits paquets du jeu sont alors envoyés sans attendre d'être regroupés, ce qui " +
                "peut réduire la latence réseau. À tester, car l'effet dépend du jeu et peut être nul, " +
                "et cela ajoute un peu de surcharge réseau. Changement guidé et réversible par interface " +
                "— ce n'est pas un gain de FPS, et l'application ne modifie pas le registre à votre place.");
        }

        return new NagleAdvice(
            NagleRecommendation.OptionalGameDependent,
            ChangeSuggested: false,
            scenario,
            "Désactiver l'algorithme de Nagle est optionnel et dépend du jeu : le gain de latence est " +
            "incertain pour un usage général ou de streaming (où le regroupement des paquets aide plutôt " +
            "le débit). Ne le tentez que si vous mesurez l'effet. Réglage guidé et réversible, sans " +
            "incidence sur les FPS.");
    }
}

/// <summary>Résultat de <see cref="NagleAdvisor.Advise"/>.</summary>
/// <param name="Recommendation">AlreadyDisabled / ConsiderDisabling / OptionalGameDependent.</param>
/// <param name="ChangeSuggested">Vrai seulement quand un essai de désactivation est activement conseillé.</param>
/// <param name="Scenario">Le profil d'usage pris en compte.</param>
/// <param name="Advice">Explication honnête, guidée, destinée à l'utilisateur.</param>
public sealed record NagleAdvice(
    NagleRecommendation Recommendation,
    bool ChangeSuggested,
    UsageScenario Scenario,
    string Advice);
