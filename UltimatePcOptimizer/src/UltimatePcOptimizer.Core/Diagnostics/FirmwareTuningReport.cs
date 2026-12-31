namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>État global des réglages BIOS/UEFI (SMT, profil mémoire, Resizable BAR).</summary>
public enum FirmwareTuningReadiness
{
    /// <summary>Rien à changer au BIOS dans l'état actuel.</summary>
    Tuned,
    /// <summary>Au moins un levier BIOS améliorerait la situation.</summary>
    ActionWouldImprove
}

/// <summary>Bilan composite des réglages BIOS/UEFI.</summary>
public sealed record FirmwareTuningAssessment(
    FirmwareTuningReadiness Readiness,
    string PrimaryStep,
    string Summary);

/// <summary>
/// COMPOSE, sans rien recalculer, trois conseils BIOS/UEFI déjà produits — SMT / Hyper-Threading
/// (<see cref="SimultaneousMultithreadingAdvisor"/>), profil mémoire XMP/EXPO
/// (<see cref="MemoryProfileAdvisor"/>) et Resizable BAR / SAM (<see cref="ResizableBarAdvisor"/>) — en UN état
/// lisible pour la page « Réglages du BIOS/UEFI » (spec fiche 19/20/21 + règle de vérité fiche 00).
///
/// <para>Règle d'ordre honnête pour l'étape mise en avant, de l'impact le plus sûr au bénéfice le plus
/// variable :
/// <list type="number">
/// <item>SMT / Hyper-Threading désactivé → EN PREMIER (réactiver récupère du débit multi-thread, correction
/// d'un quasi-mythe).</item>
/// <item>Sinon profil mémoire XMP/EXPO disponible mais inactif → ENSUITE (vrai levier, vitesse nominale).</item>
/// <item>Sinon Resizable BAR compatible mais désactivé → EN DERNIER (bénéfice VARIABLE selon les jeux).</item>
/// <item>Sinon rien à changer (étape = message SMT, informatif).</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> l'étape mise en avant REPREND mot pour mot le conseil dominant déjà
/// vérifié (aucune promesse de FPS n'y est introduite) ; le résumé n'énumère que des verdicts et rappelle que
/// le Resizable BAR passe en dernier car son bénéfice est variable. L'application ne modifie PAS le BIOS. Ce
/// rapport n'est pas un conseiller (donc hors garde-fou de catalogue), mais il porte son propre test
/// anti-promesse de FPS.</para>
/// </summary>
public static class FirmwareTuningReport
{
    public static FirmwareTuningAssessment Evaluate(
        SmtAdvice smt, MemoryProfileAdvice memoryProfile, ResizableBarAdvice resizableBar)
    {
        ArgumentNullException.ThrowIfNull(smt);
        ArgumentNullException.ThrowIfNull(memoryProfile);
        ArgumentNullException.ThrowIfNull(resizableBar);

        bool anyAction = smt.ChangeSuggested || memoryProfile.ChangeSuggested || resizableBar.ChangeSuggested;

        string primaryStep;
        if (smt.ChangeSuggested)
            primaryStep = smt.Advice;
        else if (memoryProfile.ChangeSuggested)
            primaryStep = memoryProfile.Advice;
        else if (resizableBar.ChangeSuggested)
            primaryStep = resizableBar.Advice;
        else
            primaryStep = smt.Advice; // tout est réglé : message SMT (activé) comme ancre informative

        var readiness = anyAction ? FirmwareTuningReadiness.ActionWouldImprove : FirmwareTuningReadiness.Tuned;

        return new FirmwareTuningAssessment(readiness, primaryStep,
            BuildSummary(smt, memoryProfile, resizableBar, readiness));
    }

    private static string BuildSummary(
        SmtAdvice smt, MemoryProfileAdvice memoryProfile, ResizableBarAdvice resizableBar,
        FirmwareTuningReadiness readiness)
    {
        string smtLabel = smt.Verdict switch
        {
            SmtVerdict.EnabledDefaultHealthy => "activé",
            SmtVerdict.DisabledReconsiderReenable => "désactivé (à réactiver)",
            _ => smt.Verdict.ToString()
        };

        string memLabel = memoryProfile.Verdict switch
        {
            MemoryProfileVerdict.AlreadyAtRatedSpeed => "activé (vitesse nominale)",
            MemoryProfileVerdict.AvailableEnableRecommended => "disponible mais inactif",
            MemoryProfileVerdict.NoRatedProfile => "aucun profil (socle JEDEC)",
            _ => memoryProfile.Verdict.ToString()
        };

        string barLabel = resizableBar.Verdict switch
        {
            ResizableBarVerdict.Enabled => "activé",
            ResizableBarVerdict.DisabledButSupported => "compatible mais désactivé",
            ResizableBarVerdict.PlatformNotReady => "plateforme non prête",
            ResizableBarVerdict.Unsupported => "non compatible",
            _ => resizableBar.Verdict.ToString()
        };

        string overall = readiness == FirmwareTuningReadiness.ActionWouldImprove
            ? "un levier BIOS ameliorerait la situation"
            : "rien a changer au BIOS";

        return $"SMT/HT : {smtLabel} \u00b7 Profil mémoire XMP/EXPO : {memLabel} \u00b7 Resizable BAR : " +
               $"{barLabel} \u2192 {overall}. Ordre : SMT et mémoire d'abord, Resizable BAR en dernier " +
               "(bénéfice variable).";
    }
}
