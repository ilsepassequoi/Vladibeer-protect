namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le bridage sRGB d'un écran à gamme de couleurs étendue.</summary>
public enum SrgbClampVerdict
{
    /// <summary>Écran à gamme standard (~sRGB) : rien à brider.</summary>
    StandardGamutNoClampNeeded,
    /// <summary>Gamme étendue, mode HDR actif : la couleur est gérée par le système.</summary>
    WideGamutHdrManaged,
    /// <summary>Gamme étendue, bridage sRGB actif : couleurs SDR fidèles.</summary>
    WideGamutClampedAccurate,
    /// <summary>Gamme étendue sans bridage : contenu SDR sursaturé.</summary>
    WideGamutUnclampedOversaturated
}

/// <summary>Bilan du bridage sRGB + conseil guidé.</summary>
public sealed record SrgbClampAdvice(
    SrgbClampVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le BRIDAGE sRGB d'un écran à GAMME DE COULEURS ÉTENDUE (wide gamut, ex. forte
/// couverture DCI-P3 ou Adobe RGB), d'après le type de dalle, l'activation d'un mode sRGB et l'état HDR (spec
/// fiche 23 — écrans/couleur + règle de vérité fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>En SDR, Windows n'applique AUCUNE gestion des couleurs aux jeux : sur une dalle à gamme étendue, le
/// contenu standard paraît SURSATURÉ (rouges/verts trop vifs) car les couleurs sont étirées sur toute la gamme
/// de la dalle.</item>
/// <item>Le correctif fiable est le MODE sRGB (émulation/clamp) de l'écran lui-même, via son menu (OSD) : il
/// restreint la dalle à l'espace sRGB et rend les couleurs fidèles. Un profil ICC du bureau ne suffit pas, car
/// la plupart des jeux l'ignorent.</item>
/// <item>En HDR, c'est différent : Windows gère alors les couleurs (le contenu SDR est converti par tonemap),
/// donc la sursaturation du bureau n'est pas le problème habituel.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — il s'agit de FIDÉLITÉ des couleurs (purement
/// visuel), pas de cadence ni de latence. Le changement n'est suggéré que pour une dalle à gamme étendue en SDR
/// sans bridage (sursaturation). Distinct de <see cref="ColorRangeAdvisor"/> (plage RVB complète/limitée),
/// <see cref="ChromaSubsamplingAdvisor"/> (sous-échantillonnage) et <see cref="ColorBitDepthAdvisor"/> (profondeur).
/// Réglage guidé (menu/OSD de l'écran) ; l'application ne modifie rien.</para>
/// </summary>
public static class SrgbClampAdvisor
{
    private const string Guidance =
        " Réglage guidé (menu/OSD de l'écran), réversible ; l'application ne modifie rien. Il s'agit de fidélité " +
        "des couleurs (purement visuel), pas de cadence : aucune promesse de FPS.";

    public static SrgbClampAdvice Advise(bool wideGamutPanel, bool srgbClampActive, bool hdrActive)
    {
        if (!wideGamutPanel)
        {
            return new SrgbClampAdvice(SrgbClampVerdict.StandardGamutNoClampNeeded, false,
                "Dalle a gamme de couleurs standard (proche sRGB) : le contenu SDR n'est pas sursature, il n'y a " +
                "rien a brider." + Guidance);
        }

        if (hdrActive)
        {
            return new SrgbClampAdvice(SrgbClampVerdict.WideGamutHdrManaged, false,
                "Dalle a gamme etendue, mais le mode HDR est actif : Windows gere alors les couleurs (conversion " +
                "par tonemap du contenu SDR), donc la sursaturation du bureau n'est pas le probleme habituel. Le " +
                "bridage sRGB concerne surtout le mode SDR." + Guidance);
        }

        if (srgbClampActive)
        {
            return new SrgbClampAdvice(SrgbClampVerdict.WideGamutClampedAccurate, false,
                "Dalle a gamme etendue avec le mode sRGB (bridage) actif : le contenu SDR s'affiche avec des " +
                "couleurs fideles (non sursaturees). Bon reglage, rien a changer." + Guidance);
        }

        return new SrgbClampAdvice(SrgbClampVerdict.WideGamutUnclampedOversaturated, true,
            "Dalle a gamme etendue en SDR sans bridage : le contenu standard parait sursature (rouges/verts " +
            "trop vifs) car Windows n'applique aucune gestion des couleurs aux jeux. Activez le mode sRGB " +
            "(emulation) de l'ecran dans son menu pour des couleurs fideles ; un profil ICC du bureau ne suffit " +
            "pas, les jeux l'ignorent le plus souvent." + Guidance);
    }
}
