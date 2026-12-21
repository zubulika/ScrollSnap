using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;

namespace ScrollSnap.App;

public partial class SettingsWindow : Window
{
    const uint DwmwaWindowCornerPreference = 33;
    const int DwmcpRound = 2;
    readonly Func<Program.Options, bool, string?> save;
    readonly Action capture;
    readonly Action checkForUpdates;
    Program.Options savedOptions;
    bool savedStartup;

    [DllImport("dwmapi.dll", PreserveSig = true)]
    static extern int DwmSetWindowAttribute(nint hwnd, uint attribute, ref int value, uint valueSize);

    internal SettingsWindow(Program.Options options, bool startWithWindows, Func<Program.Options, bool, string?> save,
        Action capture, Action checkForUpdates, string productName, string version, bool isDevelopmentBuild)
    {
        InitializeComponent();
        this.save = save;
        this.capture = capture;
        this.checkForUpdates = checkForUpdates;
        savedOptions = options;
        savedStartup = startWithWindows;
        Title = productName;
        BrandText.Text = productName;
        AboutProductText.Text = productName;
        ShortcutExample.Text = $"Default: {Program.DefaultShortcut}";
        VersionText.Text = $"v{version}";
        FooterVersionText.Text = $"Version {version}";
        DevelopmentBadge.Visibility = isDevelopmentBuild ? Visibility.Visible : Visibility.Collapsed;
        AboutDevelopmentText.Visibility = isDevelopmentBuild ? Visibility.Visible : Visibility.Collapsed;
        SetSavedSettings(options, startWithWindows);
        ShowPage(HomePage);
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

    void ShowPage(UIElement page)
    {
        HomePage.Visibility = page == HomePage ? Visibility.Visible : Visibility.Collapsed;
        SettingsPage.Visibility = page == SettingsPage ? Visibility.Visible : Visibility.Collapsed;
        AboutPage.Visibility = page == AboutPage ? Visibility.Visible : Visibility.Collapsed;

        foreach (var (button, selected) in new[]
                 {
                     (HomeNavButton, page == HomePage),
                     (SettingsNavButton, page == SettingsPage),
                     (AboutNavButton, page == AboutPage)
                 })
        {
            button.Background = selected ? (Brush)FindResource("NavigationSelectedBrush") : Brushes.Transparent;
            button.Foreground = selected
                ? (Brush)FindResource("NavigationSelectedForegroundBrush")
                : (Brush)FindResource("NavigationDefaultForegroundBrush");
        }
    }

    void SetSavedSettings(Program.Options options, bool startWithWindows)
    {
        savedOptions = options;
        savedStartup = startWithWindows;
        ShortcutInput.Text = options.Shortcut;
        DelayInput.Text = options.Delay.ToString();
        FolderInput.Text = options.Folder;
        CopyToggle.IsChecked = options.Copy;
        SoundToggle.IsChecked = options.SoundEffects;
        StartupToggle.IsChecked = startWithWindows;
        ShortcutHint.Text = options.Shortcut;
    }

    void HomeNav_Click(object sender, RoutedEventArgs e) => ShowPage(HomePage);
    void SettingsNav_Click(object sender, RoutedEventArgs e) => ShowPage(SettingsPage);
    void AboutNav_Click(object sender, RoutedEventArgs e) => ShowPage(AboutPage);
    void StartCapture_Click(object sender, RoutedEventArgs e) => capture();
    void CheckForUpdates_Click(object sender, RoutedEventArgs e) => checkForUpdates();
    void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    void Maximize_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    void Close_Click(object sender, RoutedEventArgs e) => Close();

    void Window_StateChanged(object? sender, EventArgs e) =>
        MaximizeIcon.Data = (Geometry)FindResource(WindowState == WindowState.Maximized ? "LucideRestore" : "LucideMaximize");

    void Save_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = string.Empty;
        SavedText.Text = string.Empty;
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

        SetSavedSettings(next, StartupToggle.IsChecked == true);
        SavedText.Text = "Settings saved.";
    }

    void Cancel_Click(object sender, RoutedEventArgs e)
    {
        SetSavedSettings(savedOptions, savedStartup);
        ErrorText.Text = string.Empty;
        SavedText.Text = string.Empty;
        ShowPage(HomePage);
    }
}
