namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Conseil sur la source d'alimentation (secteur vs batterie).</summary>
public enum PowerSourceVerdict
{
    /// <summary>PC fixe : toujours sur secteur, rien à signaler.</summary>
    DesktopNotApplicable,

    /// <summary>Portable sur secteur : idéal.</summary>
    PluggedInOptimal,

    /// <summary>Portable sur batterie : branchement conseillé.</summary>
    OnBatteryPlugInRecommended
}

/// <summary>Résultat de <see cref="PowerSourceAdvisor.Advise"/>.</summary>
/// <param name="Verdict">PC fixe / Sur secteur / Sur batterie.</param>
/// <param name="IsLaptop">Vrai si la machine est un portable.</param>
/// <param name="OnBattery">Vrai si la machine est actuellement sur batterie.</param>
/// <param name="Advice">Explication honnête, guidée.</param>
public sealed record PowerSourceAdvice(
    PowerSourceVerdict Verdict,
    bool IsLaptop,
    bool OnBattery,
    string Advice);

/// <summary>
/// Conseille sur la source d'alimentation pour le jeu, pour les portables (thème alimentation). Fait
/// réel et documenté, pas un placebo : sur batterie, Windows et le firmware <b>brident la puissance
/// CPU/GPU</b> pour préserver l'autonomie, ce qui abaisse les fréquences soutenues et provoque des
/// à-coups. Le conseil honnête est de <b>brancher le secteur</b> pour des performances constantes.
///
/// <para>Logique pure et déterministe : elle lit un état (portable ? sur batterie ?) fourni ailleurs
/// (côté Windows 🔲) et ne change rien. Sur PC fixe, le sujet ne s'applique pas. Conseil <b>guidé</b>,
/// cadré sur la constance des fréquences, jamais sur un nombre de FPS.</para>
/// </summary>
public static class PowerSourceAdvisor
{
    /// <summary>Conseille selon le type de machine et la source d'alimentation actuelle.</summary>
    /// <param name="isLaptop">Vrai si la machine est un portable.</param>
    /// <param name="onBattery">Vrai si la machine est actuellement sur batterie.</param>
    public static PowerSourceAdvice Advise(bool isLaptop, bool onBattery)
    {
        if (!isLaptop)
        {
            return new PowerSourceAdvice(
                PowerSourceVerdict.DesktopNotApplicable,
                false,
                onBattery,
                "PC fixe : alimenté en permanence par le secteur, aucun bridage lié à la batterie. Rien à signaler.");
        }

        return onBattery
            ? new PowerSourceAdvice(
                PowerSourceVerdict.OnBatteryPlugInRecommended,
                true,
                true,
                "Portable sur batterie : Windows et le firmware brident souvent la puissance CPU/GPU pour " +
                "préserver l'autonomie, d'où des fréquences soutenues plus basses et des à-coups. Branchez le " +
                "secteur avant de jouer pour des performances constantes. Ce n'est pas un gain de FPS magique, " +
                "c'est la fin du bridage sur batterie.")
            : new PowerSourceAdvice(
                PowerSourceVerdict.PluggedInOptimal,
                true,
                false,
                "Portable sur secteur : idéal pour des fréquences soutenues et stables. Rien à faire.");
    }
}
