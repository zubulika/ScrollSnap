using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Input;
using System.Runtime.InteropServices;
using ScrollSnap.Core;
using CV = OpenCvSharp;

namespace ScrollSnap.App;

sealed class Selector : Window
{
    [DllImport("user32")] static extern int GetSystemMetrics(int n);
    [DllImport("user32")] static extern bool SetWindowPos(nint h, nint after, int x, int y, int w, int height, int flags);
    CV.Point start;
    public CV.Rect Area;
    public Selector()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Topmost = true;
        ShowInTaskbar = false;
        Cursor = Cursors.Cross;
        Background = new SolidColorBrush(Color.FromArgb(65, 8, 18, 30));
        var canvas = new Canvas();
        var box = new Border { BorderBrush = Brushes.Turquoise, BorderThickness = new Thickness(2) };
        canvas.Children.Add(box);
        Content = new Grid { Children = { canvas, new Border { Background = new SolidColorBrush(Color.FromRgb(20, 30, 44)), CornerRadius = new CornerRadius(8), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(24), Padding = new Thickness(18, 10, 18, 10), Child = new TextBlock { Foreground = Brushes.White, Text = "Drag a region     /     Click a window     /     Esc to cancel" } } } };
        Loaded += (_, _) => SetWindowPos(new WindowInteropHelper(this).Handle, -1, GetSystemMetrics(76), GetSystemMetrics(77), GetSystemMetrics(78), GetSystemMetrics(79), 0);
        KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
        MouseLeftButtonDown += (_, _) => { Screen.GetCursorPos(out start); CaptureMouse(); };
        MouseMove += (_, e) =>
        {
            if (!IsMouseCaptured) return;
            var a = PointFromScreen(new Point(start.X, start.Y));
            var b = e.GetPosition(canvas);
            Canvas.SetLeft(box, Math.Min(a.X, b.X)); Canvas.SetTop(box, Math.Min(a.Y, b.Y));
            box.Width = Math.Abs(a.X - b.X); box.Height = Math.Abs(a.Y - b.Y);
        };
        MouseLeftButtonUp += (_, _) =>
        {
            if (!IsMouseCaptured) return;
            Screen.GetCursorPos(out var end);
            ReleaseMouseCapture();
            Hide();
            Area = new(Math.Min(start.X, end.X), Math.Min(start.Y, end.Y), Math.Abs(start.X - end.X), Math.Abs(start.Y - end.Y));
            if (Area.Width < 6 && Area.Height < 6 && Screen.GetWindowRect(Screen.WindowFromPoint(end), out var b))
                Area = new(b.L, b.T, b.R - b.L, b.B - b.T);
            Close();
        };
    }
}
