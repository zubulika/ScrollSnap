namespace ScrollSnap.Core;

public sealed class CaptureSession
{
    int automatic = 1;
    int finished;
    int cancelled;

    public bool Automatic => Volatile.Read(ref automatic) != 0;
    public bool IsFinished => Volatile.Read(ref finished) != 0;
    public bool IsCancelled => Volatile.Read(ref cancelled) != 0;

    public void SetAutomatic(bool value)
    {
        if (!IsFinished && !IsCancelled) Volatile.Write(ref automatic, value ? 1 : 0);
    }

    public void Finish() => Interlocked.Exchange(ref finished, 1);
    public void Cancel() => Interlocked.Exchange(ref cancelled, 1);
}