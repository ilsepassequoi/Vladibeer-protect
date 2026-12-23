using System.Text.Json;
using System.Text.Json.Serialization;
using UltimatePcOptimizer.Core.Abstractions;
using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Une opération privilégiée typée à appliquer par le composant élevé (fiche 09/10 : jamais un
/// shell construit à partir de texte — chaque requête privilégiée est typée et validée). C'est un
/// miroir sérialisable de <see cref="PlannedChange"/>, accompagné de l'identifiant de règle.
/// </summary>
public sealed record ElevatedChangeRequest(
    string RuleId,
    ChangeKind Kind,
    string Target,
    string DesiredValue,
    string BackupKey);

/// <summary>
/// Le lot d'opérations qu'une seule élévation (une seule invite UAC, fiche 04) doit appliquer. Forme
/// sérialisable à faire passer à un processus assistant élevé distinct, plutôt que de lancer toute
/// l'application en administrateur. Schéma versionné pour que l'app et l'assistant restent d'accord.
/// </summary>
public sealed record ElevatedBatchRequest(
    Guid SessionId,
    IReadOnlyList<ElevatedChangeRequest> Operations)
{
    public const string CurrentSchema = "upo-elevation/1";

    /// <summary>Identifiant de schéma ; l'assistant refuse un lot qu'il ne reconnaît pas.</summary>
    public string Schema { get; init; } = CurrentSchema;
}

/// <summary>Résultat d'une opération du lot, repris sur l'enum d'issue partagé (fiche 14).</summary>
public sealed record ElevatedChangeResult(
    string RuleId,
    ChangeOutcome Outcome,
    string Message,
    string? BackupToken);

/// <summary>Résultat complet renvoyé par l'assistant élevé à l'application.</summary>
public sealed record ElevatedBatchResult(
    IReadOnlyList<ElevatedChangeResult> Results)
{
    public string Schema { get; init; } = ElevatedBatchRequest.CurrentSchema;
}

/// <summary>Verdict de validation d'un lot avant application.</summary>
public sealed record ElevationValidation(bool IsValid, IReadOnlyList<string> Problems);

/// <summary>
/// Construit le lot élevé à partir des recommandations approuvées. Ne retient QUE celles qui
/// demandent une élévation ET portent un changement automatique : les recommandations en procédure
/// guidée (sans <see cref="Recommendation.Change"/>) et celles qui ne demandent pas d'élévation ne
/// passent pas par l'assistant (fiche 00/01 : rien n'est présenté comme automatique s'il ne l'est pas).
/// </summary>
public static class ElevatedBatchRequestBuilder
{
    public static ElevatedBatchRequest FromRecommendations(
        IEnumerable<Recommendation> recommendations, Guid sessionId)
    {
        ArgumentNullException.ThrowIfNull(recommendations);

        var ops = new List<ElevatedChangeRequest>();
        foreach (var r in recommendations)
        {
            if (!r.RequiresElevation || r.Change is null) continue;
            var c = r.Change;
            ops.Add(new ElevatedChangeRequest(r.RuleId, c.Kind, c.Target, c.DesiredValue, c.BackupKey));
        }

        return new ElevatedBatchRequest(sessionId, ops);
    }
}

/// <summary>
/// Sérialisation et validation PURES du protocole d'élévation. La sérialisation donne un format de
/// fil stable et versionné partagé par l'application et l'assistant élevé ; la validation permet à
/// l'assistant de refuser proprement un lot avant toute écriture.
///
/// <para><b>Honnêteté (fiche 00) :</b> ceci ne fait qu'encoder et contrôler un contrat. Le processus
/// assistant élevé lui-même et les écritures privilégiées (HKLM, services) restent côté Windows et
/// 🔲 — rien n'est appliqué ici.</para>
/// </summary>
public static class ElevationProtocol
{
    private static readonly JsonSerializerOptions Options = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static string Serialize(ElevatedBatchRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return JsonSerializer.Serialize(request, Options);
    }

    public static ElevatedBatchRequest? Deserialize(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        return JsonSerializer.Deserialize<ElevatedBatchRequest>(json, Options);
    }

    /// <summary>
    /// Contrôle un lot avant application : schéma reconnu, lot non vide, et pour chaque opération un
    /// identifiant de règle, une cible et une clé de sauvegarde (sans laquelle une restauration serait
    /// impossible, fiche 101).
    /// </summary>
    public static ElevationValidation Validate(ElevatedBatchRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var problems = new List<string>();

        if (request.Schema != ElevatedBatchRequest.CurrentSchema)
            problems.Add($"Schéma inattendu : « {request.Schema} » (attendu « {ElevatedBatchRequest.CurrentSchema} »).");

        if (request.Operations is null || request.Operations.Count == 0)
        {
            problems.Add("Lot vide : aucune opération à appliquer.");
        }
        else
        {
            for (int i = 0; i < request.Operations.Count; i++)
            {
                var op = request.Operations[i];
                if (string.IsNullOrWhiteSpace(op.RuleId))
                    problems.Add($"Opération {i} : identifiant de règle manquant.");
                if (string.IsNullOrWhiteSpace(op.Target))
                    problems.Add($"Opération {i} : cible manquante.");
                if (string.IsNullOrWhiteSpace(op.BackupKey))
                    problems.Add($"Opération {i} : clé de sauvegarde manquante (restauration impossible).");
            }
        }

        return new ElevationValidation(problems.Count == 0, problems);
    }

    public static string SerializeResult(ElevatedBatchResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return JsonSerializer.Serialize(result, Options);
    }

    /// <summary>
    /// Désérialise de façon DÉFENSIVE le résultat renvoyé par l'assistant élevé. Contrairement à
    /// <see cref="Deserialize"/> (qui relit NOS propres données), ceci lit la sortie d'un processus
    /// séparé et privilégié : une charge malformée (JSON invalide ou issue inconnue) ne doit jamais
    /// faire planter l'application — on renvoie alors <c>null</c>, à traiter comme un échec.
    /// </summary>
    public static ElevatedBatchResult? DeserializeResult(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        try
        {
            return JsonSerializer.Deserialize<ElevatedBatchResult>(json, Options);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Contrôle STRUCTUREL d'un résultat avant de le réconcilier (<see cref="ElevatedResultReconciler"/>) :
    /// schéma reconnu, au moins une issue, et pour chaque issue un identifiant de règle, une issue connue
    /// et pas de doublon d'identifiant (qui rendrait la correspondance ambiguë). Cela ne juge pas si les
    /// issues correspondent aux opérations demandées — c'est le rôle de la réconciliation.
    /// </summary>
    public static ElevationValidation ValidateResult(ElevatedBatchResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        var problems = new List<string>();

        if (result.Schema != ElevatedBatchRequest.CurrentSchema)
            problems.Add($"Schéma inattendu : « {result.Schema} » (attendu « {ElevatedBatchRequest.CurrentSchema} »).");

        if (result.Results is null || result.Results.Count == 0)
        {
            problems.Add("Résultat vide : aucune issue rapportée.");
        }
        else
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var flaggedDuplicates = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < result.Results.Count; i++)
            {
                var r = result.Results[i];
                if (string.IsNullOrWhiteSpace(r.RuleId))
                    problems.Add($"Issue {i} : identifiant de règle manquant.");
                else if (!seen.Add(r.RuleId) && flaggedDuplicates.Add(r.RuleId))
                    problems.Add($"Identifiant de règle en double : « {r.RuleId} » (correspondance ambiguë).");

                if (!Enum.IsDefined(r.Outcome))
                    problems.Add($"Issue {i} : issue inconnue ({(int)r.Outcome}).");
            }
        }

        return new ElevationValidation(problems.Count == 0, problems);
    }
}
