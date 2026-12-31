using System.Net;
using System.Text;
using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Reporting;

/// <summary>
/// Renders a network diagnostic as a self-contained offline HTML document
/// (spec fiches 90/98). Shows the measurement method, per-target latency/jitter/loss,
/// DNS timing, the optional bufferbloat grade, and the derived findings. No network,
/// no external assets; every value states its method.
/// </summary>
public static class NetworkReportWriter
{
    public static string Render(
        NetworkDiagnostics diag,
        IReadOnlyList<AuditFinding> findings,
        BufferbloatResult? bufferbloat = null)
    {
        var sb = new StringBuilder();
        sb.Append("""
            <!DOCTYPE html><html lang="fr"><head><meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>Rapport réseau — Ultimate PC Optimizer</title>
            <style>
              :root{color-scheme:dark}
              body{font-family:Segoe UI,system-ui,sans-serif;background:#0f1115;color:#e6e8ec;margin:0;padding:32px;line-height:1.5}
              h1{font-size:22px;margin:0 0 4px} h2{font-size:16px;margin:24px 0 8px;color:#9db2ff}
              .sub{color:#8a90a0;font-size:13px}
              table{border-collapse:collapse;width:100%;margin:8px 0;font-size:13px}
              th,td{text-align:left;padding:6px 10px;border-bottom:1px solid #222838}
              th{color:#8a90a0;font-weight:600} code{background:#1a1f2b;padding:1px 5px;border-radius:4px}
            </style></head><body>
            """);

        sb.Append("<h1>Rapport réseau</h1>");
        sb.Append($"<div class=\"sub\">Mesuré le {diag.MeasuredAt.LocalDateTime:f}</div>");
        sb.Append($"<div class=\"sub\">Méthode : {E(diag.Method)}</div>");

        if (bufferbloat is not null)
        {
            sb.Append("<h2>Bufferbloat</h2><p>")
              .Append($"Note <code>{bufferbloat.Grade}</code> — à vide {bufferbloat.IdleMs:F0} ms, ")
              .Append($"sous charge {bufferbloat.LoadedMs:F0} ms (+{bufferbloat.IncreaseMs:F0} ms).</p>");
        }

        sb.Append("<h2>Latence par cible</h2>");
        sb.Append("<table><tr><th>Hôte</th><th>Moyenne</th><th>Gigue</th><th>Pertes</th><th>Réponses</th></tr>");
        foreach (var p in diag.Pings)
        {
            sb.Append("<tr><td>").Append(E(p.Host)).Append("</td>");
            if (p.Received == 0)
                sb.Append("<td colspan=\"4\">injoignable</td>");
            else
                sb.Append($"<td>{p.AverageMs:F0} ms</td><td>{p.JitterMs:F0} ms</td>")
                  .Append($"<td>{p.LossPercent:F0} %</td><td>{p.Received}/{p.Sent}</td>");
            sb.Append("</tr>");
        }
        sb.Append("</table>");

        if (diag.DnsChecks.Count > 0)
        {
            sb.Append("<h2>DNS</h2><table><tr><th>Hôte</th><th>Résolu</th><th>Temps</th></tr>");
            foreach (var d in diag.DnsChecks)
                sb.Append("<tr><td>").Append(E(d.Host)).Append("</td><td>")
                  .Append(d.Resolved ? "oui" : "non").Append($"</td><td>{d.ElapsedMs:F0} ms</td></tr>");
            sb.Append("</table>");
        }

        sb.Append("<h2>Constats</h2>");
        if (findings.Count == 0)
            sb.Append("<p class=\"sub\">Aucun problème détecté selon les seuils documentés.</p>");
        else
        {
            sb.Append("<ul>");
            foreach (var f in findings)
                sb.Append("<li><b>").Append(E(f.Title)).Append("</b> — ").Append(E(f.Explanation)).Append("</li>");
            sb.Append("</ul>");
        }

        sb.Append("</body></html>");
        return sb.ToString();
    }

    private static string E(string? s) => WebUtility.HtmlEncode(s ?? "");
}
