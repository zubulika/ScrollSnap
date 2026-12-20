using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using CommunityToolkit.Mvvm.Input;
namespace ScrollSnap.App;

public sealed partial class Program
{
    record Options(string Shortcut, int Delay, string Folder, bool Copy);
    static readonly string Config = Path.Combine(Home, "settings.json");
    Options options = new("Ctrl+Shift+S", 180, Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), false);
    int active;
    bool Bind(string text)
    {
        if (new KeyGestureConverter().ConvertFromInvariantString(text) is not KeyGesture key || key.Modifiers == 0) return false;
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
        using var run = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
        var panel = new StackPanel { Margin = new Thickness(26) };
        var window = new Window { Title = "ScrollSnap   /   Settings", Content = panel, Width = 410, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterScreen };
        TextBox Field(string label, string value)
        {
            panel.Children.Add(new TextBlock { Text = label });
            var field = new TextBox { Text = value, Padding = new Thickness(8), Margin = new Thickness(0, 5, 0, 16) };
            panel.Children.Add(field); return field;
        }
        var key = Field("Capture shortcut", options.Shortcut);
        var delay = Field("Scroll delay in milliseconds (60–2000)", options.Delay.ToString());
        var folder = Field("Save folder", options.Folder);
        var copy = new CheckBox { Content = "Copy after capture", IsChecked = options.Copy };
        var startup = new CheckBox { Content = "Start with Windows", IsChecked = run.GetValue("ScrollSnap") != null, Margin = new Thickness(0, 12, 0, 22) };
        panel.Children.Add(copy); panel.Children.Add(startup);
        panel.Children.Add(new Button
        {
            Content = "Save settings",
            Padding = new Thickness(10),
            IsDefault = true,
            Command = new RelayCommand(() =>
            {
                try
                {
                    if (!int.TryParse(delay.Text, out int ms) || ms is < 60 or > 2000 || !Directory.Exists(folder.Text)) throw new Exception("Enter a valid delay and existing folder.");
                    if ((active == 0 || key.Text != options.Shortcut) && !Bind(key.Text)) throw new Exception("Choose another shortcut.");
                    options = new(key.Text, ms, folder.Text, copy.IsChecked == true);
                    File.WriteAllText(Config, JsonSerializer.Serialize(options));
                    if (startup.IsChecked == true) run.SetValue("ScrollSnap", $"\"{Environment.ProcessPath}\"");
                    else run.DeleteValue("ScrollSnap", false);
                    window.Close();
                }
                catch (Exception ex) { MessageBox.Show(ex.Message); }
            })
        });
        window.ShowDialog();
    }
}
