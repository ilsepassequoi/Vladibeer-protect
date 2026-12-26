using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur l'option Windows « Améliorer la précision du pointeur » (accélération souris).</summary>
public enum PointerPrecisionVerdict
{
    /// <summary>Accélération déjà désactivée : mouvement 1:1, rien à faire.</summary>
    AlreadyDisabled,

    /// <summary>Désactivation conseillée (profil visant la constance de visée).</summary>
    DisableRecommended,

    /// <summary>Choix personnel : ni conseillé ni déconseillé pour cet usage.</summary>
    OptionalPreference
}

/// <summary>Résultat de <see cref="PointerPrecisionAdvisor.Advise"/>.</summary>
/// <param name="Verdict">Déjà désactivée / Désactivation conseillée / Choix personnel.</param>
/// <param name="CurrentlyEnabled">Vrai si « Améliorer la précision du pointeur » est actuellement actif.</param>
/// <param name="Advice">Explication honnête, guidée.</param>
public sealed record PointerPrecisionAdvice(
    PointerPrecisionVerdict Verdict,
    bool CurrentlyEnabled,
    string Advice);

/// <summary>
/// Conseille sur l'option Windows « Améliorer la précision du pointeur » (accélération de la souris).
/// Pour la visée compétitive, on la désactive afin d'obtenir un déplacement <b>1:1</b> : la même
/// distance physique donne toujours la même rotation en jeu, ce qui aide la mémoire musculaire. Hors
/// compétition, c'est un confort de bureau que beaucoup préfèrent garder — d'où un conseil nuancé.
///
/// <para>Logique pure et déterministe : elle lit un état (actif/inactif) fourni ailleurs (côté
/// Windows : <c>HKCU\Control Panel\Mouse</c> 🔲) et ne change rien. Conseil <b>guidé et réversible</b>
/// (réglé dans les paramètres de souris Windows) ; honnête : cela concerne la <b>constance de la
/// visée</b>, pas les FPS.</para>
/// </summary>
public static class PointerPrecisionAdvisor
{
    /// <summary>Conseille selon l'état actuel et le profil d'usage.</summary>
    public static PointerPrecisionAdvice Advise(bool enhancePointerPrecisionEnabled, UsageScenario scenario)
    {
        if (!enhancePointerPrecisionEnabled)
        {
            return new PointerPrecisionAdvice(
                PointerPrecisionVerdict.AlreadyDisabled,
                false,
                "« Améliorer la précision du pointeur » est déjà désactivé : le déplacement souris est 1:1, " +
                "idéal pour une visée constante. Rien à faire.");
        }

        bool aimFocused = scenario is UsageScenario.Competitive or UsageScenario.Mixed;

        return aimFocused
            ? new PointerPrecisionAdvice(
                PointerPrecisionVerdict.DisableRecommended,
                true,
                "Pour la visée compétitive, désactivez « Améliorer la précision du pointeur » (accélération) : " +
                "la même distance physique donnera toujours la même rotation, ce qui aide la mémoire musculaire. " +
                "À régler dans les paramètres de souris Windows ; réversible. Ce n'est pas un gain de FPS.")
            : new PointerPrecisionAdvice(
                PointerPrecisionVerdict.OptionalPreference,
                true,
                "« Améliorer la précision du pointeur » est actif. Hors visée compétitive, c'est un confort de " +
                "bureau : à garder ou non selon votre préférence. Sans effet sur les FPS.");
    }
}
