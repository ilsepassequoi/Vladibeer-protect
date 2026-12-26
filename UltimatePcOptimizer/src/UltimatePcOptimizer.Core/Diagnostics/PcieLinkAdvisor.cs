namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le lien PCI Express du GPU (génération et largeur).</summary>
public enum PcieLinkVerdict
{
    /// <summary>Génération ou largeur non lue.</summary>
    Unknown,
    /// <summary>x16 en Gen3 ou plus : lien plein, rien à signaler.</summary>
    HealthyFullLink,
    /// <summary>x8 (ou x12) en Gen3+ : écart négligeable vs x16 sur un GPU moderne.</summary>
    EightLanesNegligible,
    /// <summary>x4 ou moins, ou Gen2/Gen1 : lien anormal, vérifier l'installation.</summary>
    DegradedCheckSeating
}

/// <summary>Bilan du lien PCIe du GPU + conseil guidé.</summary>
public sealed record PcieLinkAdvice(
    PcieLinkVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le LIEN PCI EXPRESS du GPU (génération et nombre de lignes), d'après la génération et
/// la largeur négociées (spec fiche 20 — GPU + règle de vérité fiche 00). Il s'agit de DIAGNOSTIQUER un lien
/// anormal, pas de courir après le Gen4.
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Pour les GPU actuels, l'écart entre Gen3 x16 et Gen4 x16 est négligeable dans la plupart des jeux ;
/// de même x16 vs x8 sur un GPU moderne. Inutile de viser le Gen4 « pour les FPS ».</item>
/// <item>Un lien en x4 (ou moins), ou en Gen2/Gen1 alors que le matériel gère mieux, signale souvent un
/// PROBLÈME : carte mal enfichée, mauvais port (slot du chipset au lieu du slot CPU), riser, ou bride au
/// BIOS. Sur un GPU haut de gamme, cela PEUT coûter des performances.</item>
/// <item>Nuance importante : certains GPU d'entrée de gamme sont NATIVEMENT en x4 (ex. certaines cartes) — un
/// x4 n'est un problème que si le GPU ET le port gèrent davantage.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; le sujet est un lien anormal à vérifier, pas un
/// gain de cadence en visant une génération supérieure. Le changement n'est suggéré que pour VÉRIFIER
/// l'installation quand le lien est dégradé. Vérification physique/BIOS guidée ; l'application ne modifie
/// rien.</para>
/// </summary>
public static class PcieLinkAdvisor
{
    /// <summary>Largeur considérée « pleine ».</summary>
    public const int FullLanes = 16;

    private const string Guidance =
        " Vérification guidée (réenfichage de la carte, port x16 principal, réglage BIOS), physique et " +
        "réversible ; l'application ne modifie rien. Le sujet est un lien anormal, pas une course à la " +
        "génération : aucune promesse de FPS.";

    public static PcieLinkAdvice Advise(int generation, int lanes)
    {
        if (generation <= 0 || lanes <= 0)
        {
            return new PcieLinkAdvice(PcieLinkVerdict.Unknown, false,
                "Lien PCIe inconnu : impossible de conseiller sans la génération et la largeur négociées." +
                Guidance);
        }

        if (generation <= 2 || lanes <= 4)
        {
            return new PcieLinkAdvice(PcieLinkVerdict.DegradedCheckSeating, true,
                "Lien PCIe inhabituellement étroit ou lent (x4 ou moins, ou Gen2/Gen1). Si votre GPU et votre " +
                "port gèrent davantage, cela trahit souvent un souci : carte mal enfichée, port du chipset au " +
                "lieu du slot CPU principal, riser ou bride au BIOS — réenfichez la carte dans le port x16 " +
                "principal et vérifiez le BIOS. À nuancer : certains GPU d'entrée de gamme sont nativement en " +
                "x4, auquel cas c'est normal." + Guidance);
        }

        if (lanes >= FullLanes)
        {
            return new PcieLinkAdvice(PcieLinkVerdict.HealthyFullLink, false,
                "Lien PCIe plein (x16, Gen3 ou plus) : rien a signaler. Viser le Gen4/Gen5 n'apporte rien de " +
                "notable en jeu par rapport au Gen3 x16." + Guidance);
        }

        return new PcieLinkAdvice(PcieLinkVerdict.EightLanesNegligible, false,
            "Lien PCIe en x8 (Gen3 ou plus) : sur un GPU moderne, l'écart avec le x16 est négligeable dans la " +
            "plupart des jeux. C'est courant sur certaines cartes mères et ce n'est pas un problème." + Guidance);
    }
}
