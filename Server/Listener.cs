using System.Net;
using System.Net.Sockets;
using DeviceSync.Core;
using DeviceSync.Protocol;
using DeviceSync.Transport;

namespace DeviceSync.Server;

public static class Listener
{
    public static async Task RunAsync(Config cfg, CancellationToken ct)
    {
        var cert = Tls.EnsureServerCert();
        Console.WriteLine($"psk {cfg.Psk}");
        Console.WriteLine($"pin {File.ReadAllText(Tls.PinPath)}");

        var listener = new TcpListener(IPAddress.Any, cfg.Port);
        listener.Start();
        Console.WriteLine($"listening on 0.0.0.0:{cfg.Port}");

        while (!ct.IsCancellationRequested)
        {
            TcpClient tcp;
            try { tcp = await listener.AcceptTcpClientAsync(ct); }
            catch { break; }

            _ = Task.Run(async () =>
            {
                try
                {
                    var raw = tcp.GetStream();
                    var ssl = Tls.Server(raw, cert);
                    if (cfg.Key.Length == 32 && !Auth.ServerHandshake(ssl, cfg.Key))
                    {
                        Log.Warn("auth rejected from " + tcp.Client.RemoteEndPoint);
                        tcp.Close();
                        return;
                    }
                    if (cfg.Mask) HttpMask.SkipPreamble(ssl);

                    Console.WriteLine($"\r\n[session] {tcp.Client.RemoteEndPoint}");
                    var pump = OperatorConsole.PumpAsync(ssl, ct);
                    var buf = new byte[8192];
                    int n;
                    while ((n = await ssl.ReadAsync(buf, ct)) > 0)
                    {
                        await Console.OpenStandardOutput().WriteAsync(buf.AsMemory(0, n), ct);
                        await Console.OpenStandardOutput().FlushAsync(ct);
                    }
                    Console.WriteLine("\r\n[closed]");
                    tcp.Close();
                }
                catch (Exception ex) { Log.Error("listener: " + ex.Message); }
            }, ct);
        }

        listener.Stop();
    }
}