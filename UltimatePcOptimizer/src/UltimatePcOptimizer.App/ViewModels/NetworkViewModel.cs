using System.Collections.ObjectModel;
using UltimatePcOptimizer.App.Services;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.App.ViewModels;

public sealed class PingRow
{
    public required string Target { get; init; }
    public required string Stats { get; init; }
}

/// <summary>
/// Network page (spec fiches 81/84/86): measures latency/jitter/loss and DNS against
/// identified servers, with the method shown. Measurement only — no setting changed.
/// </summary>
public sealed class NetworkViewModel : ViewModelBase
{
    private readonly NetworkAuditService _service;

    public ObservableCollection<PingRow> Pings { get; } = new();
    public ObservableCollection<FindingRow> Findings { get; } = new();

    private string _status = "Mesure du réseau vers des serveurs identifiés. Rien n'est modifié.";
    public string Status { get => _status; set => Set(ref _status, value); }

    private string _method = "";
    public string Method { get => _method; set => Set(ref _method, value); }

    private bool _busy;
    public bool Busy { get => _busy; set { if (Set(ref _busy, value)) RunCommand.RaiseCanExecuteChanged(); } }

    public RelayCommand RunCommand { get; }

    public NetworkViewModel(NetworkAuditService service)
    {
        _service = service;
        RunCommand = new RelayCommand(RunAsync, () => !Busy);
    }

    private async Task RunAsync()
    {
        Busy = true;
        Pings.Clear(); Findings.Clear();
        var progress = new Progress<string>(m => Status = m);
        try
        {
            var (diag, findings) = await _service.RunAsync(progress: progress);
            Method = "Méthode : " + diag.Method;

            foreach (var p in diag.Pings)
                Pings.Add(new PingRow
                {
                    Target = p.Host,
                    Stats = p.Received == 0
                        ? "injoignable"
                        : $"moy {p.AverageMs:F0} ms · gigue {p.JitterMs:F0} ms · pertes {p.LossPercent:F0}% ({p.Received}/{p.Sent})"
                });

            foreach (var f in findings)
                Findings.Add(new FindingRow
                {
                    Status = f.Status.ToString(),
                    StatusBrushKey = f.Status switch
                    {
                        FindingStatus.Confirmed => "StateError",
                        FindingStatus.Probable => "StateWarning",
                        FindingStatus.ToVerify => "StatePending",
                        _ => "StateHealthy"
                    },
                    Title = f.Title,
                    Explanation = f.Explanation,
                    Sources = "Sources : " + string.Join(", ", f.EvidenceSources),
                });

            Status = findings.Count == 0
                ? "Réseau : aucun problème détecté selon les seuils documentés."
                : $"Réseau : {findings.Count} point(s) d'attention.";
        }
        catch (Exception ex)
        {
            Status = "Échec de la mesure réseau : " + ex.Message;
        }
        finally { Busy = false; }
    }
}
