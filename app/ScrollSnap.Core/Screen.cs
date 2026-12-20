using System.Runtime.InteropServices;
using OpenCvSharp;
namespace ScrollSnap.Core;

public static class Screen
{
    [DllImport("user32")] public static extern bool GetCursorPos(out Point p);
    [DllImport("user32")] public static extern nint WindowFromPoint(Point p);
    [DllImport("user32")] public static extern bool GetWindowRect(nint h, out Bounds r);
    public struct Bounds { public int L, T, R, B; }
    [DllImport("user32")] static extern nint GetDC(nint h);
    [DllImport("user32")] static extern int ReleaseDC(nint h, nint dc);
    [DllImport("gdi32")] static extern nint CreateCompatibleDC(nint dc);
    [DllImport("gdi32")] static extern nint CreateCompatibleBitmap(nint dc, int w, int h);
    [DllImport("gdi32")] static extern nint SelectObject(nint dc, nint obj);
    [DllImport("gdi32")] static extern bool DeleteObject(nint obj);
    [DllImport("gdi32")] static extern bool DeleteDC(nint dc);
    [DllImport("gdi32")] static extern bool BitBlt(nint d, int x, int y, int w, int h, nint src, int l, int t, uint rop);
    [DllImport("gdi32")] static extern int GetDIBits(nint dc, nint bmp, int start, int rows, nint data, int[] info, int usage);
    public static Mat Grab(Rect r)
    {
        var dc = GetDC(0);
        var mem = CreateCompatibleDC(dc);
        var bmp = CreateCompatibleBitmap(dc, r.Width, r.Height);
        var old = SelectObject(mem, bmp);
        try
        {
            bool ok = BitBlt(mem, 0, 0, r.Width, r.Height, dc, r.X, r.Y, 0x40CC0020);
            SelectObject(mem, old);
            using var raw = new Mat(r.Height, r.Width, MatType.CV_8UC4);
            if (!ok || GetDIBits(mem, bmp, 0, r.Height, raw.Data, [40, r.Width, -r.Height, 2097153, 0, 0, 0, 0, 0, 0], 0) != r.Height)
                throw new InvalidOperationException("Screen capture unavailable");
            return raw.CvtColor(ColorConversionCodes.BGRA2BGR);
        }
        finally { DeleteObject(bmp); DeleteDC(mem); ReleaseDC(0, dc); }
    }
}
