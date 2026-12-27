using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using NAudio.Dsp;

namespace Soundboard;

/// Toglie dalla voce i rumori con RNNoise e tace quando non si parla. La voce esce 90 ms dopo.
public sealed class NoiseFilter(Calibration calibration) : IDisposable
{
    public const int Rate = 48000;
    public const int Frame = Rate / 100; // RNNoise lavora a pezzi di 10 ms
    const int Early = 8; // si apre 80 ms prima della parola: una S iniziale si riconosce solo quando arriva la vocale
    const int Hold = 20; // e resta aperto un po' dopo
    const int Delay = Early + 1; // un pezzo lo tiene RNNoise

    readonly State cleaner = rnnoise_create(IntPtr.Zero);
    readonly State judge = rnnoise_create(IntPtr.Zero);
    // Chi decide se è voce non sente i bassi: il rimbombo dei tasti sulla scrivania le somiglia.
    readonly BiQuadFilter[] noBass = [BiQuadFilter.HighPassFilter(Rate, 300, 0.541f), BiQuadFilter.HighPassFilter(Rate, 300, 1.307f)];
    readonly float[] judged = new float[Frame];
    readonly Queue<float[]> late = new(Enumerable.Range(0, Early).Select(_ => new float[Frame]));
    readonly Queue<bool> lately = new([false, false, false]);
    readonly Random random = new(1);
    float hiss, volume;
    int open;

    /// Ripulisce una registrazione intera, senza il ritardo.
    public static float[] Clean(ReadOnlySpan<float> recording, Calibration calibration)
    {
        using var filter = new NoiseFilter(calibration);
        var clean = new float[recording.Length + Delay * Frame];
        var frame = new float[Frame];
        for (var at = 0; at < clean.Length; at += Frame)
        {
            Array.Clear(frame);
            if (at < recording.Length) recording[at..Math.Min(at + Frame, recording.Length)].CopyTo(frame);
            filter.Process(frame);
            frame.AsSpan(0, Math.Min(Frame, clean.Length - at)).CopyTo(clean.AsSpan(at));
        }
        return clean[(Delay * Frame)..];
    }

    /// Ripulisce un pezzo sul posto. Falso se resta solo silenzio.
    public bool Process(float[] frame)
    {
        // RNNoise conosce voci di volume normale. Un fruscio cupo 19 dB più piano, che poi toglie da solo,
        // gli impedisce di scambiare i tasti per voce in una stanza silenziosa.
        for (var i = 0; i < Frame; i++)
        {
            hiss = hiss * 0.95f + 0.006f * (random.NextSingle() - 0.5f);
            var sample = frame[i] * calibration.Gain;
            judged[i] = (noBass[1].Transform(noBass[0].Transform(sample)) + hiss) * short.MaxValue;
            frame[i] = (sample + hiss) * short.MaxValue;
        }

        // Un colpo dura poco, la voce no: servono tre pezzi su quattro.
        lately.Enqueue(rnnoise_process_frame(judge, judged, judged) >= calibration.Threshold);
        open = lately.Count(voice => voice) >= 3 ? Hold + Early : open - 1;
        lately.Dequeue();

        var clean = new float[Frame];
        rnnoise_process_frame(cleaner, clean, frame);
        late.Enqueue(clean);
        late.Dequeue().CopyTo(frame, 0);

        var (before, after) = (volume, open > 0 ? 1f : 0f);
        volume = after;
        for (var i = 0; i < Frame; i++) // sfuma in 10 ms, senza schiocchi
            frame[i] *= (before + (after - before) * i / Frame) / (short.MaxValue * calibration.Gain);
        return before + after > 0;
    }

    public void Dispose()
    {
        cleaner.Dispose();
        judge.Dispose();
    }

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
