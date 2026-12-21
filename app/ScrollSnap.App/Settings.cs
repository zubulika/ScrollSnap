using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
namespace ScrollSnap.App;

public sealed partial class Program
{
    internal sealed record Options(string Shortcut, int Delay, string Folder, bool Copy, bool SoundEffects = true);
    static readonly string Config = Path.Combine(Home, "settings.json");
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    Options options = new(DefaultShortcut, 180, Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), false);
    int active;
    SettingsWindow? settingsWindow;
    bool Bind(string text)
    {
        KeyGesture? key;
        try { key = new KeyGestureConverter().ConvertFromInvariantString(text) as KeyGesture; }
        catch (Exception ex) when (ex is FormatException or ArgumentException or NotSupportedException) { return false; }
        if (key is null || key.Modifiers == 0) return false;
        int next = active == 1 ? 2 : 1;
        if (!RegisterHotKey(source.Handle, next, 0x4000 | (uint)key.Modifiers, KeyInterop.VirtualKeyFromKey(key.Key))) return false;
        if (active != 0) UnregisterHotKey(source.Handle, active);
        active = next; return true;
    }
    void LoadSettings()
    {
        try
        {
            if (File.Exists(Config)) options = JsonSerializer.Deserialize<Options>(File.ReadAllText(Config)) ?? options;
            if (Bind(options.Shortcut)) return;
        }
        catch (Exception ex) { Serilog.Log.Warning(ex, "Could not load preferences"); }
        MessageBox.Show("Shortcut unavailable. Choose another in tray settings.");
    }
    void Settings()
    {
        if (settingsWindow is { IsVisible: true } open)
        {
            if (open.WindowState == WindowState.Minimized) open.WindowState = WindowState.Normal;
            open.Activate();
            return;
        }
        settingsWindow = new SettingsWindow(options, StartsWithWindows(), SaveSettings, CaptureFromHome,
            () => _ = CheckForUpdates(true), ProductName, Version, IsDevelopmentBuild);
        settingsWindow.Closed += (_, _) => settingsWindow = null;
        settingsWindow.Show();
        settingsWindow.Activate();
    }

    bool StartsWithWindows()
    {
        using var run = Registry.CurrentUser.OpenSubKey(RunKey);
        return run?.GetValue(StartupValueName) is not null;
    }

    string? SaveSettings(Options next, bool startWithWindows)
    {
        var previous = options;
        var bindingChanged = active == 0 || next.Shortcut != previous.Shortcut;
        if (bindingChanged && !Bind(next.Shortcut)) return "That shortcut is unavailable. Choose another key combination.";

        string? previousStartupValue = null;
        var startupValueRead = false;
        try
        {
            using var run = Registry.CurrentUser.CreateSubKey(RunKey)
                ?? throw new InvalidOperationException("Could not open Windows startup settings.");
            previousStartupValue = run.GetValue(StartupValueName) as string;
            startupValueRead = true;
            if (startWithWindows) run.SetValue(StartupValueName, $"\"{Environment.ProcessPath}\"");
            else run.DeleteValue(StartupValueName, false);
            File.WriteAllText(Config, JsonSerializer.Serialize(next));
            options = next;
            return null;
        }
        catch (Exception ex)
        {
            if (bindingChanged && !Bind(previous.Shortcut))
            {
                if (active != 0) UnregisterHotKey(source.Handle, active);
                active = 0;
            }
            if (startupValueRead)
            {
                try
                {
                    using var run = Registry.CurrentUser.CreateSubKey(RunKey);
                    if (previousStartupValue is null) run?.DeleteValue(StartupValueName, false);
                    else run?.SetValue(StartupValueName, previousStartupValue);
                }
                catch (Exception rollbackError) { Serilog.Log.Warning(rollbackError, "Could not restore Windows startup preference"); }
            }
            Serilog.Log.Warning(ex, "Could not save preferences");
            return "Could not save your settings. Check your permissions and try again.";
        }
    }
}
