namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Niveau de préparation du budget VRAM.</summary>
public enum VramBudgetReadiness
{
    /// <summary>VRAM dans les clous : rien d'actionnable.</summary>
    WithinBudget,
    /// <summary>Un geste (baisser/monter les textures, surveiller) aiderait.</summary>
    ActionWouldHelp,
    /// <summary>VRAM ou résolution inconnue : budget impossible à situer.</summary>
    Unknown
}

/// <summary>Bilan composé du budget VRAM (capacité + marge temps réel + levier textures).</summary>
public sealed record VramBudgetAssessment(
    VramBudgetReadiness Readiness,
    string PrimaryStep,
    string Summary);

/// <summary>
/// COMPOSE, sans rien recalculer, les TROIS lectures du budget de mémoire vidéo d'un jeu — la CAPACITÉ
/// installée face à la résolution (<see cref="VramCapacityAdvisor"/>), la MARGE utilisée en temps réel
/// (<see cref="VramHeadroomAdvisor"/>) et le LEVIER de qualité des textures
/// (<see cref="TextureQualityAdvisor"/>) — en UN niveau de préparation lisible + UNE étape prioritaire, pour
/// répondre à « ma VRAM est-elle mon goulot, et que faire des textures ? » (spec fiches 20 / 53–62 — VRAM et
/// réglages graphiques + règle de vérité fiche 00).
///
/// <para>Ordre honnête, du SYMPTÔME le plus urgent au CONTEXTE le plus statique : saturation en temps réel
/// (la VRAM déborde MAINTENANT, les textures transitent par la RAM) → levier des textures (baisser si la
/// VRAM manque, ou monter si elle a de la marge — gain visuel quasi gratuit) → marge faible à surveiller →
/// capacité installée juste pour la résolution. L'étape mise en avant reprend MOT POUR MOT le conseil
/// dominant déjà vérifié ; le résumé n'énumère que des verdicts et rappelle l'ordre.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — une VRAM saturée cause du pop-in de textures
/// et des micro-saccades (pas une perte d'images chiffrée), et le levier (baisser textures/résolution) règle
/// le streaming forcé, pas la cadence ; monter les textures sous marge est un gain d'IMAGE, pas de cadence.
/// Ce n'est pas un conseiller (hors garde-fou de catalogue) mais il porte son propre test anti-promesse de
/// FPS (sur l'étape ET le résumé). L'application ne change ni le matériel ni les réglages et guide.</para>
/// </summary>
public static class VramBudgetReport
{
    public static VramBudgetAssessment Evaluate(
        VramCapacityAssessment capacity,
        VramHeadroomAdvice headroom,
        TextureQualityAdvice texture)
    {
        ArgumentNullException.ThrowIfNull(capacity);
        ArgumentNullException.ThrowIfNull(headroom);
        ArgumentNullException.ThrowIfNull(texture);

        // Étape dominante, du symptôme runtime le plus urgent au contexte statique ; reprise MOT POUR MOT.
        string step;
        VramBudgetReadiness readiness;
        if (headroom.Verdict == VramVerdict.Over)
        {
            step = headroom.Advice;
            readiness = VramBudgetReadiness.ActionWouldHelp;
        }
        else if (texture.ChangeSuggested)
        {
            step = texture.Advice;
            readiness = VramBudgetReadiness.ActionWouldHelp;
        }
        else if (headroom.Verdict == VramVerdict.Tight)
        {
            step = headroom.Advice;
            readiness = VramBudgetReadiness.ActionWouldHelp;
        }
        else if (capacity.Verdict == VramCapacityVerdict.Tight)
        {
            step = capacity.Guidance;
            readiness = VramBudgetReadiness.ActionWouldHelp;
        }
        else if (capacity.Verdict == VramCapacityVerdict.Unknown)
        {
            step = capacity.Guidance;
            readiness = VramBudgetReadiness.Unknown;
        }
        else
        {
            step = texture.Advice; // tout est dans les clous : l'état du levier textures résume la situation
            readiness = VramBudgetReadiness.WithinBudget;
        }

        return new VramBudgetAssessment(readiness, step, BuildSummary(capacity, headroom, texture));
    }

    private static string BuildSummary(
        VramCapacityAssessment cap, VramHeadroomAdvice head, TextureQualityAdvice tex)
    {
        string capLabel = cap.Verdict switch
        {
            VramCapacityVerdict.Tight => "capacite juste",
            VramCapacityVerdict.Adequate => "capacite correcte",
            VramCapacityVerdict.Comfortable => "capacite confortable",
            VramCapacityVerdict.Ample => "capacite ample",
            _ => "capacite inconnue"
        };

        string headLabel = head.Verdict switch
        {
            VramVerdict.Over => "VRAM saturee",
            VramVerdict.Tight => "marge faible",
            _ => "marge confortable"
        };

        string texLabel = tex.Verdict switch
        {
            TextureQualityVerdict.LowerUntilFits => "textures a baisser",
            TextureQualityVerdict.RaiseForFreeVisuals => "textures a monter",
            _ => "textures au max"
        };

        string priority =
            head.Verdict == VramVerdict.Over ? "Priorite : VRAM saturee, baisser textures/resolution maintenant."
            : tex.Verdict == TextureQualityVerdict.LowerUntilFits ? "Priorite : baisser les textures (VRAM insuffisante)."
            : tex.Verdict == TextureQualityVerdict.RaiseForFreeVisuals ? "Priorite : monter les textures (gain visuel quasi gratuit)."
            : head.Verdict == VramVerdict.Tight ? "Priorite : marge VRAM faible, surveiller le pop-in."
            : cap.Verdict == VramCapacityVerdict.Tight ? "Priorite : capacite VRAM juste pour cette resolution."
            : cap.Verdict == VramCapacityVerdict.Unknown ? "Capacite VRAM non situee (VRAM ou resolution inconnue)."
            : "Budget VRAM confortable.";

        return $"Budget VRAM : {capLabel} \u00b7 {headLabel} \u00b7 {texLabel}. {priority} " +
               "Ordre : saturation runtime \u2192 levier textures \u2192 marge \u2192 capacite.";
    }
}
