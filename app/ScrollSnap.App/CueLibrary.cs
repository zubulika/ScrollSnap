using System.IO;
using System.Runtime.InteropServices;

namespace ScrollSnap.App;

static class CueLibrary
{
    enum Cue { Begin, Complete, Cancel }
    readonly record struct Note(double Frequency, double Start, double Duration, double Gain);
    static readonly Dictionary<Cue, GCHandle> Sounds = new()
    {
        [Cue.Begin] = Pin(Wave(new Note(659.25, 0, 0.2, 0.2), new Note(987.77, 0.12, 0.28, 0.14))),
        [Cue.Complete] = Pin(Wave(new Note(523.25, 0, 0.24, 0.17), new Note(783.99, 0.11, 0.24, 0.16), new Note(1046.5, 0.22, 0.38, 0.13))),
        [Cue.Cancel] = Pin(Wave(new Note(587.33, 0, 0.18, 0.15), new Note(392, 0.13, 0.26, 0.12)))
    };

    [DllImport("winmm.dll", EntryPoint = "PlaySoundW", SetLastError = true)]
    static extern bool PlaySound(nint sound, nint module, uint flags);

    public static void Begin() => Play(Cue.Begin);
    public static void Complete() => Play(Cue.Complete);
    public static void Cancel() => Play(Cue.Cancel);

    static void Play(Cue cue)
    {
        if (OperatingSystem.IsWindows()) PlaySound(Sounds[cue].AddrOfPinnedObject(), 0, 0x5);
    }

    static GCHandle Pin(byte[] wave)
    {
        var handle = GCHandle.Alloc(wave, GCHandleType.Pinned);
        return handle;
    }

    static byte[] Wave(params Note[] notes)
    {
        const int rate = 24000;
        const short channels = 1;
        const short bits = 16;
        int samples = (int)Math.Ceiling((notes.Max(n => n.Start + n.Duration) + 0.12) * rate);
        using var stream = new MemoryStream(44 + samples * 2);
        using var writer = new BinaryWriter(stream);
        writer.Write("RIFF"u8); writer.Write(36 + samples * 2); writer.Write("WAVE"u8);
        writer.Write("fmt "u8); writer.Write(16); writer.Write((short)1); writer.Write(channels);
        writer.Write(rate); writer.Write(rate * channels * bits / 8); writer.Write((short)(channels * bits / 8)); writer.Write(bits);
        writer.Write("data"u8); writer.Write(samples * 2);
        for (int i = 0; i < samples; i++)
        {
            double time = (double)i / rate, value = 0;
            foreach (var note in notes)
            {
                double elapsed = time - note.Start;
                if (elapsed < 0 || elapsed > note.Duration) continue;
                double attack = Math.Min(1, elapsed / 0.012);
                double release = Math.Min(1, (note.Duration - elapsed) / 0.16);
                double envelope = Math.Max(0, Math.Min(attack, release));
                double phase = 2 * Math.PI * note.Frequency * elapsed;
                value += note.Gain * envelope * (Math.Sin(phase) + 0.16 * Math.Sin(phase * 2) + 0.045 * Math.Sin(phase * 3.01));
            }
            writer.Write((short)(Math.Clamp(value, -0.85, 0.85) * short.MaxValue));
        }
        return stream.ToArray();
    }
}