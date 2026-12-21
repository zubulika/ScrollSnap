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
    void Capture() => _ = CaptureAsync();

    void CaptureFromHome()
    {
        if (busy) return;
        settingsWindow?.Hide();
        _ = CaptureAsync(true);
    }

    async Task CaptureAsync(bool returnToHome = false)
    {
        if (busy) return;
        busy = true;
        CaptureSession? session = null;
        CaptureOverlay? overlay = null;
        try
        {
            var selector = new Selector();
            selector.ShowDialog();
            var r = selector.Area;
            if (r.Width < 16 || r.Height < 32) return;
            await Task.Delay(220);

            session = new CaptureSession();
            overlay = new CaptureOverlay(session, r);
            overlay.Show();
            if (options.SoundEffects) CueLibrary.Begin();
            using var image = await new Scroller().Run(r, options.Delay, Stitch.Join, session);
            overlay.Close(); overlay = null;
            if (options.SoundEffects) CueLibrary.Complete();
            var bitmap = ImageOf(image);
            new Viewer(bitmap, options.Folder).Show();
            if (options.Copy) Clipboard.SetImage(bitmap);
        }
        catch (OperationCanceledException)
        {
            if (options.SoundEffects) CueLibrary.Cancel();
        }
        catch (Exception ex) { Log.Error(ex, "Capture failed"); MessageBox.Show(ex.Message); }
        finally
        {
            if (overlay?.IsLoaded == true) overlay.Close();
            busy = false;
            if (returnToHome && settingsWindow is { } window)
            {
                window.Show();
                window.Activate();
            }
        }
    }
}




