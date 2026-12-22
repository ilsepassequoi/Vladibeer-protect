using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using UltimatePcOptimizer.Core.Abstractions;
using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.SystemInsight.Windows;

/// <summary>
/// Real network probe using ICMP ping and DNS (spec fiches 84/86). The measurement
/// method is explicit and reproducible; it changes nothing.
/// </summary>
public sealed class SystemNetworkProbe : INetworkProbe
{
    public async Task<PingResult> PingAsync(string host, int count, int timeoutMs, CancellationToken ct = default)
    {
        var rtts = new List<double>(count);
        int received = 0;
        using var ping = new Ping();
        for (int i = 0; i < count; i++)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var reply = await ping.SendPingAsync(host, timeoutMs).ConfigureAwait(false);
                if (reply.Status == IPStatus.Success)
                {
                    received++;
                    rtts.Add(reply.RoundtripTime);
                }
            }
            catch (PingException) { /* counts as a loss */ }
            await Task.Delay(50, ct).ConfigureAwait(false); // spacing between echoes
        }
        return new PingResult(host, count, received, rtts);
    }

    public async Task<PingResult> PingUnderLoadAsync(string host, int count, int timeoutMs, string loadUrl, CancellationToken ct = default)
    {
        using var loadCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var downloads = StartLoad(loadUrl, parallel: 4, loadCts.Token);
        try
        {
            // Give the download a moment to ramp up and fill buffers.
            await Task.Delay(500, ct).ConfigureAwait(false);
            return await PingAsync(host, count, timeoutMs, ct).ConfigureAwait(false);
        }
        finally
        {
            loadCts.Cancel();
            try { await Task.WhenAll(downloads).ConfigureAwait(false); } catch { /* cancellation expected */ }
        }
    }

    private static Task[] StartLoad(string url, int parallel, CancellationToken ct)
    {
        var tasks = new Task[parallel];
        for (int i = 0; i < parallel; i++) tasks[i] = DownloadLoopAsync(url, ct);
        return tasks;
    }

    private static async Task DownloadLoopAsync(string url, CancellationToken ct)
    {
        using var http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        var buffer = new byte[64 * 1024];
        while (!ct.IsCancellationRequested)
        {
            try
            {
                using var resp = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
                await using var stream = await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
                while (await stream.ReadAsync(buffer, ct).ConfigureAwait(false) > 0 && !ct.IsCancellationRequested) { }
            }
            catch (OperationCanceledException) { break; }
            catch { await Task.Delay(100, ct).ContinueWith(_ => { }, TaskScheduler.Default).ConfigureAwait(false); }
        }
    }

    public async Task<DnsResult> ResolveAsync(string host, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            var addrs = await Dns.GetHostAddressesAsync(host, ct).ConfigureAwait(false);
            sw.Stop();
            return new DnsResult(host, addrs.Length > 0, sw.Elapsed.TotalMilliseconds, addrs.Length);
        }
        catch (SocketException)
        {
            sw.Stop();
            return new DnsResult(host, false, sw.Elapsed.TotalMilliseconds, 0);
        }
    }
}
