using System.Text;
using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Reporting;

/// <summary>
/// Renders an audit as Markdown (spec fiche 98 — share a diagnostic). Handy for pasting
/// into a forum, Discord or GitHub issue where HTML is not rendered. Same honest content
/// as the HTML report: sources shown, no global score, nothing invented.
/// </summary>
public static class MarkdownReportWriter
{
    public static string Render(AuditReport report)
    {
        var sb = new StringBuilder();
        sb.Append("# Rapport d'audit — Ultimate PC Optimizer\n\n");
        sb.Append($"- Audit : `{report.AuditId}`\n");
        sb.Append($"- Généré le : {report.GeneratedAt.LocalDateTime:f}\n");
        if (!string.IsNullOrEmpty(report.ScenarioLabel))
            sb.Append($"- Profil : {report.ScenarioLabel}\n");
        sb.Append("- Lecture seule — aucun paramètre modifié.\n\n");

        sb.Append("## Constats\n\n");
        if (report.Findings.Count == 0) sb.Append("_Aucun constat._\n\n");
        else
        {
            foreach (var f in report.OrderedFindings)
                sb.Append($"- **[{StatusLabel(f.Status)}]** {f.Title} — {f.Explanation} " +
                          $"_(sources : {string.Join(", ", f.EvidenceSources)})_\n");
            sb.Append('\n');
        }

        sb.Append("## Recommandations (à valider avant application)\n\n");
        if (report.Recommendations.Count == 0) sb.Append("_Aucune recommandation._\n\n");
        else
        {
            foreach (var r in report.OrderedRecommendations)
            {
                var mode = r.Change is null ? "procédure guidée" : "automatique, réversible";
                sb.Append($"- **{r.Title}** — {r.ExpectedEffect} ")
                  .Append($"(risque : {r.Risk}{(r.RequiresElevation ? ", UAC" : "")}{(r.RequiresReboot ? ", redémarrage" : "")} ; {mode})\n")
                  .Append($"  - Retour arrière : {r.RollbackPlan}\n");
            }
            sb.Append('\n');
        }

        if (report.Inventory.CollectionNotes.Count > 0)
        {
            sb.Append("## Données non collectées\n\n");
            foreach (var note in report.Inventory.CollectionNotes) sb.Append($"- {note}\n");
            sb.Append('\n');
        }

        return sb.ToString();
    }

    private static string StatusLabel(FindingStatus s) => s switch
    {
        FindingStatus.Confirmed => "Confirmé",
        FindingStatus.Probable => "Probable",
        FindingStatus.ToVerify => "À vérifier",
        _ => "Normal"
    };
}
