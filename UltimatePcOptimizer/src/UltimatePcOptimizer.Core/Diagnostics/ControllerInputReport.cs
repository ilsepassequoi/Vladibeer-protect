namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>État global de la chaîne d'entrée manette pour le jeu.</summary>
public enum ControllerInputReadiness
{
    /// <summary>Aucun réglage manette à revoir : connexion, zone morte et couche Steam Input cohérentes.</summary>
    InputChainReady,
    /// <summary>Au moins un réglage manette mérite une correction.</summary>
    SettingsToAdjust
}

/// <summary>Bilan composé de la chaîne d'entrée manette.</summary>
public sealed record ControllerInputAssessment(
    ControllerInputReadiness Readiness,
    int FlaggedSettingCount,
    string PrimaryStep,
    string Summary);

/// <summary>
/// COMPOSE, sans rien recalculer, les trois leviers d'ENTRÉE MANETTE — CONNEXION
/// (<see cref="ControllerConnectionAdvisor"/>) → ZONE MORTE / dérive du stick
/// (<see cref="ControllerDeadzoneAdvisor"/>) → couche STEAM INPUT (<see cref="SteamInputAdvisor"/>) — en UN état
/// de chaîne d'entrée lisible + UNE étape prioritaire, pour répondre à « ma manette est-elle bien réglée pour
/// le jeu, et que corriger d'abord ? » (spec fiches entrée/périphériques + règle de vérité fiche 00).
///
/// <para>C'est le troisième membre de la famille des bilans d'entrée, aux côtés de
/// <see cref="InputLatencyReport"/> (SOURIS) et <see cref="KeyboardInputReport"/> (CLAVIER). L'ordre affiché va
/// du plus physique au plus logiciel : la connexion (lien filaire/dongle/Bluetooth : latence et coupures)
/// d'abord, puis la zone morte (dérive ou flou au centre du stick, un défaut de visée), enfin la couche Steam
/// Input (compatibilité / remappage). L'étape mise en avant suit cet ordre et reprend MOT POUR MOT le conseil du
/// premier levier à revoir déjà vérifié ; le résumé n'énumère que des verdicts. (La bande passante du
/// contrôleur USB hôte relève, elle, de <see cref="UsbControllerSharingAdvisor"/> et n'entre pas ici.)</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — tout est cadré en LATENCE et FIABILITÉ de
/// l'entrée, pas en images par seconde. Rejette les entrées nulles. Ce n'est pas un conseiller (hors garde-fou
/// de catalogue) mais il porte son propre test anti-promesse de FPS (sur l'étape ET le résumé). Chaque action
/// reste GUIDÉE (branchement, logiciel de la manette, Steam) ; l'application ne modifie rien.</para>
/// </summary>
public static class ControllerInputReport
{
    public static ControllerInputAssessment Evaluate(
        ControllerConnectionAdvice connection,
        ControllerDeadzoneAdvice deadzone,
        SteamInputAdvice steamInput)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(deadzone);
        ArgumentNullException.ThrowIfNull(steamInput);

        int flagged =
            (connection.ChangeSuggested ? 1 : 0) +
            (deadzone.ChangeSuggested ? 1 : 0) +
            (steamInput.ChangeSuggested ? 1 : 0);

        ControllerInputReadiness readiness =
            flagged > 0 ? ControllerInputReadiness.SettingsToAdjust : ControllerInputReadiness.InputChainReady;

        // Ordre d'urgence : connexion -> zone morte -> Steam Input.
        string step =
            connection.ChangeSuggested ? connection.Advice
            : deadzone.ChangeSuggested ? deadzone.Advice
            : steamInput.ChangeSuggested ? steamInput.Advice
            : "Aucun réglage manette à revoir : la connexion, la zone morte du stick et la couche Steam Input " +
              "sont cohérentes pour le jeu. Réglages guidés (branchement, logiciel de la manette, Steam), " +
              "réversibles ; l'application ne modifie rien.";

        return new ControllerInputAssessment(readiness, flagged, step, BuildSummary(connection, deadzone, steamInput));
    }

    private static string BuildSummary(
        ControllerConnectionAdvice connection,
        ControllerDeadzoneAdvice deadzone,
        SteamInputAdvice steamInput)
    {
        string connLabel = connection.ChangeSuggested ? "connexion a revoir" : "connexion ok";
        string dzLabel = deadzone.ChangeSuggested ? "zone morte a revoir" : "zone morte ok";
        string siLabel = steamInput.ChangeSuggested ? "Steam Input a revoir" : "Steam Input ok";

        string priority =
            connection.ChangeSuggested ? "Priorite : la connexion (latence / coupures)."
            : deadzone.ChangeSuggested ? "Priorite : la zone morte du stick."
            : steamInput.ChangeSuggested ? "Priorite : la couche Steam Input."
            : "Chaine d'entree manette coherente.";

        return $"Chaine d'entree manette : {connLabel} \u00b7 {dzLabel} \u00b7 {siLabel}. {priority} " +
               "Ordre indicatif : connexion \u2192 zone morte \u2192 Steam Input ; latence et fiabilite de " +
               "l'entree, pas d'images par seconde.";
    }
}
