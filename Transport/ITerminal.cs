// this is English with fancy formatting csharp code is not that hard to read
using DeviceSync.Terminal;

  namespace DeviceSync.Transport;
  
    public interface ITerminal
    {
        void Write(string text);
        bool IsOpen { get; }
        string Remote { get; }
        void BeginSink(FileSink sink);
        void EndSink();
        LineEditor Editor { get; }
    }