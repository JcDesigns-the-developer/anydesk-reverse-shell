using System.Text;

namespace DeviceSync.Server;

public static class OperatorConsole
{
    public static async Task PumpAsync(Stream stream, CancellationToken ct)
    {
        using var stdin = Console.OpenStandardInput();
        var buf = new byte[1];

        while (!ct.IsCancellationRequested)
        {
            if (!Console.KeyAvailable) { await Task.Delay(10, ct); continue; }
            var k = Console.ReadKey(true);

            string send = k.Key switch
            {
                ConsoleKey.UpArrow => "\x1b[A",
                ConsoleKey.DownArrow => "\x1b[B",
                ConsoleKey.RightArrow => "\x1b[C",
                ConsoleKey.LeftArrow => "\x1b[D",
                ConsoleKey.Home => "\x1b[H",
                ConsoleKey.End => "\x1b[F",
                ConsoleKey.Backspace => "\x7f",
                ConsoleKey.Enter => "\r",
                ConsoleKey.Tab => "\t",
                ConsoleKey.Escape => "\x1b",
                _ => k.KeyChar == '\0' ? "" : k.KeyChar.ToString(),
            };

            if (k.Modifiers.HasFlag(ConsoleModifiers.Control) && k.Key == ConsoleKey.C)
                send = "\x03";

            if (send.Length == 0) continue;
            byte[] b = Encoding.UTF8.GetBytes(send);
            await stream.WriteAsync(b, ct);
            await stream.FlushAsync(ct);
        }
     }
}