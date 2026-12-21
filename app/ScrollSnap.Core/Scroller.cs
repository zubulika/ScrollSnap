using System.Windows.Automation;
using System.Runtime.InteropServices;
using OpenCvSharp;
namespace ScrollSnap.Core;

public sealed class Scroller
{
    [DllImport("user32")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32")] static extern bool PostMessageW(nint h, int msg, nint w, nint l);
    [DllImport("user32")] static extern uint SendInput(uint count, Input[] input, int size);
    [StructLayout(LayoutKind.Sequential)]
    struct Input { public uint type; public long xy; public int data, flags, time; public nint extra; }
    static bool Escape() => GetAsyncKeyState(27) < 0;
    static bool Automation(Point p)
    {
        try
        {
            var el = AutomationElement.FromPoint(new System.Windows.Point(p.X, p.Y));
            for (int i = 0; i < 12 && el != null; i++, el = TreeWalker.ControlViewWalker.GetParent(el))
                if (el.TryGetCurrentPattern(ScrollPattern.Pattern, out var obj) && obj is ScrollPattern s && s.Current.VerticallyScrollable)
                {
                    s.Scroll(ScrollAmount.NoAmount, ScrollAmount.SmallIncrement);
                    return true;
                }
        }
        catch (Exception) { }
        return false;
    }
    public async Task<Mat> Run(Rect r, int delay, Func<Mat, Mat, Mat, Mat> append, CaptureSession controls)
    {
        var p = new Point(r.X + r.Width / 2, r.Y + r.Height / 2);
        Screen.GetCursorPos(out var original);
        SetCursorPos(p.X, p.Y);
        var target = Screen.WindowFromPoint(p);
        using var frames = new Frames(r);
        Mat? previous = null, result = null;
        try
        {
            await Task.Delay(delay);
            previous = await frames.Next();
            result = previous.Clone();
            int limit = Math.Min(30000, 90000000 / r.Width);
            for (int i = 0; i < 300 && !Escape() && !controls.IsFinished && result.Rows < limit; i++)
            {
                if (controls.IsCancelled) throw new OperationCanceledException();
                if (Screen.WindowFromPoint(p) != target) break;
                if (controls.Automatic && !await Task.Run(() => Automation(p)))
                {
                    Screen.GetCursorPos(out var cursor);
                    if (cursor != p) break;
                    if (SendInput(1, [new Input { data = -120, flags = 0x800 }], Marshal.SizeOf<Input>()) == 0)
                        PostMessageW(target, 0x20a, -120 << 16, (p.Y << 16) | (p.X & 65535));
                }
                await Task.Delay(delay);
                Mat current = await frames.Next();
                try
                {
                    for (int j = 0; j < 12 && !Escape() && !controls.IsFinished; j++)
                    {
                        await Task.Delay(75);
                        var next = await frames.Next();
                        bool settled = Cv2.Norm(current, next) == 0;
                        current.Dispose(); current = next;
                        if (settled) break;
                    }
                    if (Cv2.Norm(previous, current) == 0)
                    {
                        if (controls.Automatic) break;
                        continue;
                    }
                    var joined = append(result, previous, current);
                    if (joined.Rows > limit) { joined.Dispose(); break; }
                    result.Dispose(); result = joined;
                    previous.Dispose(); previous = current.Clone();
                }
                finally { current.Dispose(); }
            }
            if (controls.IsCancelled) throw new OperationCanceledException();
            var output = result; result = null; return output;
        }
        finally
        {
            previous?.Dispose(); result?.Dispose();
            Screen.GetCursorPos(out var cursor);
            if (cursor == p) SetCursorPos(original.X, original.Y);
        }
    }
}
