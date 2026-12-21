using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using ScrollSnap.Core;

namespace ScrollSnap.App;

sealed class CaptureOverlay : Window
{
    [DllImport("user32")] static extern int GetSystemMetrics(int index);
    [DllImport("user32")] static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);
    [DllImport("user32")] static extern bool SetWindowDisplayAffinity(nint window, uint affinity);
    const uint ExcludeFromCapture = 0x11;
    const uint NoActivate = 0x10;
    static readonly Color Ink = Color.FromRgb(17, 25, 32);
    static readonly Color Edge = Color.FromRgb(59, 76, 85);
    static readonly Color Accent = Color.FromRgb(105, 151, 238);
    static readonly Color Text = Color.FromRgb(238, 244, 245);
    readonly CaptureSession session;
    readonly System.Windows.Rect target;
    readonly TextBlock status = new() { Foreground = new SolidColorBrush(Text), FontSize = 12, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
    readonly Button automatic = new() { Content = "Auto", Width = 62 };
    readonly Button wheel = new() { Content = "Wheel", Width = 66 };
    readonly Button finish = new() { Content = "Finish", Width = 66 };
    readonly Button cancel = new() { Content = "Discard", Width = 68 };

    public CaptureOverlay(CaptureSession session, OpenCvSharp.Rect region)
    {
        this.session = session;
        target = new(region.X, region.Y, region.Width, region.Height);
        Title = "Scroll Snapper capture controls";
        Width = 466; Height = 74;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        Focusable = false;

        AutomationProperties.SetName(this, "Scroll Snapper capture controls");
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        var indicator = new Ellipse { Width = 7, Height = 7, Fill = new SolidColorBrush(Accent), Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
        var readout = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(5, 0, 10, 0) };
        readout.Children.Add(indicator);
        readout.Children.Add(status);

        var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        Configure(automatic, "Switch to automatic scrolling");
        Configure(wheel, "Switch to manual mouse-wheel scrolling");
        Configure(finish, "Finish and review the captured area");
        Configure(cancel, "Discard this capture");
        actions.Children.Add(automatic); actions.Children.Add(wheel); actions.Children.Add(finish); actions.Children.Add(cancel);

        var content = new Grid { Margin = new Thickness(12, 8, 10, 8) };
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(readout, 0); Grid.SetColumn(actions, 1);
        content.Children.Add(readout); content.Children.Add(actions);
        Content = new Border
        {
            Background = new SolidColorBrush(Ink),
            BorderBrush = new SolidColorBrush(Edge),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Child = content,
            Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 12, ShadowDepth = 2, Opacity = 0.3 }
        };

        automatic.Click += (_, _) => { session.SetAutomatic(true); Refresh(); };
        wheel.Click += (_, _) => { session.SetAutomatic(false); Refresh(); };
        finish.Click += (_, _) => { session.Finish(); Refresh(); };
        cancel.Click += (_, _) => { session.Cancel(); Refresh(); };
        Loaded += (_, _) => PlaceOutsideTarget();
        Refresh();
    }

    void Configure(Button button, string name)
    {
        button.Margin = new Thickness(2, 0, 2, 0);
        button.Height = 34;
        button.Padding = new Thickness(7, 0, 7, 0);
        button.FontSize = 11;
        button.FontWeight = FontWeights.SemiBold;
        button.Foreground = new SolidColorBrush(Text);
        button.Background = new SolidColorBrush(Color.FromRgb(35, 47, 56));
        button.BorderBrush = new SolidColorBrush(Edge);
        button.BorderThickness = new Thickness(1);
        button.FocusVisualStyle = null;
        button.Cursor = System.Windows.Input.Cursors.Hand;
        button.ToolTip = name;
        AutomationProperties.SetName(button, name);
        button.Template = ButtonTemplate();
    }

    static ControlTemplate ButtonTemplate()
    {
        var shell = new FrameworkElementFactory(typeof(Border), "Shell");
        shell.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        shell.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        shell.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        shell.SetValue(Border.CornerRadiusProperty, new CornerRadius(5));
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
        presenter.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        shell.AppendChild(presenter);

        var template = new ControlTemplate(typeof(Button)) { VisualTree = shell };
        var hover = new Trigger { Property = Button.IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(Color.FromRgb(49, 65, 73)), "Shell"));
        template.Triggers.Add(hover);
        var pressed = new Trigger { Property = Button.IsPressedProperty, Value = true };
        pressed.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(Color.FromRgb(26, 39, 45)), "Shell"));
        template.Triggers.Add(pressed);
        var focused = new Trigger { Property = Button.IsKeyboardFocusedProperty, Value = true };
        focused.Setters.Add(new Setter(Border.BorderBrushProperty, new SolidColorBrush(Accent), "Shell"));
        template.Triggers.Add(focused);
        var disabled = new Trigger { Property = Button.IsEnabledProperty, Value = false };
        disabled.Setters.Add(new Setter(UIElement.OpacityProperty, 0.45, "Shell"));
        template.Triggers.Add(disabled);
        return template;
    }

    void Refresh()
    {
        bool active = !session.IsFinished && !session.IsCancelled;
        automatic.IsEnabled = wheel.IsEnabled = active;
        finish.IsEnabled = cancel.IsEnabled = active;
        automatic.BorderBrush = new SolidColorBrush(session.Automatic ? Accent : Edge);
        wheel.BorderBrush = new SolidColorBrush(session.Automatic ? Edge : Accent);
        status.Text = session.IsCancelled ? "DISCARDING" : session.IsFinished ? "FINISHING" : session.Automatic ? "AUTO SCROLL" : "WHEEL TO SCROLL";
    }

    void PlaceOutsideTarget()
    {
        var handle = new WindowInteropHelper(this).Handle;
        SetWindowDisplayAffinity(handle, ExcludeFromCapture);
        var source = PresentationSource.FromVisual(this);
        var scale = source?.CompositionTarget?.TransformToDevice.Transform(new Vector(Width, Height)) ?? new Vector(Width, Height);
        int width = (int)Math.Ceiling(scale.X), height = (int)Math.Ceiling(scale.Y);
        int left = GetSystemMetrics(76), top = GetSystemMetrics(77);
        int right = left + GetSystemMetrics(78), bottom = top + GetSystemMetrics(79);
        var corners = new[]
        {
            (X: left + 18, Y: top + 18),
            (X: right - width - 18, Y: top + 18),
            (X: left + 18, Y: bottom - height - 18),
            (X: right - width - 18, Y: bottom - height - 18)
        };
        var position = corners.OrderBy(p => Overlap(new System.Windows.Rect(p.X, p.Y, width, height), target)).First();
        SetWindowPos(handle, -1, position.X, position.Y, width, height, NoActivate);
    }

    static double Overlap(System.Windows.Rect a, System.Windows.Rect b)
    {
        a.Intersect(b);
        return a.IsEmpty ? 0 : a.Width * a.Height;
    }
}