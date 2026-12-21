using ScrollSnap.Core;
using Xunit;

namespace ScrollSnap.Tests;

public class CaptureSessionTests
{
    [Fact]
    public void StartsAutomaticAndCanSwitchToMouseWheelMode()
    {
        var session = new CaptureSession();
        Assert.True(session.Automatic);
        session.SetAutomatic(false);
        Assert.False(session.Automatic);
    }

    [Fact]
    public void FinishAndCancelPreventFurtherModeChanges()
    {
        var finished = new CaptureSession();
        finished.Finish();
        finished.SetAutomatic(false);
        Assert.True(finished.IsFinished);
        Assert.True(finished.Automatic);

        var cancelled = new CaptureSession();
        cancelled.Cancel();
        cancelled.SetAutomatic(false);
        Assert.True(cancelled.IsCancelled);
        Assert.True(cancelled.Automatic);
    }
}