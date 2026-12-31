namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur Steam Input (couche logicielle de remappage/traduction de manette).</summary>
public enum SteamInputVerdict
{
    /// <summary>Activé alors que la manette fonctionne nativement et sans besoin de remappage : couche redondante à désactiver.</summary>
    DisableRedundantLayer,
    /// <summary>Activé et réellement utile (compatibilité ou remappage) : à garder.</summary>
    KeepForCompatOrRemap,
    /// <summary>Désactivé alors que la manette a besoin de traduction ou de remappage : à activer.</summary>
    EnableForCompatOrRemap,
    /// <summary>Désactivé, manette native et aucun remappage voulu : configuration correcte, rien à faire.</summary>
    DisabledAndNativeFine
}

/// <summary>Bilan de Steam Input + conseil guidé.</summary>
public sealed record SteamInputAdvice(
    SteamInputVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur STEAM INPUT — la couche LOGICIELLE de remappage/traduction que Steam insère entre la
/// manette et le jeu — d'après trois faits : la manette est-elle reconnue NATIVEMENT par le jeu (XInput), un
/// remappage personnalisé ou une compatibilité est-il NÉCESSAIRE (manette PlayStation/Switch sur un jeu XInput,
/// bindings/gyroscope sur mesure), et Steam Input est-il actuellement activé pour ce jeu (spec fiche compl. —
/// périphériques d'entrée + règle de vérité fiche 00).
///
/// <para>Position honnête : Steam Input est un COMPROMIS, pas un interrupteur universel. Quand la manette
/// fonctionne déjà nativement et qu'aucun remappage n'est voulu, la couche est REDONDANTE et peut ajouter un
/// peu de latence d'entrée voire des doubles saisies : la désactiver par jeu est préférable. Mais quand la
/// manette a besoin d'une traduction (DualSense/DualShock/Switch Pro sur un jeu qui n'attend que XInput) ou
/// qu'on veut des bindings/gyroscope personnalisés, Steam Input apporte exactement cela : il faut le garder.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — cela concerne la LATENCE D'ENTRÉE et la
/// COMPATIBILITÉ, pas la cadence d'images. Distinct de <see cref="ControllerConnectionAdvisor"/> (connexion
/// PHYSIQUE : filaire / dongle / Bluetooth) : ici c'est la couche LOGICIELLE. Réglage guidé (paramètres de
/// manette par jeu dans Steam), réversible ; l'application ne modifie rien.</para>
/// </summary>
public static class SteamInputAdvisor
{
    private const string Guidance =
        " Réglage guidé (paramètres de manette par jeu dans Steam), réversible ; l'application ne modifie rien. " +
        "Compromis de LATENCE D'ENTRÉE et de COMPATIBILITÉ, pas de performance : aucune promesse de FPS.";

    public static SteamInputAdvice Advise(
        bool steamInputEnabled,
        bool controllerWorksNatively,
        bool needsRemappingOrCompat)
    {
        // Steam Input est bénéfique s'il apporte une compatibilité manquante OU un remappage voulu.
        bool beneficial = needsRemappingOrCompat || !controllerWorksNatively;

        if (steamInputEnabled)
        {
            return beneficial
                ? new SteamInputAdvice(SteamInputVerdict.KeepForCompatOrRemap, false,
                    "Steam Input activé et réellement utile (il traduit une manette non native et/ou fournit vos " +
                    "remappages) : à garder, il apporte la compatibilité ou les bindings dont vous avez besoin." +
                    Guidance)
                : new SteamInputAdvice(SteamInputVerdict.DisableRedundantLayer, true,
                    "Steam Input activé alors que la manette fonctionne déjà nativement et qu'aucun remappage " +
                    "n'est voulu : la couche de traduction est redondante et peut ajouter un peu de latence " +
                    "d'entrée, voire des doubles saisies. Désactivez Steam Input pour ce jeu." + Guidance);
        }

        return beneficial
            ? new SteamInputAdvice(SteamInputVerdict.EnableForCompatOrRemap, true,
                "Steam Input désactivé alors que la manette a besoin d'une traduction (type PlayStation/Switch " +
                "sur un jeu XInput) ou que vous voulez des remappages : activez Steam Input pour ce jeu, sinon la " +
                "manette ne sera pas bien reconnue ou vos bindings seront indisponibles." + Guidance)
            : new SteamInputAdvice(SteamInputVerdict.DisabledAndNativeFine, false,
                "Steam Input désactivé, manette reconnue nativement et aucun remappage voulu : configuration " +
                "correcte (chemin d'entrée le plus direct). Rien à faire." + Guidance);
    }
}
