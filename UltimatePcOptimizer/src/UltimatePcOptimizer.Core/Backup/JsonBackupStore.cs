using System.Text.Json;

namespace UltimatePcOptimizer.Core.Backup;

/// <summary>
/// File-backed backup store: one JSON file per captured change under a directory.
/// Platform-neutral so it is unit-tested on any OS. The token is the file name.
/// Writes are atomic (temp file + move) to survive a crash mid-write (fiche 13/14).
/// </summary>
public sealed class JsonBackupStore : IBackupStore
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    private readonly string _directory;

    public JsonBackupStore(string directory)
    {
        _directory = directory;
        Directory.CreateDirectory(_directory);
    }

    public async Task<string> CaptureAsync(BackupEntry entry, CancellationToken ct = default)
    {
        var token = $"{entry.CapturedAt.UtcDateTime:yyyyMMddTHHmmssfff}_{Sanitize(entry.BackupKey)}.json";
        var path = Path.Combine(_directory, token);
        var tmp = path + ".tmp";
        await File.WriteAllTextAsync(tmp, JsonSerializer.Serialize(entry, Json), ct).ConfigureAwait(false);
        File.Move(tmp, path, overwrite: true);
        return token;
    }

    public async Task<BackupEntry?> GetAsync(string backupToken, CancellationToken ct = default)
    {
        var path = Path.Combine(_directory, backupToken);
        if (!File.Exists(path)) return null;
        var json = await File.ReadAllTextAsync(path, ct).ConfigureAwait(false);
        return JsonSerializer.Deserialize<BackupEntry>(json, Json);
    }

    public async Task<IReadOnlyList<BackupEntry>> ListAsync(CancellationToken ct = default)
    {
        var results = new List<BackupEntry>();
        foreach (var file in Directory.EnumerateFiles(_directory, "*.json").OrderBy(f => f))
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var entry = JsonSerializer.Deserialize<BackupEntry>(
                    await File.ReadAllTextAsync(file, ct).ConfigureAwait(false), Json);
                if (entry is not null) results.Add(entry);
            }
            catch (JsonException)
            {
                // Corrupt entry: skip rather than fail the whole listing (fiche 14).
            }
        }
        return results;
    }

    public Task RemoveAsync(string backupToken, CancellationToken ct = default)
    {
        var path = Path.Combine(_directory, backupToken);
        if (File.Exists(path)) File.Delete(path);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Keeps only the newest <paramref name="keepMax"/> backups and deletes the rest
    /// (spec fiche 11/14: bounded local data, no unbounded growth). File names are
    /// timestamp-prefixed, so lexical order is chronological. Returns how many were
    /// deleted. Never throws on a single delete failure.
    /// </summary>
    public Task<int> PruneAsync(int keepMax, CancellationToken ct = default)
    {
        if (keepMax < 0) keepMax = 0;
        var files = Directory.EnumerateFiles(_directory, "*.json").OrderBy(f => f, StringComparer.Ordinal).ToList();
        int toDelete = Math.Max(0, files.Count - keepMax);
        int deleted = 0;
        for (int i = 0; i < toDelete; i++)
        {
            ct.ThrowIfCancellationRequested();
            try { File.Delete(files[i]); deleted++; } catch { /* ignore a locked/corrupt file */ }
        }
        return Task.FromResult(deleted);
    }

    private static string Sanitize(string key)
    {
        Span<char> buffer = stackalloc char[key.Length];
        var invalid = Path.GetInvalidFileNameChars();
        for (int i = 0; i < key.Length; i++)
            buffer[i] = Array.IndexOf(invalid, key[i]) >= 0 || key[i] is '\\' or '/' ? '_' : key[i];
        return new string(buffer);
    }
}
