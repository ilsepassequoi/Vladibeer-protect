using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Reporting;

/// <summary>
/// Rend un rapport d'audit en JSON <b>lisible par une machine</b> (fiche 18/98), à côté des rendus
/// HTML et Markdown destinés aux humains. Utile pour l'archivage, le diff entre deux audits, un
/// ticket de support ou l'interopérabilité. Forme stable et explicite (un schéma versionné), plutôt
/// qu'une sérialisation brute des types internes : on choisit les champs exposés et leur nom.
///
/// <para>Déterministe : constats et recommandations suivent l'ordre hiérarchisé de l'audit, les
/// versions de règles sont triées par clé. Les énumérations sont écrites en toutes lettres, les
/// accents restent lisibles. Comme l'<see cref="AuditReport"/>, ce rendu ne change rien au système
/// et n'invente aucun chiffre : il ne fait que refléter le rapport fourni.</para>
/// </summary>
public static class JsonReportWriter
{
    /// <summary>Identifiant de schéma, à faire évoluer si la forme change.</summary>
    public const string Schema = "upo-audit-report/1";

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        // Garde les accents français lisibles (pas d'échappement \u00e9).
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    /// <summary>Rend <paramref name="report"/> en chaîne JSON indentée.</summary>
    public static string Render(AuditReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        var dto = new
        {
            schema = Schema,
            auditId = report.AuditId,
            generatedAt = report.GeneratedAt,
            scenario = report.ScenarioLabel,
            ruleVersions = report.RuleVersions
                .OrderBy(kv => kv.Key, StringComparer.Ordinal)
                .ToDictionary(kv => kv.Key, kv => kv.Value),
            findings = report.OrderedFindings.Select(f => new
            {
                id = f.Id,
                title = f.Title,
                explanation = f.Explanation,
                status = f.Status,
                category = f.Category,
                evidenceSources = f.EvidenceSources
            }).ToList(),
            recommendations = report.OrderedRecommendations.Select(r => new
            {
                ruleId = r.RuleId,
                title = r.Title,
                explanation = r.Explanation,
                expectedEffect = r.ExpectedEffect,
                risk = r.Risk,
                requiresElevation = r.RequiresElevation,
                requiresReboot = r.RequiresReboot,
                guided = r.Change is null,
                rollbackPlan = r.RollbackPlan,
                prerequisites = r.Prerequisites,
                evidenceSources = r.EvidenceSources,
                change = r.Change is null
                    ? (object?)null
                    : new
                    {
                        kind = r.Change.Kind,
                        target = r.Change.Target,
                        desiredValue = r.Change.DesiredValue,
                        backupKey = r.Change.BackupKey
                    }
            }).ToList()
        };

        return JsonSerializer.Serialize(dto, Options);
    }
}
