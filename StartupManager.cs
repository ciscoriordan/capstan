using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Win32;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;

namespace Capstan;

/// <summary>
/// "Run at Windows startup" for both distributions:
/// the MSIX/Store package uses its StartupTask, the plain .exe uses the HKCU Run key.
/// </summary>
public static class StartupManager
{
    /// <summary>Must match the TaskId in packaging/Package.appxmanifest.</summary>
    private const string StartupTaskId = "CapstanStartup";
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValueName = "Capstan";

    public static bool IsPackaged { get; } = DetectPackaged();

    /// <summary>True when Windows launched the app at sign-in.</summary>
    public static bool LaunchedAtStartup(string[] args)
    {
        foreach (string arg in args)
        {
            if (arg.Equals("--minimized", StringComparison.OrdinalIgnoreCase) ||
                arg.Equals("/minimized", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        if (!IsPackaged) return false;

        try
        {
            return AppInstance.GetActivatedEventArgs()?.Kind == ActivationKind.StartupTask;
        }
        catch (Exception ex)
        {
            App.Log($"Activation check failed: {ex.Message}");
            return false;
        }
    }

    public static async Task<bool> IsEnabledAsync()
    {
        try
        {
            if (IsPackaged)
            {
                var task = await StartupTask.GetAsync(StartupTaskId);
                return task.State is StartupTaskState.Enabled or StartupTaskState.EnabledByPolicy;
            }

            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
            return key?.GetValue(RunValueName) != null;
        }
        catch (Exception ex)
        {
            App.Log($"Startup state check failed: {ex.Message}");
            return false;
        }
    }

    /// <summary>Returns the resulting state (the user can block it in Task Manager).</summary>
    public static async Task<bool> SetEnabledAsync(bool enabled)
    {
        try
        {
            if (IsPackaged)
            {
                var task = await StartupTask.GetAsync(StartupTaskId);
                if (enabled)
                {
                    var state = await task.RequestEnableAsync();
                    App.Log($"Startup task state: {state}");
                    return state is StartupTaskState.Enabled or StartupTaskState.EnabledByPolicy;
                }

                task.Disable();
                return false;
            }

            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
            if (key == null) return false;

            if (enabled)
            {
                string exePath = Environment.ProcessPath ?? "";
                if (string.IsNullOrEmpty(exePath)) return false;
                key.SetValue(RunValueName, $"\"{exePath}\" --minimized");
                return true;
            }

            key.DeleteValue(RunValueName, throwOnMissingValue: false);
            return false;
        }
        catch (Exception ex)
        {
            App.Log($"Setting startup failed: {ex.Message}");
            return false;
        }
    }

    private static bool DetectPackaged()
    {
        try
        {
            int length = 0;
            int result = GetCurrentPackageFullName(ref length, null);
            return result != APPMODEL_ERROR_NO_PACKAGE;
        }
        catch
        {
            return false;
        }
    }

    private const int APPMODEL_ERROR_NO_PACKAGE = 15700;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetCurrentPackageFullName(ref int packageFullNameLength, StringBuilder? packageFullName);
}
