System.Net.Sockets;
using System.Text;
using DeviceSync.Core;
using DeviceSync.Terminal;
// i alr know someone is js going to shit on my cs formatting T-T
namespace DeviceSync.Transport;
  
    public sealed class TcpTerminal : ITerminal, IDisposable
    {
        private readonly string _host;
        private readonly int _port;
        private readonly Decoder _dec = Encoding.UTF8.GetDecoder();
        private readonly object _sync = new();
        private TcpClient _client;
        private Stream _s;
        private FileSink _sink;
    
        public ChannelState State { get; private set; } = ChannelState.Idle;
        public bool IsOpen => State == ChannelState.Open && _s != null;
        public string Remote => $"{_host}:{_port}";
        public LineEditor Editor { get; private set; }
        public Action<FileSink> OnSinkComplete { get; set; }
    
        public TcpTerminal(string host, int port) { _host = host; _port = port; }
    
        public void Write(string text)
        {
            var s = _s;
            if (s == null) return;
            byte[] b = Encoding.UTF8.GetBytes(text);
            lock (_sync) { try { s.Write(b, 0, b.Length); s.Flush(); } catch { } }
        }
    
        public void BeginSink(FileSink sink) => _sink = sink;
        public void EndSink() => _sink = null;
        public void Attach(LineEditor editor) => Editor = editor;
        public void SwapStream(Stream s) => _s = s;
        public Stream Raw => _s;
    
        public async Task ConnectAsync(CancellationToken ct)
        {
            State = ChannelState.Connecting;
            _client = new TcpClient { NoDelay = true };
            await _client.ConnectAsync(_host, _port, ct);
            _s = _client.GetStream();
            State = ChannelState.Open;
        }
    
        public async Task ReadLoopAsync(CancellationToken ct)
        {
            var bytes = new byte[8192];
            var chars = new char[8192];
    
            while (!ct.IsCancellationRequested && State == ChannelState.Open)
            {
                int n;
                try { n = await _s.ReadAsync(bytes, 0, bytes.Length, ct); }
                catch { break; }
                if (n <= 0) break;
    
                if (_sink != null)
                {
                    _sink.Accept(bytes, n);
                    if (!_sink.Active)
                    {
                        var done = _sink;
                        _sink = null;
                        done.Dispose();
                        OnSinkComplete?.Invoke(done);
                    }
                    continue;
                }
    
                int cc = _dec.GetChars(bytes, 0, n, chars, 0);
                for (int i = 0; i < cc; i++) await Editor.Feed(chars[i]);
            }
    
            State = ChannelState.Closed;
        }
    
        public void Close()
        {
            State = ChannelState.Closed;
            try { _s?.Close(); } catch { }
            try { _client?.Close(); } catch { }
            _s = null;
        }
    
        public void Dispose() => Close();
    }