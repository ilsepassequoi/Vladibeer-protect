namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le démarrage sécurisé (Secure Boot) côté jeu.</summary>
public enum SecureBootGamingVerdict
{
    /// <summary>Plateforme en démarrage hérité (CSM/MBR) : Secure Boot indisponible.</summary>
    NotSupportedLegacyBoot,
    /// <summary>Activé : aucun coût en jeu, bon état.</summary>
    EnabledHealthy,
    /// <summary>Désactivé et un anti-triche l'exige : à activer pour jouer.</summary>
    DisabledRequiredByAnticheatEnable,
    /// <summary>Désactivé sans jeu l'exigeant : aucun coût, activation recommandée mais optionnelle.</summary>
    DisabledNoCostConsiderEnable
}

/// <summary>Bilan du démarrage sécurisé côté jeu + conseil guidé.</summary>
public sealed record SecureBootGamingAdvice(
    SecureBootGamingVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, en anti-placebo, sur le DÉMARRAGE SÉCURISÉ (Secure Boot) du point de vue du JEU,
/// d'après son activation, la prise en charge par la plateforme (UEFI vs démarrage hérité CSM/MBR) et le fait
/// qu'un anti-triche à noyau l'exige ou non (spec fiche 22 — carte mère/sécurité + règle de vérité fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Le Secure Boot n'a AUCUN coût de performance en jeu, activé ou non. « Le désactiver pour gagner des
/// images » est un mythe.</item>
/// <item>Le vrai enjeu est la COMPATIBILITÉ anti-triche : plusieurs anti-triches à noyau l'exigent désormais
/// (Valorant/Vanguard sous Windows 11, Faceit...). Désactivé, ces jeux refusent de se lancer.</item>
/// <item>Sur un système installé en mode hérité (CSM/MBR), activer le Secure Boot peut imposer une conversion
/// du disque (MBR vers GPT) : opération délicate et sensible aux données, à mener à part.</item>
/// <item>Distinct de l'intégrité de la mémoire (VBS/HVCI), qui elle PEUT coûter un peu de performance — ce
/// n'est pas le même réglage.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; le sujet est la compatibilité anti-triche et
/// l'intégrité du démarrage, pas la cadence. Le changement n'est suggéré que si le Secure Boot est désactivé
/// ALORS qu'un anti-triche l'exige. Réglage BIOS/UEFI guidé ; l'application ne modifie NI le BIOS NI le
/// schéma de partition. Réversible côté BIOS.</para>
/// </summary>
public static class SecureBootGamingAdvisor
{
    private const string NoFps =
        " Le sujet est la compatibilité anti-triche et l'intégrité du démarrage, pas la cadence : aucune " +
        "promesse de FPS. Réglage BIOS/UEFI guidé ; l'application ne modifie rien.";

    public static SecureBootGamingAdvice Advise(
        bool secureBootEnabled, bool anticheatRequiresSecureBoot, bool platformSupportsSecureBoot)
    {
        if (!platformSupportsSecureBoot)
        {
            return new SecureBootGamingAdvice(SecureBootGamingVerdict.NotSupportedLegacyBoot, false,
                "Le système démarre en mode hérité (CSM/MBR) : le Secure Boot n'est pas disponible. Pour en " +
                "profiter il faudrait passer en UEFI, ce qui peut exiger de convertir le disque (MBR vers " +
                "GPT) — une opération délicate et sensible aux données, à mener séparément et avec sauvegarde." +
                NoFps);
        }

        if (secureBootEnabled)
        {
            return new SecureBootGamingAdvice(SecureBootGamingVerdict.EnabledHealthy, false,
                "Secure Boot activé : aucun coût de performance en jeu, et c'est de plus en plus exigé par les " +
                "anti-triches à noyau. Rien a changer — le laisser activé est le bon choix." + NoFps);
        }

        if (anticheatRequiresSecureBoot)
        {
            return new SecureBootGamingAdvice(SecureBootGamingVerdict.DisabledRequiredByAnticheatEnable, true,
                "Secure Boot désactivé alors qu'un jeu que vous lancez l'exige (par ex. Valorant/Vanguard sous " +
                "Windows 11, Faceit) : activez-le pour pouvoir jouer. C'est nécessaire à la compatibilité, pas " +
                "un réglage de performance (aucun gain ni perte d'images)." + NoFps);
        }

        return new SecureBootGamingAdvice(SecureBootGamingVerdict.DisabledNoCostConsiderEnable, false,
            "Secure Boot désactivé : le réactiver n'a aucun coût de performance en jeu et renforce l'intégrité " +
            "du démarrage ; ce sera aussi requis si vous jouez un jour à un titre à anti-triche l'exigeant. " +
            "Activation recommandée en général, mais optionnelle pour vos jeux actuels (n'activez pas le CSM " +
            "pour « gagner des images » : c'est un mythe)." + NoFps);
    }
}
