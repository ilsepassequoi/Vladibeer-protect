namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur les effets bloom / halo lumineux (lens flare).</summary>
public enum BloomLensFlareVerdict
{
    /// <summary>Aucun des deux actif : vue déjà dégagée, rien à changer.</summary>
    NoneEnabledClearView,
    /// <summary>Au moins un actif + priorité à la clarté : les désactiver aide la lisibilité.</summary>
    DisableForClarity,
    /// <summary>Au moins un actif sans priorité à la clarté : cosmétique, à garder si on aime.</summary>
    CosmeticKeepIfLiked
}

/// <summary>Bilan des effets bloom / lens flare + conseil guidé.</summary>
public sealed record BloomLensFlareAdvice(
    BloomLensFlareVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur les effets cosmétiques BLOOM (halo autour des zones lumineuses) et LENS FLARE
/// (reflets/halo d'objectif) d'un jeu, selon leur activation et la priorité donnée à la clarté (spec fiches
/// 53–62 — réglages graphiques + règle de vérité fiche 00).
///
/// <para>Position honnête : ce sont des effets de post-traitement BON MARCHÉ (coût GPU négligeable) — ce
/// n'est donc PAS un levier d'images. Leur seul vrai enjeu est la LISIBILITÉ : le bloom peut délaver les
/// scènes lumineuses et le lens flare masquer une partie de la vue (éblouissement). En compétition, les
/// désactiver améliore la visibilité des cibles dans les scènes claires. Sinon, c'est une pure affaire de
/// goût.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — ne les désactivez PAS pour gagner des images
/// (le gain est négligeable), mais pour la clarté ou par préférence. Guidé (options du jeu) ; l'application ne
/// modifie rien. Même famille « clarté visuelle » que <see cref="VisualClarityEffectsAdvisor"/> ; pour la
/// visibilité dans les zones sombres, voir <see cref="ShadowBoostAdvisor"/>.</para>
/// </summary>
public static class BloomLensFlareAdvisor
{
    private const string Guidance =
        " Réglage guidé (options du jeu) ; l'application ne modifie rien. Effets bon marché : les désactiver " +
        "relève de la clarté ou du goût, pas de la cadence. Aucune promesse de FPS.";

    public static BloomLensFlareAdvice Advise(bool bloomEnabled, bool lensFlareEnabled, bool prioritizeClarity)
    {
        if (!bloomEnabled && !lensFlareEnabled)
        {
            return new BloomLensFlareAdvice(BloomLensFlareVerdict.NoneEnabledClearView, false,
                "Ni le bloom ni le lens flare ne sont actifs : la vue est déjà dégagée de ces halos, rien à " +
                "changer." + Guidance);
        }

        if (prioritizeClarity)
        {
            return new BloomLensFlareAdvice(BloomLensFlareVerdict.DisableForClarity, true,
                "Bloom et/ou lens flare actifs alors que vous priorisez la clarté (compétition) : ces effets " +
                "peuvent délaver les scènes lumineuses et masquer une partie de la vue. Désactivez-les pour " +
                "mieux voir les cibles dans les zones claires — c'est un choix de lisibilité, pas un gain " +
                "d'images." + Guidance);
        }

        return new BloomLensFlareAdvice(BloomLensFlareVerdict.CosmeticKeepIfLiked, false,
            "Bloom et/ou lens flare actifs sans priorité à la clarté : ce sont des effets cosmétiques bon " +
            "marché, gardez-les si vous aimez le rendu. Les désactiver relèverait de la lisibilité ou du " +
            "goût, pas de la cadence." + Guidance);
    }
}
