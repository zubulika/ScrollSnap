using Xunit;
using OpenCvSharp;
using ScrollSnap.Core;
public class StitchTests
{
    [Theory]
    [InlineData(23, 0)]
    [InlineData(73, 14)]
    [InlineData(115, 0)]
    public void Reconstruct(int step, int sticky)
    {
        using var page = new Mat(200 + step * 2, 240, MatType.CV_8UC3);
        Cv2.Randu(page, 0, 255);
        Mat Slice(int y)
        {
            using var part = page.RowRange(y, y + 200);
            var frame = part.Clone();
            if (sticky > 0)
            {
                using var header = frame.RowRange(0, sticky);
                using var footer = frame.RowRange(200 - sticky, 200);
                header.SetTo(Scalar.Black); footer.SetTo(Scalar.White);
            }
            return frame;
        }
        using var a = Slice(0); using var b = Slice(step); using var c = Slice(step * 2);
        using var first = Stitch.Join(a, a, b);
        using var all = Stitch.Join(first, b, c);
        if (sticky > 0)
        {
            using var header = page.RowRange(0, sticky);
            using var footer = page.RowRange(page.Rows - sticky, page.Rows);
            header.SetTo(Scalar.Black); footer.SetTo(Scalar.White);
        }
        Assert.Equal(page.Size(), all.Size());
        Assert.Equal(0, Cv2.Norm(page, all));
    }
}
