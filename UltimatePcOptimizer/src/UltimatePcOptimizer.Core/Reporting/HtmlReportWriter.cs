using System.Net;
using System.Text;
using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Reporting;

/// <summary>
/// Renders an <see cref="AuditReport"/> as a self-contained, offline HTML document
/// (spec fiche 18 export HTML/PDF, fiche 98 export des rapports). Every value shows
/// its source; nothing is invented. No network, no external assets.
/// </summary>
public static class HtmlReportWriter
{
    public static string Render(AuditReport report)
    {
        var sb = new StringBuilder();
        sb.Append("""
            <!DOCTYPE html><html lang="fr"><head><meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>Rapport d'audit — Ultimate PC Optimizer</title>
            <style>
              :root{color-scheme:dark}
              body{font-family:Segoe UI,system-ui,sans-serif;background:#0f1115;color:#e6e8ec;margin:0;padding:32px;line-height:1.5}
              h1{font-size:22px;margin:0 0 4px} h2{font-size:16px;margin:28px 0 10px;color:#9db2ff}
              .sub{color:#8a90a0;font-size:13px}
              table{border-collapse:collapse;width:100%;margin:8px 0;font-size:13px}
              th,td{text-align:left;padding:6px 10px;border-bottom:1px solid #222838;vertical-align:top}
              th{color:#8a90a0;font-weight:600}
              .src{color:#6b7280;font-size:11px}
              .pill{display:inline-block;padding:1px 8px;border-radius:10px;font-size:11px;border:1px solid}
              .confirmed{color:#ff8a8a;border-color:#5a2a2a} .probable{color:#ffce8a;border-color:#5a4a2a}
              .toverify{color:#8ab4ff;border-color:#2a3a5a} .normal{color:#8affb0;border-color:#2a5a3a}
              .na{color:#6b7280} code{background:#1a1f2b;padding:1px 5px;border-radius:4px}
            </style></head><body>
            """);

        sb.Append($"<h1>Rapport d'audit système</h1>");
        sb.Append($"<div class=\"sub\">Audit <code>{report.AuditId}</code> · généré le {report.GeneratedAt.LocalDateTime:f}</div>");
        if (!string.IsNullOrEmpty(report.ScenarioLabel))
            sb.Append($"<div class=\"sub\">Profil : {E(report.ScenarioLabel)}</div>");
        sb.Append("<div class=\"sub\">Lecture seule — aucun paramètre n'a été modifié.</div>");
        if (report.RuleVersions.Count > 0)
            sb.Append($"<div class=\"sub\">Reproductibilité : {report.RuleVersions.Count} règle(s) évaluée(s) — ")
              .Append(E(string.Join(", ", report.RuleVersions.OrderBy(kv => kv.Key, StringComparer.Ordinal)
                  .Select(kv => $"{kv.Key} v{kv.Value}"))))
              .Append("</div>");

        // Findings
        sb.Append("<h2>Constats</h2>");
        if (report.Findings.Count == 0)
        {
            sb.Append("<p class=\"na\">Aucun constat.</p>");
        }
        else
        {
            sb.Append("<table><tr><th>État</th><th>Constat</th><th>Explication</th><th>Sources</th></tr>");
            foreach (var f in report.OrderedFindings)
            {
                sb.Append("<tr><td>").Append(StatusPill(f.Status)).Append("</td>");
                sb.Append("<td>").Append(E(f.Title)).Append("</td>");
                sb.Append("<td>").Append(E(f.Explanation)).Append("</td>");
                sb.Append("<td class=\"src\">").Append(E(string.Join(", ", f.EvidenceSources))).Append("</td></tr>");
            }
            sb.Append("</table>");
        }

        // Recommendations
        sb.Append("<h2>Recommandations (à valider avant application)</h2>");
        if (report.Recommendations.Count == 0)
        {
            sb.Append("<p class=\"na\">Aucune recommandation.</p>");
        }
        else
        {
            sb.Append("<table><tr><th>Action</th><th>Effet attendu</th><th>Risque</th><th>Réversibilité</th></tr>");
            foreach (var r in report.OrderedRecommendations)
            {
                var mode = r.Change is null ? "Procédure guidée" : "Automatique, réversible";
                sb.Append("<tr><td><b>").Append(E(r.Title)).Append("</b><br><span class=\"src\">")
                  .Append(E(r.Explanation)).Append("</span></td>");
                sb.Append("<td>").Append(E(r.ExpectedEffect)).Append("</td>");
                sb.Append("<td>").Append(E(r.Risk.ToString())).Append(r.RequiresElevation ? " · UAC" : "")
                  .Append(r.RequiresReboot ? " · redémarrage" : "").Append("</td>");
                sb.Append("<td>").Append(E(mode)).Append("<br><span class=\"src\">").Append(E(r.RollbackPlan))
                  .Append("</span></td></tr>");
            }
            sb.Append("</table>");
        }

        // Plan summary (fiche 28): honest at-a-glance counts, no global score.
        if (report.Recommendations.Count > 0)
            sb.Append("<p class=\"src\">").Append(E(Diagnostics.PlanSummary.From(report).OneLine)).Append("</p>");

        var inv = report.Inventory;

        // Detected games (fiche 63)
        if (inv.DetectedGames.Count > 0)
        {
            sb.Append("<h2>Jeux détectés</h2><ul class=\"src\">");
            foreach (var g in inv.DetectedGames)
                sb.Append("<li>").Append(E(g.Name)).Append(" — ").Append(E(g.DetectedVia)).Append("</li>");
            sb.Append("</ul>");
        }

        // Streaming tools (fiche 71)
        if (inv.StreamingTools.Count > 0)
        {
            sb.Append("<h2>Logiciels de streaming</h2><ul class=\"src\">");
            foreach (var t in inv.StreamingTools)
                sb.Append("<li>").Append(E(t.Name)).Append(t.ConfigPresent ? " (config détectée)" : "").Append("</li>");
            sb.Append("</ul>");
        }

        // Cleanup (fiche 29)
        if (inv.Cleanup.TotalBytes > 0)
        {
            sb.Append("<h2>Nettoyage temporaire</h2><p class=\"src\">")
              .Append($"Récupérable en sécurité : {Gib(inv.Cleanup.RecoverableBytes):F1} Gio · ")
              .Append($"exclu (verrouillé/récent) : {Gib(inv.Cleanup.ExcludedBytes):F1} Gio.</p>");
        }

        // Top processes (fiche 25)
        if (inv.TopProcesses.Count > 0)
        {
            sb.Append("<h2>Processus (par mémoire)</h2><table><tr><th>Processus</th><th>CPU</th><th>Mémoire</th></tr>");
            foreach (var p in inv.TopProcesses.Take(10))
                sb.Append("<tr><td>").Append(E(p.Name)).Append("</td><td>").Append($"{p.CpuPercent:F0} %")
                  .Append("</td><td>").Append($"{p.WorkingSetBytes / (1024 * 1024):N0} Mo").Append("</td></tr>");
            sb.Append("</table>");
        }

        // Inventory notes
        if (report.Inventory.CollectionNotes.Count > 0)
        {
            sb.Append("<h2>Données non collectées</h2><ul class=\"src\">");
            foreach (var note in report.Inventory.CollectionNotes)
                sb.Append("<li>").Append(E(note)).Append("</li>");
            sb.Append("</ul>");
        }

        // Security guarantees footer (fiche 102): transparency on how the tool behaves.
        sb.Append("<h2>Garanties de sécurité de l'outil</h2><ul class=\"src\">");
        foreach (var g in Diagnostics.SecurityPosture.Guarantees)
            sb.Append("<li><b>").Append(E(g.Title)).Append("</b> — ").Append(E(g.Detail)).Append("</li>");
        sb.Append("</ul>");

        sb.Append("</body></html>");
        return sb.ToString();
    }

    private static string StatusPill(FindingStatus s) => s switch
    {
        FindingStatus.Confirmed => "<span class=\"pill confirmed\">Confirmé</span>",
        FindingStatus.Probable => "<span class=\"pill probable\">Probable</span>",
        FindingStatus.ToVerify => "<span class=\"pill toverify\">À vérifier</span>",
        _ => "<span class=\"pill normal\">Normal</span>"
    };

    private static string E(string? s) => WebUtility.HtmlEncode(s ?? "");

    private static double Gib(long bytes) => bytes / (1024.0 * 1024 * 1024);
}
