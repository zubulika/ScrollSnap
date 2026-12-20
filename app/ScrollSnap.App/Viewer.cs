using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
namespace ScrollSnap.App;

sealed class Viewer : Window
{
    readonly Image preview = new() { Stretch = Stretch.None, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
    BitmapSource image;
    public Viewer(BitmapSource original, string folder)
    {
        Title = "ScrollSnap   /   Review"; Width = 940; Height = 720;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        image = original;
        preview.Source = image;
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(12) };
        DockPanel.SetDock(bar, Dock.Top);
        var scroll = new ScrollViewer { Content = preview, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, Background = Brushes.WhiteSmoke, Padding = new Thickness(20) };
        Content = new DockPanel { Children = { bar, scroll } };
        bool crop = false;
        var hint = new TextBlock { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10) };
        void Button(string label, Action run)
        {
            var button = new Button { Content = label, Padding = new Thickness(15, 7, 15, 7), Margin = new Thickness(3), Background = Brushes.MidnightBlue, Foreground = Brushes.White, BorderThickness = new Thickness(0) };
            button.Click += (_, _) => { try { run(); } catch (Exception ex) { MessageBox.Show(ex.Message); } };
            bar.Children.Add(button);
        }
        Button("Copy", () => Clipboard.SetImage(image));
        Button("Save as…", () => Save(folder));
        Button("Crop", () => { crop = true; hint.Text = "Drag across the area to keep"; });
        Button("Mark", () => { crop = false; hint.Text = "Drag to outline a detail"; });
        Button("Reset", () => preview.Source = image = original);
        bar.Children.Add(hint);
        hint.Text = "Drag to outline a detail";
        Point start = default;
        preview.MouseLeftButtonDown += (_, e) => { start = e.GetPosition(preview); preview.CaptureMouse(); };
        preview.MouseLeftButtonUp += (_, e) =>
        {
            if (!preview.IsMouseCaptured) return;
            preview.ReleaseMouseCapture();
            var rect = Rect.Intersect(new Rect(start, e.GetPosition(preview)), new Rect(0, 0, image.PixelWidth, image.PixelHeight));
            if (rect.Width < 2 || rect.Height < 2) return;
            if (crop) image = new CroppedBitmap(image, new Int32Rect((int)rect.X, (int)rect.Y, (int)rect.Width, (int)rect.Height));
            else
            {
                var v = new DrawingVisual();
                using (var dc = v.RenderOpen())
                {
                    dc.DrawImage(image, new Rect(0, 0, image.Width, image.Height));
                    dc.DrawRoundedRectangle(null, new Pen(Brushes.OrangeRed, 4), rect, 4, 4);
                }
                var bitmap = new RenderTargetBitmap(image.PixelWidth, image.PixelHeight, 96, 96, PixelFormats.Pbgra32);
                bitmap.Render(v); image = bitmap;
            }
            preview.Source = image;
        };
    }
    void Save(string folder)
    {
        var dialog = new SaveFileDialog { InitialDirectory = folder, Filter = "PNG|*.png|JPEG|*.jpg|PDF|*.pdf", FileName = $"ScrollSnap-{DateTime.Now:yyyyMMdd-HHmmss}" };
        if (dialog.ShowDialog() != true) return;
        using var output = File.Create(dialog.FileName);
        if (dialog.FilterIndex != 3)
        {
            BitmapEncoder encoder = dialog.FilterIndex == 1 ? new PngBitmapEncoder() : new JpegBitmapEncoder { QualityLevel = 94 };
            encoder.Frames.Add(BitmapFrame.Create(image)); encoder.Save(output); return;
        }
        using var pdf = new PdfDocument();
        for (int y = 0; y < image.PixelHeight;)
        {
            var page = pdf.AddPage();
            double scale = page.Width.Point / image.PixelWidth;
            int rows = Math.Min(image.PixelHeight - y, (int)(page.Height.Point / scale));
            using var bytes = new MemoryStream();
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(new CroppedBitmap(image, new Int32Rect(0, y, image.PixelWidth, rows))));
            encoder.Save(bytes); bytes.Position = 0;
            using var part = XImage.FromStream(bytes);
            using var graphics = XGraphics.FromPdfPage(page);
            graphics.DrawImage(part, 0, 0, page.Width.Point, rows * scale);
            y += rows;
        }
        pdf.Save(output, false);
    }
}
