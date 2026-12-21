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
    [DllImport("user32")] static extern nint GetForegroundWindow();
    CV.Point start;
    readonly nint activeWindow = GetForegroundWindow();
    readonly Canvas canvas = new();
    readonly Border box = new() { BorderBrush = new SolidColorBrush(Color.FromRgb(105, 151, 238)), BorderThickness = new Thickness(2), Background = new SolidColorBrush(Color.FromArgb(25, 105, 151, 238)), IsHitTestVisible = false };
    readonly TextBlock hint = new() { Foreground = Brushes.White, FontSize = 13, Text = "Drag a region  ·  Click a window  ·  Esc to cancel" };
    IReadOnlyList<System.Windows.Rect> targets = [];
    public CV.Rect Area;
    public Selector()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Topmost = true;
        ShowInTaskbar = false;
        Cursor = Cursors.Cross;
        Background = new SolidColorBrush(Color.FromArgb(65, 8, 18, 30));
        canvas.Children.Add(box);
        var banner = new Border { Background = new SolidColorBrush(Color.FromRgb(16, 25, 32)), BorderBrush = new SolidColorBrush(Color.FromRgb(57, 75, 84)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(7), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(24), Padding = new Thickness(16, 10, 16, 10), Child = hint, IsHitTestVisible = false };
        Content = new Grid { Children = { canvas, banner } };
        Loaded += async (_, _) =>
        {
            SetWindowPos(new WindowInteropHelper(this).Handle, -1, GetSystemMetrics(76), GetSystemMetrics(77), GetSystemMetrics(78), GetSystemMetrics(79), 0);
            targets = await Task.Run(() => ScrollTargets.Find(activeWindow));
            if (targets.Count > 0) hint.Text = "Scrollable area detected  ·  Hover to highlight  ·  Click to capture";
        };
        KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
        MouseLeftButtonDown += (_, _) => { Screen.GetCursorPos(out start); CaptureMouse(); };
        MouseMove += (_, e) =>
        {
            if (IsMouseCaptured)
            {
                var a = PointFromScreen(new Point(start.X, start.Y));
                var b = e.GetPosition(canvas);
                Canvas.SetLeft(box, Math.Min(a.X, b.X)); Canvas.SetTop(box, Math.Min(a.Y, b.Y));
                box.Width = Math.Abs(a.X - b.X); box.Height = Math.Abs(a.Y - b.Y);
                box.Visibility = Visibility.Visible;
                return;
            }
            Screen.GetCursorPos(out var cursor);
            HighlightAt(new Point(cursor.X, cursor.Y));
        };
        MouseLeftButtonUp += (_, _) =>
        {
            if (!IsMouseCaptured) return;
            Screen.GetCursorPos(out var end);
            ReleaseMouseCapture();
            Hide();
            Area = new(Math.Min(start.X, end.X), Math.Min(start.Y, end.Y), Math.Abs(start.X - end.X), Math.Abs(start.Y - end.Y));
            if (Area.Width < 6 && Area.Height < 6)
            {
                var candidate = targets.FirstOrDefault(r => r.Contains(new Point(end.X, end.Y)));
                if (!candidate.IsEmpty)
                    Area = new((int)candidate.X, (int)candidate.Y, (int)candidate.Width, (int)candidate.Height);
                else if (Screen.GetWindowRect(Screen.WindowFromPoint(end), out var bounds))
                    Area = new(bounds.L, bounds.T, bounds.R - bounds.L, bounds.B - bounds.T);
            }
            Close();
        };
    }

    void HighlightAt(Point point)
    {
        var candidate = targets.FirstOrDefault(r => r.Contains(point));
        if (candidate.IsEmpty)
        {
            box.Visibility = Visibility.Collapsed;
            return;
        }
        var topLeft = PointFromScreen(candidate.TopLeft);
        var bottomRight = PointFromScreen(candidate.BottomRight);
        Canvas.SetLeft(box, topLeft.X); Canvas.SetTop(box, topLeft.Y);
        box.Width = bottomRight.X - topLeft.X; box.Height = bottomRight.Y - topLeft.Y;
        box.Visibility = Visibility.Visible;
    }
}
