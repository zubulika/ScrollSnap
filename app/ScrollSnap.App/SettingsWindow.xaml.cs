using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Win32;

namespace ScrollSnap.App;

public partial class SettingsWindow : Window
{
    const uint DwmwaWindowCornerPreference = 33;
    const int DwmcpRound = 2;
    readonly Func<Program.Options, bool, string?> save;

    [DllImport("dwmapi.dll", PreserveSig = true)]
    static extern int DwmSetWindowAttribute(nint hwnd, uint attribute, ref int value, uint valueSize);

    internal SettingsWindow(Program.Options options, bool startWithWindows, Func<Program.Options, bool, string?> save)
    {
        InitializeComponent();
        this.save = save;
        ShortcutInput.Text = options.Shortcut;
        DelayInput.Text = options.Delay.ToString();
        FolderInput.Text = options.Folder;
        CopyToggle.IsChecked = options.Copy;
        SoundToggle.IsChecked = options.SoundEffects;
        StartupToggle.IsChecked = startWithWindows;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000)) return;
        var preference = DwmcpRound;
        _ = DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, DwmwaWindowCornerPreference,
            ref preference, sizeof(int));
    }

    void ChooseFolder_Click(object sender, RoutedEventArgs e)
    {
        var initialFolder = Directory.Exists(FolderInput.Text)
            ? FolderInput.Text
            : Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        var dialog = new OpenFolderDialog { Title = "Choose a save folder", InitialDirectory = initialFolder };
        if (dialog.ShowDialog(this) == true) FolderInput.Text = dialog.FolderName;
    }

    void Save_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = string.Empty;
        if (!int.TryParse(DelayInput.Text.Trim(), out var delay) || delay is < 60 or > 2000)
        {
            ErrorText.Text = "Enter a scroll delay between 60 and 2000 milliseconds.";
            DelayInput.Focus();
            DelayInput.SelectAll();
            return;
        }

        var folder = FolderInput.Text.Trim();
        if (!Directory.Exists(folder))
        {
            ErrorText.Text = "Choose an existing folder for your captures.";
            FolderInput.Focus();
            return;
        }

        var next = new Program.Options(ShortcutInput.Text.Trim(), delay, folder,
            CopyToggle.IsChecked == true, SoundToggle.IsChecked == true);
        var error = save(next, StartupToggle.IsChecked == true);
        if (error is not null)
        {
            ErrorText.Text = error;
            return;
        }

        Close();
    }

    void Cancel_Click(object sender, RoutedEventArgs e) => Close();
}
