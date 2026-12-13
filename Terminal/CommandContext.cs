using System.Diagnostics;
using DeviceSync.Core;
using DeviceSync.Terminal;
using DeviceSync.Transport;

  namespace DeviceSync.Terminal;
  
    public sealed class CommandContext
    {
          public ITerminal Term { get; }
          public Config Cfg { get; }
          public Dictionary<string, string> Env { get; } = new(StringComparer.OrdinalIgnoreCase);
          public Dictionary<int, Process> Jobs { get; } = new();
          public string Cwd { get; set; } = Paths.Home;
          public Action<string> SetCwd { get; set; }
      
          public CommandContext(ITerminal term, Config cfg) { Term = term; Cfg = cfg; }
      
          public LineEditor Editor => Term.Editor;
          public bool Connected => Term.IsOpen;
      
          public void Raw(string s) => Term.Write(s);
          public void Line(string s) => Term.Write((s ?? "").TrimEnd() + "\r\n");
          public void Ok(string s) => Term.Write(Ansi.Green + s + Ansi.Reset + "\r\n");
          public void Err(string s) => Term.Write(Ansi.Red + s + Ansi.Reset + "\r\n");
          public void Note(string s) => Term.Write(Ansi.Gray + s + Ansi.Reset + "\r\n");
          public void Prompt() => Term.Write(Term.Editor?.CurrentPrompt ?? "");
      
          public string Resolve(string p) => IoExtensions.Resolve(Cwd, p);
  }