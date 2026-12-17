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
