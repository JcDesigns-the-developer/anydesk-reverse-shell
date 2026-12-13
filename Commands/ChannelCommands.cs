using DeviceSync.Native;
using DeviceSync.Terminal;

namespace DeviceSync.Commands;

public static class ChannelCommands
{
    public static void Register(CommandRegistry r)
    {
        r.Add("hide", (c, _) => { ConsoleWindow.Hide(); c.Ok("hidden"); });
        r.Add("show", (c, _) => { ConsoleWindow.Show(); c.Ok("shown"); });
        r.Add("size", (c, _) => c.Line($"{Console.WindowWidth}x{Console.WindowHeight}"));

        r.Add("color", (c, a) =>
        {
            bool on = !a.Trim().Equals("off", StringComparison.OrdinalIgnoreCase);
            if (c.Editor != null) c.Editor.Color = on;
            c.Ok(on ? "on" : "off");
        });

        r.Add("echo", (c, a) =>
        {
            bool on = !a.Trim().Equals("off", StringComparison.OrdinalIgnoreCase);
            if (c.Editor != null) c.Editor.Echo = on;
            c.Ok(on ? "on" : "off");
        });

        r.Add("reconnect", (c, _) =>
        {
            c.Note("dropping channel");
            c.Term.Write("\x1b[0m");
            if (c.Term is Transport.TcpTerminal t) t.Close();
        });
    }
}