using System.Text.Json;

namespace UltimatePcOptimizer.Core.Preferences;

/// <summary>
/// File-backed preferences (spec fiches 04/12). One small JSON file holds the set of
/// excluded rule ids. Platform-neutral and unit-tested; writes are atomic. Local only.
/// </summary>
public sealed class JsonPreferenceStore : IPreferenceStore
{
    private sealed record Model(List<string> ExcludedRuleIds);

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    private readonly string _path;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public JsonPreferenceStore(string directory)
    {
        Directory.CreateDirectory(directory);
        _path = Path.Combine(directory, "preferences.json");
    }

    public async Task<IReadOnlyCollection<string>> GetExcludedRuleIdsAsync(CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try { return (await LoadAsync(ct).ConfigureAwait(false)).ExcludedRuleIds.ToHashSet(StringComparer.Ordinal); }
        finally { _gate.Release(); }
    }

    public async Task SetExcludedAsync(string ruleId, bool excluded, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(ruleId)) return;
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var model = await LoadAsync(ct).ConfigureAwait(false);
            var set = model.ExcludedRuleIds.ToHashSet(StringComparer.Ordinal);
            if (excluded) set.Add(ruleId); else set.Remove(ruleId);

            var tmp = _path + ".tmp";
            await File.WriteAllTextAsync(tmp,
                JsonSerializer.Serialize(new Model(set.ToList()), Json), ct).ConfigureAwait(false);
            File.Move(tmp, _path, overwrite: true);
        }
        finally { _gate.Release(); }
    }

    public async Task ClearAllExclusionsAsync(CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var tmp = _path + ".tmp";
            await File.WriteAllTextAsync(tmp,
                JsonSerializer.Serialize(new Model(new List<string>()), Json), ct).ConfigureAwait(false);
            File.Move(tmp, _path, overwrite: true);
        }
        finally { _gate.Release(); }
    }

    private async Task<Model> LoadAsync(CancellationToken ct)
    {
        if (!File.Exists(_path)) return new Model(new List<string>());
        try
        {
            var model = JsonSerializer.Deserialize<Model>(
                await File.ReadAllTextAsync(_path, ct).ConfigureAwait(false), Json);
            return model ?? new Model(new List<string>());
        }
        catch (JsonException) { return new Model(new List<string>()); } // corrupt -> empty
    }
}
