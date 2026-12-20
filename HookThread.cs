using System;
using System.Threading;
using System.Windows.Threading;

namespace Capstan;

/// <summary>
/// Dedicated high-priority thread that owns the low-level keyboard and mouse hooks.
/// Windows calls a low-level hook on the thread that installed it, and if that thread
/// is busy (e.g. the UI redrawing) the key goes straight through unhandled. Keeping the
/// hooks off the UI thread means a Caps Lock press is never missed.
/// </summary>
public static class HookThread
{
    private static Thread? _thread;

    public static Dispatcher Dispatcher { get; private set; } = null!;

    public static void Start()
    {
        using var ready = new ManualResetEventSlim();
        _thread = new Thread(() =>
        {
            Dispatcher = Dispatcher.CurrentDispatcher;
            ready.Set();
            Dispatcher.Run();
        })
        {
            IsBackground = true,
            Name = "Capstan hooks",
            Priority = ThreadPriority.Highest
        };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
        ready.Wait();
    }

    public static void Invoke(Action action) => Dispatcher.Invoke(action);

    public static void Stop()
    {
        Dispatcher?.InvokeShutdown();
        _thread?.Join(TimeSpan.FromSeconds(1));
    }
}
