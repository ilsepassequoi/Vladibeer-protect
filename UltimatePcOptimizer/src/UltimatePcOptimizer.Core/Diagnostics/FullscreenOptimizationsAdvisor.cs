namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur les optimisations plein écran (FSO) d'un jeu.</summary>
public enum FullscreenOptimizationsVerdict
{
    /// <summary>FSO actives, aucun symptôme : bon défaut, à laisser.</summary>
    EnabledNoSymptomKeep,
    /// <summary>FSO actives mais symptôme signalé : essai ciblé en les désactivant.</summary>
    EnabledWithSymptomTryDisabling,
    /// <summary>FSO désactivées, symptôme persistant : réactiver (cause ailleurs).</summary>
    DisabledSymptomPersistsReconsider,
    /// <summary>FSO désactivées sans symptôme : tweak placebo, réactiver.</summary>
    DisabledNoSymptomPlacebo
}

/// <summary>Bilan des optimisations plein écran + conseil guidé.</summary>
public sealed record FullscreenOptimizationsAdvice(
    FullscreenOptimizationsVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, piloté par le SYMPTÔME, sur les OPTIMISATIONS PLEIN ÉCRAN (FSO) d'un jeu — la case
/// « Désactiver les optimisations plein écran » de l'onglet Compatibilité du .exe —, d'après son état et un
/// éventuel symptôme signalé pour CE jeu (spec fiche 65 — modes de rendu + règle de vérité fiche 00).
///
/// <para>Position honnête (anti-placebo) :
/// <list type="bullet">
/// <item>Les FSO sont généralement le BON défaut : en plein écran, Windows route le jeu via un modèle de
/// présentation optimisé (flip) proche de l'exclusif — faible latence ET alt-tab/overlays fluides.</item>
/// <item>Les désactiver force un vrai plein écran exclusif, ce qui n'aide que dans des cas PRÉCIS : certains
/// jeux saccadent, ont des soucis d'overlay, ou une synchro adaptative (G-Sync/FreeSync) capricieuse sous FSO.
/// C'est une étape de DÉPANNAGE pour un symptôme, pas un « boost de FPS » universel.</item>
/// <item>Désactiver les FSO pour tous les jeux « par principe » est un placebo qui peut même nuire (on perd le
/// chemin de composition plus fluide, l'alt-tab devient moins propre).</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — c'est un réglage de CHEMIN DE PRÉSENTATION
/// (latence/saccade/overlay), pas un levier de cadence. On ne désactive JAMAIS « par précaution » : le
/// changement n'est suggéré qu'en réaction à un symptôme (essai ciblé), ou pour REVENIR en arrière quand une
/// désactivation ne sert à rien (placebo) ou n'a pas résolu le symptôme. Distinct de la règle de mode de rendu
/// (<c>GameRenderModeRule</c>, plein écran exclusif + V-Sync), de <see cref="FrameGenerationAdvisor"/>, et de
/// <see cref="WindowedGameOptimizationsAdvisor"/> — ce dernier porte sur la fonction Windows 11 côté PARAMÈTRES
/// pour les jeux FENÊTRÉS/sans bordure, alors qu'ici il s'agit de la case PAR .exe qui concerne le chemin du
/// plein écran EXCLUSIF.
/// Réglage guidé (onglet Compatibilité du .exe du jeu, PAR application) ; l'application ne modifie rien.</para>
/// </summary>
public static class FullscreenOptimizationsAdvisor
{
    private const string Guidance =
        " Réglage guidé (onglet Compatibilité du .exe du jeu, par application), réversible ; l'application ne " +
        "modifie rien. C'est un réglage de chemin de présentation (latence/saccade/overlay), pas de cadence : " +
        "aucune promesse de FPS.";

    public static FullscreenOptimizationsAdvice Advise(bool fsoDisabled, bool symptomReported)
    {
        if (!fsoDisabled)
        {
            if (symptomReported)
            {
                return new FullscreenOptimizationsAdvice(
                    FullscreenOptimizationsVerdict.EnabledWithSymptomTryDisabling, true,
                    "Optimisations plein écran actives et un symptôme est signalé pour ce jeu (saccade, souci " +
                    "d'overlay ou de synchro adaptative) : comme essai CIBLÉ, désactivez-les pour CE jeu (cela " +
                    "force un plein écran exclusif) et voyez si le problème disparaît. À ne faire que pour ce " +
                    "jeu, pas globalement." + Guidance);
            }

            return new FullscreenOptimizationsAdvice(
                FullscreenOptimizationsVerdict.EnabledNoSymptomKeep, false,
                "Optimisations plein écran actives et aucun symptôme : laissez-les — c'est le bon défaut " +
                "(modèle de présentation optimisé, faible latence et alt-tab/overlays fluides). On ne les " +
                "désactive pas « par précaution »." + Guidance);
        }

        if (symptomReported)
        {
            return new FullscreenOptimizationsAdvice(
                FullscreenOptimizationsVerdict.DisabledSymptomPersistsReconsider, true,
                "Optimisations plein écran déjà désactivées mais le symptôme persiste : la cause est ailleurs. " +
                "Réactivez-les (pour retrouver le chemin de présentation plus fluide) et cherchez le vrai " +
                "responsable (pilote, overlay, synchro)." + Guidance);
        }

        return new FullscreenOptimizationsAdvice(
            FullscreenOptimizationsVerdict.DisabledNoSymptomPlacebo, true,
            "Optimisations plein écran désactivées alors qu'aucun symptôme ne le justifie : c'est un tweak " +
            "placebo (souvent copié de guides « FPS »). Réactivez-les — vous perdez sinon le chemin de " +
            "composition plus fluide et un meilleur alt-tab pour rien." + Guidance);
    }
}
