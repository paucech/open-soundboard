using System.Runtime.InteropServices;
using NAudio.Wave;

namespace OpenSoundboard;

/// La voce ripulita, in fila per l'uscita verso gli amici.
public sealed class CleanVoice(Calibration calibration, bool cleanSpeech = false) : IDisposable
{
    static readonly byte[] Spare = new byte[2 * NoiseFilter.Frame * sizeof(float)];

    readonly NoiseFilter filter = new(calibration, cleanSpeech);
    readonly float[] frame = new float[NoiseFilter.Frame];
    readonly BufferedWaveProvider queue = new(WaveFormat.CreateIeeeFloatWaveFormat(NoiseFilter.Rate, 1));
    int filled;

    /// Non finisce mai: senza voce dà silenzio.
    public ISampleProvider Output => field ??= queue.ToSampleProvider().ToStereo();

    /// Quanti campioni sono arrivati finora dal microfono.
    public long Received { get; private set; }

    /// Il processore non ce la fa: per ora i rumori sotto la voce restano.
    public bool Resting => filter.Resting;

    public void Write(ReadOnlySpan<float> samples)
    {
        Received += samples.Length;
        foreach (var sample in samples)
        {
            frame[filled++] = sample;
            if (filled < frame.Length) continue;
            filled = 0;
            Queue(filter.Process(frame));
        }
    }

    /// Microfono e uscita hanno due orologi, mai uguali: la differenza si recupera nei silenzi, dove non si sente.
    /// Lì la fila si accorcia se è lunga e si allunga se sta per finire, così non si svuota a metà di una parola.
    void Queue(bool voice)
    {
        var waiting = queue.BufferedBytes / (frame.Length * sizeof(float));
        if (waiting >= (voice ? 10 : 3)) return;
        if (waiting == 0 || !voice && waiting == 1) queue.AddSamples(Spare);
        queue.AddSamples(MemoryMarshal.AsBytes(frame.AsSpan()));
    }

    public void Dispose() => filter.Dispose();
}
