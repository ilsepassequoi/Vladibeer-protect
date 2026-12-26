namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le profil mémoire haute vitesse (XMP / EXPO).</summary>
public enum MemoryProfileVerdict
{
    /// <summary>Aucun profil XMP/EXPO exposé : la mémoire tourne à son socle JEDEC.</summary>
    NoRatedProfile,
    /// <summary>Profil disponible mais non activé : la mémoire tourne sous sa vitesse nominale.</summary>
    AvailableEnableRecommended,
    /// <summary>Profil déjà activé : la mémoire tourne à sa vitesse nominale.</summary>
    AlreadyAtRatedSpeed
}

/// <summary>Bilan du profil mémoire + conseil guidé.</summary>
public sealed record MemoryProfileAdvice(
    MemoryProfileVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le PROFIL MÉMOIRE HAUTE VITESSE (Intel XMP / AMD EXPO) du BIOS/UEFI, d'après qu'un
/// profil nominal est exposé et qu'il est activé (spec fiche 21 — mémoire + règle de vérité fiche 00).
///
/// <para>C'est un VRAI levier, pas un placebo : sans profil activé, les barrettes tournent à la vitesse de
/// repli JEDEC (p. ex. 4800 MT/s) au lieu de leur vitesse nominale annoncée (p. ex. 6000 MT/s). Activer le
/// profil fait tourner la mémoire à la vitesse pour laquelle elle a été achetée.</para>
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Une mémoire plus rapide aide SURTOUT quand le CPU est le goulot et améliore souvent la régularité des
/// temps d'image (les « 1% lows ») ; l'effet VARIE selon le jeu et le CPU et n'est pas un nombre d'images
/// garanti.</item>
/// <item>Contrepartie annoncée : un profil est un léger surcadençage de la mémoire ; il faut VÉRIFIER la
/// stabilité (un démarrage qui échoue se récupère en réinitialisant le CMOS), et toutes les combinaisons
/// carte/CPU/barrettes ne tiennent pas la vitesse maximale.</item>
/// <item>Sans profil exposé, le socle JEDEC est la base supportée : rien à « activer » à l'aveugle.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS chiffrée ; on parle de vitesse mémoire et de
/// régularité, pas d'un gain d'images garanti. Le changement n'est suggéré que lorsqu'un profil est disponible
/// et inactif. Distinct de <see cref="MemoryCapacityAdvisor"/> (quantité de RAM) et de
/// <see cref="MemoryCompressionAdvisor"/>. Réglage guidé (BIOS/UEFI, réversible via réinitialisation du CMOS) ;
/// l'application ne modifie rien, elle oriente.</para>
/// </summary>
public static class MemoryProfileAdvisor
{
    private const string Guidance =
        " Réglage guidé (BIOS/UEFI : activer le profil XMP/EXPO), réversible en réinitialisant le CMOS ; " +
        "l'application ne touche pas au BIOS. On parle de vitesse mémoire et de régularité, pas d'un gain " +
        "d'images garanti : aucune promesse de FPS.";

    public static MemoryProfileAdvice Advise(bool ratedProfileAvailable, bool ratedProfileEnabled)
    {
        if (!ratedProfileAvailable)
        {
            return new MemoryProfileAdvice(MemoryProfileVerdict.NoRatedProfile, false,
                "Aucun profil XMP/EXPO n'est exposé : la mémoire tourne à son socle JEDEC, qui est sa base " +
                "supportée. Rien à activer à l'aveugle ici." + Guidance);
        }

        if (!ratedProfileEnabled)
        {
            return new MemoryProfileAdvice(MemoryProfileVerdict.AvailableEnableRecommended, true,
                "Un profil XMP/EXPO est disponible mais non activé : la mémoire tourne sous sa vitesse " +
                "nominale (repli JEDEC). L'activer la fait tourner à la vitesse annoncée — cela aide surtout " +
                "quand le CPU est le goulot et améliore souvent la régularité des temps d'image (« 1% lows »), " +
                "l'effet variant selon le jeu. Vérifiez la stabilité après activation (un démarrage raté se " +
                "récupère en réinitialisant le CMOS)." + Guidance);
        }

        return new MemoryProfileAdvice(MemoryProfileVerdict.AlreadyAtRatedSpeed, false,
            "Le profil XMP/EXPO est déjà activé : la mémoire tourne à sa vitesse nominale, c'est le bon état. " +
            "Rien à changer." + Guidance);
    }
}
