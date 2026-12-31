using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur la gradation locale (local dimming / FALD) de l'écran.</summary>
public enum LocalDimmingVerdict
{
    /// <summary>Non prise en charge : rien à régler.</summary>
    NotSupportedNotApplicable,
    /// <summary>Active, compétition, halo ou latence observés : la couper pour la régularité.</summary>
    DisableForCompetitiveConsistency,
    /// <summary>Active, compétition, aucun symptôme : surveiller le halo/la latence, choix optionnel.</summary>
    CompetitiveWatchButOptional,
    /// <summary>Désactivée en compétition : bon pour la régularité et la latence.</summary>
    CompetitiveOffGoodForConsistency,
    /// <summary>Active en usage immersif/HDR : contraste accru, à garder (halo inhérent au nombre de zones).</summary>
    ImmersiveKeepForContrast,
    /// <summary>Désactivée en usage immersif/HDR : contraste laissé de côté, activation optionnelle.</summary>
    ImmersiveOffOptionalEnable
}

/// <summary>Bilan de la gradation locale + conseil guidé.</summary>
public sealed record LocalDimmingAdvice(
    LocalDimmingVerdict Verdict,
    bool ChangeSuggested,
    UsageScenario Scenario,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la GRADATION LOCALE de l'écran (local dimming — matriciel « FALD » ou en bordure),
/// qui éteint/atténue des zones du rétroéclairage pour creuser les noirs et le contraste, d'après sa prise en
/// charge, son activation, le scénario et un éventuel symptôme (halo/latence) observé (spec fiche 23 —
/// affichage + règle de vérité fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>La gradation locale améliore réellement le CONTRASTE (noirs plus profonds), surtout en HDR et dans
/// les contenus sombres immersifs.</item>
/// <item>Contreparties : sur certains écrans elle ajoute de la LATENCE de traitement (l'algorithme analyse
/// l'image), et elle crée un HALO (blooming) autour des objets clairs sur fond sombre — d'autant plus marqué
/// que les zones sont peu nombreuses. Beaucoup d'écrans ne l'appliquent d'ailleurs qu'en HDR.</item>
/// <item>En compétition, régularité et faible latence priment : la couper donne l'image la plus constante.
/// En usage immersif/HDR, la garder vaut en général le compromis.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — c'est du traitement côté AFFICHAGE, pas de la
/// cadence. Le changement n'est suggéré que si la gradation est active EN COMPÉTITION (ou mixte) ET qu'un halo
/// ou une latence sont observés ; ailleurs c'est un compromis contraste/latence assumé. Distinct de
/// <see cref="HdrAdvisor"/> (activation du HDR), <see cref="MonitorInputLagModeAdvisor"/> (mode faible latence
/// OSD) et <see cref="MonitorOverdriveAdvisor"/> (temps de réponse des pixels). Réglage guidé (menu OSD de
/// l'écran) ; l'application ne modifie rien.</para>
/// </summary>
public static class LocalDimmingAdvisor
{
    private const string Guidance =
        " Réglage guidé (menu OSD de l'écran : gradation locale / local dimming), réversible ; l'application ne " +
        "modifie rien. C'est du traitement côté affichage (contraste), pas de la cadence : aucune promesse de FPS.";

    public static LocalDimmingAdvice Advise(bool localDimmingSupported, bool localDimmingEnabled,
        UsageScenario scenario, bool bloomingOrLagObserved)
    {
        if (!localDimmingSupported)
        {
            return new LocalDimmingAdvice(LocalDimmingVerdict.NotSupportedNotApplicable, false, scenario,
                "L'écran ne propose pas de gradation locale : rien à régler ici. Le contraste dépend alors du type "
                + "de dalle (un panneau OLED, par exemple, gère le noir par pixel, sans gradation de " +
                "rétroéclairage)." + Guidance);
        }

        bool competitive = scenario is UsageScenario.Competitive or UsageScenario.Mixed;

        if (localDimmingEnabled)
        {
            if (competitive)
            {
                if (bloomingOrLagObserved)
                {
                    return new LocalDimmingAdvice(LocalDimmingVerdict.DisableForCompetitiveConsistency, true, scenario,
                        "Gradation locale active en contexte compétitif, avec un halo (blooming) ou une latence " +
                        "constatés : désactivez-la pour obtenir l'image la plus régulière et la latence " +
                        "d'affichage la plus basse. Vous perdez un peu de contraste, mais en compétition la " +
                        "constance prime." + Guidance);
                }

                return new LocalDimmingAdvice(LocalDimmingVerdict.CompetitiveWatchButOptional, false, scenario,
                    "Gradation locale active en contexte compétitif sans symptôme : c'est un choix optionnel. La " +
                    "couper donne l'image la plus constante et la latence la plus basse ; si vous ne constatez ni " +
                    "halo ni latence, la laisser est aussi acceptable — surveillez simplement le halo autour des " +
                    "éléments clairs." + Guidance);
            }

            return new LocalDimmingAdvice(LocalDimmingVerdict.ImmersiveKeepForContrast, false, scenario,
                "Gradation locale active en usage immersif/HDR : à garder, elle creuse les noirs et le contraste. " +
                "Un léger halo autour des objets clairs sur fond sombre est inhérent à la technologie (d'autant " +
                "plus visible que les zones sont peu nombreuses) ; c'est un compromis généralement gagnant pour " +
                "les contenus HDR et sombres." + Guidance);
        }

        if (competitive)
        {
            return new LocalDimmingAdvice(LocalDimmingVerdict.CompetitiveOffGoodForConsistency, false, scenario,
                "Gradation locale désactivée en contexte compétitif : bon choix pour la régularité de l'image et " +
                "la latence d'affichage. Vous pourrez l'activer ponctuellement pour profiter du contraste dans un " +
                "contenu HDR ou un jeu immersif." + Guidance);
        }

        return new LocalDimmingAdvice(LocalDimmingVerdict.ImmersiveOffOptionalEnable, false, scenario,
            "Gradation locale disponible mais désactivée en usage immersif/HDR : vous laissez du contraste de " +
            "côté. L'activer approfondit les noirs (surtout en HDR) ; gardez à l'esprit le possible halo autour " +
            "des objets clairs et, sur certains écrans, un petit surcoût de latence d'affichage." + Guidance);
    }
}
