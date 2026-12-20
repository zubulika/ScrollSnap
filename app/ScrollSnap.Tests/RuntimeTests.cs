using OpenCvSharp;
using Xunit;

namespace ScrollSnap.Tests;

public class RuntimeTests
{
    [Fact]
    public void NativeOpenCvReadsBgrPixels()
    {
        using var frame = new Mat(2, 3, MatType.CV_8UC3, new Scalar(12, 34, 56));
        Assert.Equal(new Vec3b(12, 34, 56), frame.At<Vec3b>(1, 2));
    }
}
