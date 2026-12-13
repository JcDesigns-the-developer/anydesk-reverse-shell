using DeviceSync.Core;
using DeviceSync.Protocol;

  namespace DeviceSync.Transport;
  
    public sealed class Reconnector
    {
        private readonly string _host;
        private readonly int _port;
        private readonly byte[] _psk;
        private readonly bool _mask;
        private readonly Func<TcpTerminal, Task> _onConnect;
    
        public Reconnector(string host, int port, byte[] psk, bool mask, Func<TcpTerminal, Task> onConnect)
        {
            _host = host; _port = port; _psk = psk; _mask = mask; _onConnect = onConnect;
        }
    
        public async Task RunAsync(CancellationToken ct)
        {
            int backoff = 2000;
    
            while (!ct.IsCancellationRequested)
            {
                using var term = new TcpTerminal(_host, _port);
                try
                {
                    await term.ConnectAsync(ct);
    
                    Stream s = term.Raw;
                    if (_psk.Length == 32)
                    {
                        s = Tls.Client(s, _host);
                        if (!Auth.ClientHandshake(s, _psk)) throw new IOException("auth failed");
                    }
                    if (_mask) HttpMask.WritePreamble(s);
                    term.SwapStream(s);
    
                    backoff = 2000;
                    Log.Info($"channel open {term.Remote}");
                    await _onConnect(term);
                }
                catch (Exception ex) { Log.Warn("connect: " + ex.Message); }
    
                term.Close();
                try { await Task.Delay(backoff, ct); } catch { return; }
                backoff = Math.Min(backoff + 2000, 30000);
            }
        }
  }