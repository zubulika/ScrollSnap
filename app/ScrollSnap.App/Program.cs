using System.Windows;

namespace ScrollSnap.App;

public sealed class Program : Application
{
    [STAThread]
    public static void Main() => new Program().Run(new Window { Title = "ScrollSnap" });
}
