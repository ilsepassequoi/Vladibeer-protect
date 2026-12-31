namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Méthode de suppression d'arrière-plan de la webcam.</summary>
public enum BackgroundRemovalMethod
{
    /// <summary>Aucune : l'arrière-plan réel est visible.</summary>
    None,
    /// <summary>Incrustation couleur (chroma key) avec un vrai fond vert/bleu.</summary>
    ChromaKeyWithScreen,
    /// <summary>Incrustation couleur SANS fond uni dédié (on « clé » un décor quelconque).</summary>
    ChromaKeyNoScreen,
    /// <summary>Suppression logicielle / par IA (sans fond physique).</summary>
    AiSoftwareRemoval
}

/// <summary>Verdict sur la méthode de suppression d'arrière-plan.</summary>
public enum ChromaKeyVerdict
{
    /// <summary>Aucune suppression : rien à faire ici.</summary>
    NotUsingKeyingNothingToDo,
    /// <summary>Chroma key sur vrai fond : la méthode la plus légère et la plus nette. À garder.</summary>
    ChromaKeyWithScreenLightestKeep,
    /// <summary>Chroma key sans fond uni : bords médiocres, prévoir un fond vert ou passer à l'IA.</summary>
    ChromaKeyNeedsEvenBackdrop,
    /// <summary>Suppression par IA, ressources justes : un fond vert + chroma key serait plus léger.</summary>
    AiRemovalHeavyConsiderGreenScreen,
    /// <summary>Suppression par IA avec de la marge : pratique et correct. À garder.</summary>
    AiRemovalFineWithHeadroom
}

/// <summary>Bilan de la méthode de suppression d'arrière-plan + conseil guidé.</summary>
public sealed record ChromaKeyAdvice(
    ChromaKeyVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la MÉTHODE de suppression d'arrière-plan d'une webcam de stream — incrustation couleur
/// (chroma key) avec un vrai fond vert/bleu, chroma key sans fond uni, ou suppression logicielle/IA — sous l'angle
/// de la CHARGE (GPU/CPU du compositeur et de l'encodeur) et de la QUALITÉ du détourage (spec fiches 76/78 —
/// stream + règle de vérité fiche 00). Distinct de <see cref="WebcamCaptureAdvisor"/> (résolution/cadence de la
/// caméra) et de <see cref="BrowserSourceAdvisor"/> (coût des sources navigateur).
///
/// <para>Repères honnêtes :
/// <list type="bullet">
/// <item>Le chroma key sur un vrai fond uni et bien éclairé est en général le détourage le plus NET et le plus
/// LÉGER (simple filtre GPU).</item>
/// <item>Le chroma key SANS fond uni « clé » un décor quelconque : bords sales, halos — ce n'est pas un bon
/// usage ; mieux vaut un vrai fond vert, ou la suppression par IA qui ne demande pas de décor particulier.</item>
/// <item>La suppression par IA est pratique (aucun fond physique) mais plus gourmande en GPU/CPU ; parfaite
/// avec de la marge, moins indiquée si l'encodage ou le CPU sont déjà justes.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ni de cadence ; le sujet est la charge de
/// composition/encodage et la qualité du détourage. Le changement n'est suggéré que pour un chroma key sans fond
/// uni, ou une suppression IA quand les ressources sont justes. Réglage guidé (filtre de la source caméra dans le
/// logiciel de capture) ; l'application ne modifie rien.</para>
/// </summary>
public static class ChromaKeyAdvisor
{
    private const string Guidance =
        " Réglage guidé (filtre de la source caméra dans votre logiciel de capture), réversible ; l'application " +
        "ne modifie rien. Le sujet est la charge de composition/encodage et la netteté du détourage, pas la " +
        "cadence en jeu : aucune promesse de FPS.";

    public static ChromaKeyAdvice Advise(BackgroundRemovalMethod method, bool resourcesTight)
    {
        switch (method)
        {
            case BackgroundRemovalMethod.None:
                return new ChromaKeyAdvice(ChromaKeyVerdict.NotUsingKeyingNothingToDo, false,
                    "Vous ne supprimez pas l'arrière-plan de la webcam : rien à régler ici. Si un jour vous " +
                    "voulez le retirer, un vrai fond vert/bleu avec incrustation couleur donne le détourage le " +
                    "plus net et le plus léger ; sans fond physique, une suppression par IA est plus pratique mais " +
                    "plus gourmande." + Guidance);

            case BackgroundRemovalMethod.ChromaKeyWithScreen:
                return new ChromaKeyAdvice(ChromaKeyVerdict.ChromaKeyWithScreenLightestKeep, false,
                    "Incrustation couleur sur un vrai fond vert/bleu : c'est généralement le détourage le plus net " +
                    "et le plus léger (simple filtre GPU). À garder. Pour des bords encore plus propres, soignez " +
                    "l'éclairage uniforme du fond et évitez les vêtements de la même couleur que le fond." + Guidance);

            case BackgroundRemovalMethod.ChromaKeyNoScreen:
                return new ChromaKeyAdvice(ChromaKeyVerdict.ChromaKeyNeedsEvenBackdrop, true,
                    "Incrustation couleur sans fond uni dédié : l'incrustation a besoin d'un arrière-plan d'une " +
                    "seule couleur, bien éclairé et régulier ; sur un décor quelconque, les bords sont sales et " +
                    "les halos fréquents. Installez un vrai fond vert/bleu (détourage le plus net et le plus " +
                    "léger) ou passez à une suppression par IA, qui ne demande pas de décor particulier." + Guidance);

            default: // AiSoftwareRemoval
                if (resourcesTight)
                {
                    return new ChromaKeyAdvice(ChromaKeyVerdict.AiRemovalHeavyConsiderGreenScreen, true,
                        "Suppression d'arrière-plan par IA alors que l'encodage ou le CPU sont déjà justes : cette " +
                        "méthode est plus gourmande en GPU/CPU. Si les ressources sont tendues, un vrai fond " +
                        "vert/bleu avec incrustation couleur est nettement plus léger (simple filtre GPU) et plus " +
                        "net ; sinon, réduire d'abord une autre charge (voir les conseillers d'encodage)." + Guidance);
                }

                return new ChromaKeyAdvice(ChromaKeyVerdict.AiRemovalFineWithHeadroom, false,
                    "Suppression d'arrière-plan par IA avec de la marge sur l'encodage et le CPU : pratique " +
                    "(aucun fond physique requis) et correct. À garder. Si vous cherchez le détourage le plus net " +
                    "et le plus léger, un vrai fond vert/bleu avec incrustation couleur reste supérieur." + Guidance);
        }
    }
}
