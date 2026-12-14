using System;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Forms = System.Windows.Forms;

namespace Capstan;

public partial class App : Application
{
    private KeyboardHook? _hook;
    private AccentHook? _accentHook;
    private LanguageOverlay? _overlay;
    private Forms.NotifyIcon? _trayIcon;
    private MainWindow? _mainWindow;

    // Per-user names: one Capstan per signed-in user.
    private static readonly string InstanceName = $"Local\\Capstan-{Environment.UserName}";
    private Mutex? _instanceMutex;
    private EventWaitHandle? _showSignal;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _instanceMutex = new Mutex(initiallyOwned: true, InstanceName + "-mutex", out bool isFirstInstance);
        if (!isFirstInstance)
        {
            // Already running: ask that instance to show its window, then quit.
            try
            {
                using var signal = EventWaitHandle.OpenExisting(InstanceName + "-show");
                signal.Set();
            }
            catch { }

            _instanceMutex.Dispose();
            _instanceMutex = null;
            Shutdown();
            return;
        }

        _showSignal = new EventWaitHandle(false, EventResetMode.AutoReset, InstanceName + "-show");
        ThreadPool.RegisterWaitForSingleObject(_showSignal, (_, _) =>
            Dispatcher.BeginInvoke(ShowMainWindow), null, Timeout.Infinite, executeOnlyOnce: false);

        // Global exception handlers
        AppDomain.CurrentDomain.UnhandledException += (s, args) =>
        {
            Log($"FATAL: {args.ExceptionObject}");
        };

        DispatcherUnhandledException += (s, args) =>
        {
            Log($"UI Exception: {args.Exception}");
            args.Handled = true;
        };

        TaskScheduler.UnobservedTaskException += (s, args) =>
        {
            Log($"Task Exception: {args.Exception}");
            args.SetObserved();
        };

        Log("App starting");
        Settings.Load();

        try
        {
            _overlay = new LanguageOverlay();
            Log("LanguageOverlay created");

            // Hooks live on their own thread so a busy UI can never make Windows
            // skip them (which let Caps Lock presses through and dropped switches).
            HookThread.Start();

            _hook = new KeyboardHook(_overlay);
            HookThread.Invoke(_hook.Install);
            Log("KeyboardHook installed");

            _accentHook = new AccentHook();
            HookThread.Invoke(_accentHook.Install);
            Log("AccentHook installed");

            _mainWindow = new MainWindow();
            Log("MainWindow created");

            // Stay in the tray when Windows starts us at sign-in
            if (!StartupManager.LaunchedAtStartup(e.Args))
            {
                _mainWindow.Show();
            }

            SetupTrayIcon();
            Log("App started successfully");
        }
        catch (Exception ex)
        {
            Log($"Startup failed: {ex}");
            throw;
        }
    }

    private void SetupTrayIcon()
    {
        _trayIcon = new Forms.NotifyIcon
        {
            Icon = LoadIconFromResource(),
            Text = "Capstan",
            Visible = true
        };

        _trayIcon.MouseClick += (s, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left)
            {
                ShowMainWindow();
            }
        };

        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Open", null, (s, e) => ShowMainWindow());
        menu.Items.Add("Exit", null, (s, e) => Shutdown());

        _trayIcon.ContextMenuStrip = menu;
    }

    private void ShowMainWindow()
    {
        if (_mainWindow == null) return;
        _mainWindow.Show();
        if (_mainWindow.WindowState == WindowState.Minimized)
        {
            _mainWindow.WindowState = WindowState.Normal;
        }
        _mainWindow.Activate();
    }

    private Icon LoadIconFromResource()
    {
        try
        {
            var uri = new Uri("pack://application:,,,/capstan.ico");
            var stream = Application.GetResourceStream(uri)?.Stream;
            if (stream != null)
            {
                return new Icon(stream);
            }
        }
        catch (Exception ex)
        {
            Log($"Failed to load icon: {ex.Message}");
        }

        return SystemIcons.Application;
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Log("App exiting");
        _trayIcon?.Dispose();
        if (HookThread.Dispatcher != null)
        {
            HookThread.Invoke(() =>
            {
                _hook?.Uninstall();
                _accentHook?.Uninstall();
            });
            HookThread.Stop();
        }
        _showSignal?.Dispose();
        _instanceMutex?.ReleaseMutex();
        _instanceMutex?.Dispose();
        AppLog.Flush(TimeSpan.FromSeconds(1));
        base.OnExit(e);
    }

    public static void Log(string message) => AppLog.Write(message);
}
