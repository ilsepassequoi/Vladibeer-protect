namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Niveau de préparation des connexions de périphériques pour la latence.</summary>
public enum PeripheralConnectionReadiness
{
    /// <summary>Souris, manette et casque sont tous sur une liaison à faible latence : rien à revoir.</summary>
    AllConnectionsLowLatency,
    /// <summary>Au moins une connexion (Bluetooth en contexte exigeant) mérite d'être reconsidérée.</summary>
    ConnectionsToReconsider
}

/// <summary>Bilan composé des connexions de périphériques.</summary>
public sealed record PeripheralConnectionAssessment(
    PeripheralConnectionReadiness Readiness,
    int FlaggedConnectionCount,
    string PrimaryStep,
    string Summary);

/// <summary>
/// COMPOSE, sans rien recalculer, les trois conseils de CONNEXION des périphériques — SOURIS
/// (<see cref="MouseConnectionAdvisor"/>) → MANETTE (<see cref="ControllerConnectionAdvisor"/>) → CASQUE
/// (<see cref="HeadsetAudioConnectionAdvisor"/>) — en UN niveau de préparation lisible + UNE étape prioritaire,
/// pour répondre à « mes périphériques sont-ils branchés pour une latence minimale ? » (spec fiche 67 —
/// périphériques d'entrée + règle de vérité fiche 00).
///
/// <para>L'ordre suit l'impact typique en jeu : la souris d'abord (le pointage est le plus sensible), puis la
/// manette, puis le casque. L'étape mise en avant reprend MOT POUR MOT le conseil de la première connexion à
/// reconsidérer déjà vérifiée ; le résumé n'énumère que des verdicts (connexion « ok » ou « à revoir »). Rappel
/// commun : filaire &lt; dongle 2,4 GHz &lt; Bluetooth en latence ; le dongle 2,4 GHz moderne est de niveau
/// compétitif — seul le Bluetooth en contexte exigeant est signalé.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — tout est cadré en latence d'entrée / audio, pas
/// en cadence de jeu. Rejette les entrées nulles. Ce n'est pas un conseiller (hors garde-fou de catalogue) mais
/// il porte son propre test anti-promesse de FPS (sur l'étape ET le résumé). Chaque action reste un choix de
/// BRANCHEMENT guidé et réversible ; l'application ne modifie rien.</para>
/// </summary>
public static class PeripheralConnectionReport
{
    public static PeripheralConnectionAssessment Evaluate(
        MouseConnectionAdvice mouse,
        ControllerConnectionAdvice controller,
        HeadsetAudioConnectionAdvice headset)
    {
        ArgumentNullException.ThrowIfNull(mouse);
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(headset);

        int flagged =
            (mouse.ChangeSuggested ? 1 : 0) +
            (controller.ChangeSuggested ? 1 : 0) +
            (headset.ChangeSuggested ? 1 : 0);

        PeripheralConnectionReadiness readiness =
            flagged > 0 ? PeripheralConnectionReadiness.ConnectionsToReconsider
                        : PeripheralConnectionReadiness.AllConnectionsLowLatency;

        // Ordre d'impact : souris -> manette -> casque.
        string step =
            mouse.ChangeSuggested ? mouse.Advice
            : controller.ChangeSuggested ? controller.Advice
            : headset.ChangeSuggested ? headset.Advice
            : "Souris, manette et casque sont tous sur une liaison à faible latence (filaire ou dongle 2,4 GHz, " +
              "ou Bluetooth dans un contexte où il convient) : rien à reconsidérer côté branchement. Rappel : " +
              "filaire < dongle 2,4 GHz < Bluetooth en latence. Choix de branchement guidés, réversibles ; " +
              "l'application ne modifie rien. Latence d'entrée / audio, pas de cadence de jeu : aucune promesse de FPS.";

        return new PeripheralConnectionAssessment(readiness, flagged, step, BuildSummary(mouse, controller, headset));
    }

    private static string BuildSummary(
        MouseConnectionAdvice mouse,
        ControllerConnectionAdvice controller,
        HeadsetAudioConnectionAdvice headset)
    {
        string mouseLabel = mouse.ChangeSuggested ? "souris a revoir" : "souris ok";
        string ctrlLabel = controller.ChangeSuggested ? "manette a revoir" : "manette ok";
        string headsetLabel = headset.ChangeSuggested ? "casque a revoir" : "casque ok";

        string priority =
            mouse.ChangeSuggested ? "Priorite : la connexion de la souris."
            : controller.ChangeSuggested ? "Priorite : la connexion de la manette."
            : headset.ChangeSuggested ? "Priorite : la connexion du casque."
            : "Connexions de peripheriques a faible latence.";

        return $"Connexions peripheriques : {mouseLabel} \u00b7 {ctrlLabel} \u00b7 {headsetLabel}. " +
               $"{priority} Ordre d'impact : souris \u2192 manette \u2192 casque ; reference de latence : " +
               "filaire < dongle 2,4 GHz < Bluetooth ; latence d'entree / audio, pas de performance.";
    }
}
