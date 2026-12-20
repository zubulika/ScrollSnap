using System.Runtime.InteropServices;
using Windows.Graphics.Capture;
using Windows.Graphics.DirectX;
using Windows.Graphics.DirectX.Direct3D11;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using WinRT;
using OpenCvSharp;
namespace ScrollSnap.Core;

public sealed class Frames(Rect area) : IDisposable
{
    [ComImport, Guid("3628E81B-3CAC-4C60-B7F4-23CE0E0C3356"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Factory
    {
        nint CreateForWindow(nint h, in Guid id);
        nint CreateForMonitor(nint h, in Guid id);
    }
    [DllImport("user32")] static extern nint MonitorFromPoint(Point p, int flags);
    [DllImport("user32")] static extern bool GetMonitorInfoW(nint h, int[] info);
    [DllImport("d3d11")] static extern int D3D11CreateDevice(nint adapter, int type, nint software, int flags, nint levels, int count, int sdk, out nint device, out int level, out nint context);
    [DllImport("d3d11")] static extern int CreateDirect3D11DeviceFromDXGIDevice(nint dxgi, out nint device);
    Direct3D11CaptureFramePool? pool;
    GraphicsCaptureSession? session;
    IDirect3DDevice? device;
    Rect crop;
    bool fallback;
    void Start()
    {
        var monitor = MonitorFromPoint(area.TopLeft, 0);
        int[] info = new int[10]; info[0] = 40;
        if (!GraphicsCaptureSession.IsSupported() || !GetMonitorInfoW(monitor, info) || area.Right > info[3] || area.Bottom > info[4])
            throw new NotSupportedException();
        crop = new(area.X - info[1], area.Y - info[2], area.Width, area.Height);
        var ptr = GraphicsCaptureItem.As<Factory>().CreateForMonitor(monitor, new Guid("79C3F95B-31F7-4EC2-A464-632EF5D30760"));
        GraphicsCaptureItem item;
        try { item = MarshalInterface<GraphicsCaptureItem>.FromAbi(ptr); }
        finally { Marshal.Release(ptr); }
        Marshal.ThrowExceptionForHR(D3D11CreateDevice(0, 1, 0, 32, 0, 0, 7, out var d, out _, out var ctx));
        nint dx = 0, abi = 0;
        try
        {
            var id = new Guid("54EC77FA-1377-44E6-8C32-88FD5F44C84C");
            Marshal.ThrowExceptionForHR(Marshal.QueryInterface(d, ref id, out dx));
            Marshal.ThrowExceptionForHR(CreateDirect3D11DeviceFromDXGIDevice(dx, out abi));
            device = MarshalInterface<IDirect3DDevice>.FromAbi(abi);
        }
        finally { foreach (var p in new[] { abi, dx, d, ctx }) if (p != 0) Marshal.Release(p); }
        pool = Direct3D11CaptureFramePool.CreateFreeThreaded(device, DirectXPixelFormat.B8G8R8A8UIntNormalized, 2, item.Size);
        session = pool.CreateCaptureSession(item);
        if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19041))
            session.IsCursorCaptureEnabled = false;
        else throw new NotSupportedException();
        session.StartCapture();
    }
    public async Task<Mat> Next()
    {
        if (!fallback) try
            {
                if (pool == null) Start();
                for (int i = 0; i < 25; i++)
                {
                    using var frame = pool!.TryGetNextFrame();
                    if (frame == null) { await Task.Delay(12); continue; }
                    using var bitmap = await SoftwareBitmap.CreateCopyFromSurfaceAsync(frame.Surface);
                    using var m = new Mat(bitmap.PixelHeight, bitmap.PixelWidth, MatType.CV_8UC4);
                    var buffer = new Windows.Storage.Streams.Buffer((uint)(m.Total() * 4));
                    bitmap.CopyToBuffer(buffer);
                    using var reader = DataReader.FromBuffer(buffer);
                    var bytes = new byte[buffer.Length];
                    reader.ReadBytes(bytes);
                    Marshal.Copy(bytes, 0, m.Data, bytes.Length);
                    using var roi = new Mat(m, crop);
                    return roi.CvtColor(ColorConversionCodes.BGRA2BGR);
                }
            }
            catch (Exception) { fallback = true; Dispose(); }
        return Screen.Grab(area);
    }
    public void Dispose() { session?.Dispose(); pool?.Dispose(); device?.Dispose(); session = null; pool = null; device = null; }
}
