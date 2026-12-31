namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le snapping d'angle (prédiction) et le lissage de la souris.</summary>
public enum AngleSnappingVerdict
{
    /// <summary>Snapping d'angle ET lissage désactivés : idéal pour la visée, rien à faire.</summary>
    BothOffIdeal,
    /// <summary>Snapping d'angle actif : le désactiver (il redresse le mouvement réel).</summary>
    DisableAngleSnapping,
    /// <summary>Lissage actif : le désactiver (il ajoute de la latence et altère le mouvement).</summary>
    DisableSmoothing,
    /// <summary>Les deux actifs : désactiver le snapping d'angle et le lissage.</summary>
    DisableBoth
}

/// <summary>Bilan du snapping d'angle / lissage + conseil guidé.</summary>
public sealed record AngleSnappingAdvice(
    AngleSnappingVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le SNAPPING D'ANGLE (aussi appelé « prédiction ») et le LISSAGE / filtrage de
/// mouvement de la souris — des fonctions du FIRMWARE / logiciel de la souris qui modifient le mouvement
/// signalé — d'après leur état d'activation (spec fiche 67 — entrées/périphériques + règle de vérité fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Le snapping d'angle (prédiction) redresse les mouvements presque droits : pratique pour tracer des
/// lignes, mais NÉFASTE pour la visée car il altère votre entrée réelle. À désactiver pour viser.</item>
/// <item>Le lissage / filtrage interpole le mouvement : il ajoute de la latence et « molle » la visée. À
/// désactiver pour une entrée nette et 1:1.</item>
/// <item>La plupart des souris de jeu modernes livrent ces deux fonctions DÉSACTIVÉES par défaut ; les couper
/// restaure une entrée fidèle mais n'apporte AUCUN gain de performance.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — cela touche la fidélité/latence de l'entrée,
/// pas la cadence. Guidé et réversible (logiciel de la souris) ; l'application ne modifie rien. Ce sont des
/// fonctions du FIRMWARE de la souris, distinctes des réglages de Windows : <see cref="RawInputAdvisor"/>
/// (API d'entrée brute du système) et <see cref="PointerPrecisionAdvisor"/> (accélération du pointeur de
/// Windows).</para>
/// </summary>
public static class AngleSnappingAdvisor
{
    private const string Guidance =
        " Réglage guidé et réversible (logiciel de la souris) ; l'application ne modifie rien. Cela touche la " +
        "fidélité et la latence de l'entrée, pas la cadence : aucune promesse de FPS.";

    public static AngleSnappingAdvice Advise(bool angleSnappingEnabled, bool mouseSmoothingEnabled)
    {
        if (angleSnappingEnabled && mouseSmoothingEnabled)
        {
            return new AngleSnappingAdvice(AngleSnappingVerdict.DisableBoth, true,
                "Snapping d'angle (prédiction) ET lissage actifs : désactivez les deux. Le snapping redresse " +
                "votre mouvement réel et le lissage ajoute de la latence — tous deux nuisent à la visée. Une " +
                "fois coupés, l'entrée redevient fidèle et 1:1." + Guidance);
        }

        if (angleSnappingEnabled)
        {
            return new AngleSnappingAdvice(AngleSnappingVerdict.DisableAngleSnapping, true,
                "Snapping d'angle (prédiction) actif : désactivez-le. Il redresse les mouvements presque " +
                "droits — utile pour tracer, néfaste pour viser car il altère votre entrée réelle." + Guidance);
        }

        if (mouseSmoothingEnabled)
        {
            return new AngleSnappingAdvice(AngleSnappingVerdict.DisableSmoothing, true,
                "Lissage / filtrage de mouvement actif : désactivez-le. Il interpole le mouvement, ajoute de " +
                "la latence et « molle » la visée ; le couper rend l'entrée nette et 1:1." + Guidance);
        }

        return new AngleSnappingAdvice(AngleSnappingVerdict.BothOffIdeal, false,
            "Snapping d'angle et lissage déjà désactivés : idéal pour la visée, rien à faire. L'entrée est " +
            "fidèle et 1:1." + Guidance);
    }
}
