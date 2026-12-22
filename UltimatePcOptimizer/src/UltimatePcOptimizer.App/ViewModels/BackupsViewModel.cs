using System.Collections.ObjectModel;
using System.IO;
using UltimatePcOptimizer.App.Services;
using UltimatePcOptimizer.Core.Abstractions;
using UltimatePcOptimizer.Core.Backup;

namespace UltimatePcOptimizer.App.ViewModels;

public sealed class BackupRow
{
    public required string Token { get; init; }
    public required string Summary { get; init; }
    public required RelayCommand RestoreCommand { get; init; }

    private string _result = "";
    public string Result { get => _result; set { _result = value; } }
}

/// <summary>
/// Backups / history page (spec fiche 99/101). Lists captured prior states and lets
/// the user restore any single one (selective restore). Loading and restoring are
/// async and never block.
/// </summary>
public sealed class BackupsViewModel : ViewModelBase
{
    private readonly IBackupStore _store;
    private readonly IChangeRestorer? _restorer;
    public ObservableCollection<BackupRow> Entries { get; } = new();

    private string _status = "Chaque changement appliqué est sauvegardé ici avant exécution.";
    public string Status { get => _status; set => Set(ref _status, value); }

    public RelayCommand RefreshCommand { get; }

    public BackupsViewModel(IBackupStore store, IChangeRestorer? restorer = null)
    {
        _store = store;
        _restorer = restorer;
        RefreshCommand = new RelayCommand(RefreshAsync);
        _ = RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        Entries.Clear();
        var all = await _store.ListAsync();
        foreach (var e in all)
        {
            var token = $"{e.CapturedAt.UtcDateTime:yyyyMMddTHHmmssfff}_{Sanitize(e.BackupKey)}.json";
            Entries.Add(new BackupRow
            {
                Token = token,
                Summary = $"{e.CapturedAt.LocalDateTime:g} · {e.RuleId} · {e.BackupKey} : " +
                          $"« {e.PriorValue ?? "(absent)"} » → « {e.AppliedValue} »",
                RestoreCommand = new RelayCommand(() => RestoreAsync(token)),
            });
        }
        Status = Entries.Count == 0
            ? "Aucune sauvegarde pour l'instant (aucun changement n'a encore été appliqué)."
            : $"{Entries.Count} sauvegarde(s). « Restaurer » rétablit une seule modification.";
    }

    private async Task RestoreAsync(string token)
    {
        if (_restorer is null) { Status = "Restauration indisponible dans ce contexte."; return; }
        var result = await _restorer.RestoreAsync(token);
        Status = "Restauration : " + result.Message;
        await RefreshAsync();
    }

    private static string Sanitize(string key)
    {
        var invalid = Path.GetInvalidFileNameChars();
        return new string(key.Select(c => invalid.Contains(c) || c is '\\' or '/' ? '_' : c).ToArray());
    }
}
