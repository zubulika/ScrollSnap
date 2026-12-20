using ScrollSnap.Core;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Serilog;
using OpenCvSharp;
namespace ScrollSnap.App;

public sealed partial class Program
{
    bool busy;
    static BitmapSource ImageOf(Mat m)
    {
        var src = BitmapSource.Create(m.Width, m.Height, 96, 96, PixelFormats.Bgr24, null, m.Data, checked((int)m.Step() * m.Height), (int)m.Step());
        src.Freeze();
        return src;
    }
    async void Capture()
    {
        if (busy) return;
        busy = true;
        try
        {
            var selector = new Selector();
            selector.ShowDialog();
            var r = selector.Area;
            if (r.Width < 16 || r.Height < 32) return;
            await Task.Delay(220);

            using var image = await new Scroller().Run(r, options.Delay, Stitch.Join);
            var bitmap = ImageOf(image);
            new Viewer(bitmap, options.Folder).Show();
            if (options.Copy) Clipboard.SetImage(bitmap);
        }
        catch (Exception ex) { Log.Error(ex, "Capture failed"); MessageBox.Show(ex.Message); }
        finally { busy = false; }
    }
}




