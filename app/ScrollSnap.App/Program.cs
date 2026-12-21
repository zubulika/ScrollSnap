using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.Input;
using H.NotifyIcon;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using Velopack;

namespace ScrollSnap.App;

public sealed partial class Program : Application
{
    [DllImport("user32")] static extern bool RegisterHotKey(nint hwnd, int id, uint mods, int vk);
    [DllImport("user32")] static extern bool UnregisterHotKey(nint hwnd, int id);
    readonly HwndSource source = new(new HwndSourceParameters("ScrollSnap") { WindowStyle = 0 });
    readonly TaskbarIcon tray = new();
    static readonly string Home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ScrollSnap");
    [STAThread]
    public static void Main()
    {
        VelopackApp.Build().Run();
        Directory.CreateDirectory(Home);
        Log.Logger = new LoggerConfiguration().WriteTo.File(Path.Combine(Home, "snap-.log"), rollingInterval: RollingInterval.Day, retainedFileCountLimit: 7).CreateLogger();
        using var services = new ServiceCollection().AddSingleton<Program>().BuildServiceProvider();
        services.GetRequiredService<Program>().Run();
    }
    protected override void OnStartup(StartupEventArgs e)
    {
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        var menu = new ContextMenu();
        void Item(string name, Action action)
        {
            var item = new MenuItem { Header = name };
            item.Click += (_, _) => action();
            menu.Items.Add(item);
        }
        Item("Capture", Capture);
        Item("Settings", Settings);
        Item("Check for updates", () => _ = CheckForUpdates(true));
        Item("Exit", Shutdown);
        tray.ContextMenu = menu;
        tray.ToolTipText = "ScrollSnap";
        tray.IconSource = BitmapFrame.Create(new Uri("pack://application:,,,/snap.ico"));
        tray.LeftClickCommand = new RelayCommand(Settings);
        tray.DoubleClickCommand = new RelayCommand(Settings);
        tray.ForceCreate();
        source.AddHook(Hook);
        LoadSettings();
        Dispatcher.BeginInvoke(new Action(() => _ = CheckForUpdates(false)));
    }
    nint Hook(nint h, int msg, nint w, nint l, ref bool handled)
    {
        if (msg == 0x312) Dispatcher.InvokeAsync(Capture);
        return 0;
    }

    protected override void OnExit(ExitEventArgs e)
    {
        UnregisterHotKey(source.Handle, active);
        source.Dispose();
        tray.Dispose();
        Log.CloseAndFlush();
    }
}


