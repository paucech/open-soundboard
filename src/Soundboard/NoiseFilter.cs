using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Soundboard;

/// Toglie dalla voce i rumori, tasti compresi, con RNNoise. La voce esce 10 ms dopo.
public sealed class NoiseFilter : IDisposable
{
    public const int Rate = 48000;
    public const int Frame = Rate / 100; // RNNoise lavora a pezzi di 10 ms

    readonly State rnnoise = rnnoise_create(IntPtr.Zero);
    readonly Random random = new(1);
    float hiss;

    /// Ripulisce una registrazione intera.
    public static float[] Clean(ReadOnlySpan<float> recording)
    {
        using var filter = new NoiseFilter();
        var clean = new float[recording.Length];
        var frame = new float[Frame];
        for (var at = 0; at < clean.Length; at += Frame)
        {
            var length = Math.Min(Frame, clean.Length - at);
            Array.Clear(frame);
            recording.Slice(at, length).CopyTo(frame);
            filter.Process(frame);
            frame.AsSpan(0, length).CopyTo(clean.AsSpan(at));
        }
        return clean;
    }

    /// Ripulisce un pezzo sul posto. Falso se resta solo silenzio.
    public bool Process(float[] frame)
    {
        // Un fruscio a -45 dB, che RNNoise poi toglie da solo: senza, in una stanza silenziosa scambia i tasti per voce.
        // Dev'essere cupo: uno bianco lo scambia lui per voce.
        for (var i = 0; i < Frame; i++)
        {
            hiss = hiss * 0.95f + 0.006f * (random.NextSingle() - 0.5f);
            frame[i] = (frame[i] + hiss) * short.MaxValue;
        }
        rnnoise_process_frame(rnnoise, frame, frame);

        var peak = 0f;
        for (var i = 0; i < Frame; i++) peak = Math.Max(peak, Math.Abs(frame[i] /= short.MaxValue));
        return peak > 0.001f; // -60 dB
    }

    public void Dispose() => rnnoise.Dispose();

    /// Usato dopo la chiusura dà un'eccezione, invece di far crollare il programma.
    sealed class State() : SafeHandleZeroOrMinusOneIsInvalid(ownsHandle: true)
    {
        protected override bool ReleaseHandle()
        {
            rnnoise_destroy(handle);
            return true;
        }
    }

    [DllImport("rnnoise")] static extern State rnnoise_create(IntPtr model);
    [DllImport("rnnoise")] static extern void rnnoise_destroy(IntPtr state);
    [DllImport("rnnoise")] static extern float rnnoise_process_frame(State state, [Out] float[] output, float[] input);
}
