using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;

namespace Capstan;

/// <summary>
/// Diagnostic log written on a background thread, so callers (including the
/// low-level keyboard hooks) never wait on disk I/O.
/// Location: %LOCALAPPDATA%\Capstan\capstan.log (redirected per-package under MSIX).
/// Records app events and errors only, never keystrokes.
/// </summary>
public static class AppLog
{
    private const long MaxBytes = 1_000_000;

    private static readonly BlockingCollection<string> Queue = new(boundedCapacity: 1000);
    private static readonly Thread Writer;

    public static string Directory { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Capstan");

    public static string FilePath { get; } = Path.Combine(Directory, "capstan.log");

    static AppLog()
    {
        Writer = new Thread(WriteLoop) { IsBackground = true, Name = "Capstan log writer" };
        Writer.Start();
    }

    public static void Write(string message)
    {
        // Drop the line rather than block if the writer falls behind.
        Queue.TryAdd($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | {message}");
    }

    /// <summary>Flush pending lines; call on exit.</summary>
    public static void Flush(TimeSpan timeout)
    {
        Queue.CompleteAdding();
        Writer.Join(timeout);
    }

    private static void WriteLoop()
    {
        try
        {
            System.IO.Directory.CreateDirectory(Directory);
        }
        catch { }

        foreach (string line in Queue.GetConsumingEnumerable())
        {
            try
            {
                var info = new FileInfo(FilePath);
                if (info.Exists && info.Length > MaxBytes)
                {
                    info.Delete();
                }

                File.AppendAllText(FilePath, line + Environment.NewLine);
            }
            catch { }
        }
    }
}
