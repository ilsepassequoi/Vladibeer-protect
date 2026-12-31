using System.Text.Json;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Persists audit summaries as one JSON file each, so audits can be compared across
/// sessions (spec fiche 95). Platform-neutral and unit-tested. Writes are atomic
/// (temp file + move). Local only — no telemetry is sent anywhere (fiche 11).
/// </summary>
public sealed class JsonAuditHistoryStore
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    private readonly string _directory;

    public JsonAuditHistoryStore(string directory)
    {
        _directory = directory;
        Directory.CreateDirectory(_directory);
    }

    public async Task SaveAsync(AuditSummary summary, CancellationToken ct = default)
    {
        var path = Path.Combine(_directory, $"{summary.GeneratedAt.UtcDateTime:yyyyMMddTHHmmssfff}_{summary.AuditId:N}.json");
        var tmp = path + ".tmp";
        await File.WriteAllTextAsync(tmp, JsonSerializer.Serialize(summary, Json), ct).ConfigureAwait(false);
        File.Move(tmp, path, overwrite: true);
    }

    public async Task<IReadOnlyList<AuditSummary>> ListAsync(CancellationToken ct = default)
    {
        var list = new List<AuditSummary>();
        foreach (var file in Directory.EnumerateFiles(_directory, "*.json"))
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var s = JsonSerializer.Deserialize<AuditSummary>(
                    await File.ReadAllTextAsync(file, ct).ConfigureAwait(false), Json);
                if (s is not null) list.Add(s);
            }
            catch (JsonException) { /* skip a corrupt entry (fiche 14) */ }
        }
        return list.OrderBy(s => s.GeneratedAt).ToList();
    }

    /// <summary>The most recent summary that is not <paramref name="excludeId"/>, or null.</summary>
    public async Task<AuditSummary?> GetPreviousAsync(Guid excludeId, CancellationToken ct = default)
    {
        var all = await ListAsync(ct).ConfigureAwait(false);
        return all.Where(s => s.AuditId != excludeId)
                  .OrderByDescending(s => s.GeneratedAt)
                  .FirstOrDefault();
    }
}
