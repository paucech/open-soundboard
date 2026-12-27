using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using NAudio.Dsp;

namespace OpenSoundboard;

/// Tace quando non si parla. Se è voce lo decide RNNoise, che a ripulirla la renderebbe ovattata:
/// quando si parla passa com'è, o ripulita da DeepFilterNet se lo si chiede. La voce esce 90 ms dopo.
/// Dal vivo (live) la pulizia si mette da parte quando il processore non ce la fa.
public sealed class NoiseFilter(Calibration calibration, bool cleanSpeech = false, bool live = true) : IDisposable
{
    public const int Rate = 48000;
    public const int Frame = Rate / 100; // RNNoise lavora a pezzi di 10 ms
    const int Early = 9; // si apre 90 ms prima della parola: una S iniziale si riconosce solo quando arriva la vocale
    const int Hold = 35; // resta aperto un po' dopo
    const float Slack = 0.4f; // una vocale trascinata a fine frase somiglia poco a una voce: per restare aperto basta una certezza più bassa,
    const int Trail = 100; // ma solo per un secondo, se no lo terrebbero aperto i tasti
    const float Fade = 0.1f; // e si chiude in 100 ms: di colpo si noterebbe

    readonly State judge = rnnoise_create(IntPtr.Zero);
    // Chi decide se è voce non sente i bassi: il rimbombo dei tasti sulla scrivania le somiglia.
    readonly BiQuadFilter[] noBass = [BiQuadFilter.HighPassFilter(Rate, 300, 0.541f), BiQuadFilter.HighPassFilter(Rate, 300, 1.307f)];
    readonly float[] judged = new float[Frame];
    readonly DeepFilter? engine = cleanSpeech ? new(calibration.Gain) : null;
    VoiceCleaner? cleaner;
    // Il motore lavora dentro l'attesa che c'è già: la voce non arriva più tardi.
    readonly Queue<float[]> late = new(Enumerable.Range(0, Early - (cleanSpeech ? VoiceCleaner.Late : 0)).Select(_ => new float[Frame]));
    readonly Queue<float> lately = new([0, 0, 0]);
    readonly Random random = new(1);
    float hiss, volume;
    int open, unsure;

    /// Il processore non ce la fa: mentre parlo passa la voce originale.
    public bool Resting => cleaner?.Resting == true;

    /// Ripulisce una registrazione intera, senza il ritardo.
    public static float[] Clean(ReadOnlySpan<float> recording, Calibration calibration, bool cleanSpeech = false)
    {
        using var filter = new NoiseFilter(calibration, cleanSpeech, live: false);
        var clean = new float[recording.Length + Early * Frame];
        var frame = new float[Frame];
        for (var at = 0; at < clean.Length; at += Frame)
        {
            Array.Clear(frame);
            if (at < recording.Length) recording[at..Math.Min(at + Frame, recording.Length)].CopyTo(frame);
            filter.Process(frame);
            frame.AsSpan(0, Math.Min(Frame, clean.Length - at)).CopyTo(clean.AsSpan(at));
        }
        return clean[(Early * Frame)..];
    }

    /// Ripulisce un pezzo sul posto. Falso se resta solo silenzio.
    public bool Process(float[] frame)
    {
        // RNNoise conosce voci di volume normale. Un fruscio cupo 19 dB più piano
        // gli impedisce di scambiare i tasti per voce in una stanza silenziosa.
        for (var i = 0; i < Frame; i++)
        {
            hiss = hiss * 0.95f + 0.006f * (random.NextSingle() - 0.5f);
            var sample = noBass[1].Transform(noBass[0].Transform(frame[i] * calibration.Gain));
            judged[i] = (sample + hiss) * short.MaxValue;
        }

        // Un colpo dura poco, la voce no: servono tre pezzi su quattro.
        lately.Enqueue(rnnoise_process_frame(judge, judged, judged));
        bool Voice(float enough) => lately.Count(sure => sure >= enough) >= 3;
        unsure = Voice(calibration.Threshold) ? 0 : unsure + 1;
        open = unsure == 0 || open > 0 && unsure <= Trail && Voice(calibration.Threshold - Slack) ? Hold + Early : open - 1;
        lately.Dequeue();

        if (engine is not null) (cleaner ??= new(engine.Process, live)).Process(frame);
        late.Enqueue([.. frame]);
        late.Dequeue().CopyTo(frame, 0);

        var (before, after) = (volume, open > 0 ? 1f : Math.Max(0, volume - Fade));
        volume = after;
        for (var i = 0; i < Frame; i++) frame[i] *= before + (after - before) * i / Frame;
        return before + after > 0;
    }

    public void Dispose()
    {
        judge.Dispose();
        engine?.Dispose();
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
