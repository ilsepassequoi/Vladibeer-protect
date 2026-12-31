using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Rules.Catalog;

/// <summary>
/// Spec fiche 71 — detection of broadcast software (OBS, Streamlabs, XSplit). Produces
/// an informational finding so streaming features (encoder choice, NVENC, GPU load —
/// fiches 72–80) know what is installed. Read-only: the app never edits OBS profiles or
/// scenes here; those are backed up and handled by guided steps later (fiche 72).
/// </summary>
public sealed class StreamingDetectionRule : IOptimizationRule
{
    public string Id => "STREAM.DETECTION";
    public int Version => 1;
    public string Title => "Détection des logiciels de streaming";

    public RuleResult Evaluate(RuleContext context)
    {
        var tools = context.Inventory.StreamingTools;
        if (tools.Count == 0)
            return RuleResult.NotApplicable("Aucun logiciel de streaming connu détecté.");

        var names = string.Join(", ", tools.Select(t => t.ConfigPresent ? $"{t.Name} (config détectée)" : t.Name));
        var finding = new AuditFinding(
            Id,
            $"{tools.Count} logiciel(s) de streaming : {names}",
            "Les réglages de streaming (encodeur, NVENC, charge GPU) s'appuieront sur cette détection. " +
            "Ils ne sont pas encore disponibles ; aucun profil ni scène OBS n'est modifié.",
            FindingStatus.Normal,
            FindingCategory.Informational,
            tools.Select(t => t.DetectedVia).ToList());

        return new RuleResult { Applicable = true, Finding = finding };
    }
}
