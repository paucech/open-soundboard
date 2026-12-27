using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace OpenSoundboard;

/// Fa ripulire la voce al motore finché tiene il passo, se no lascia passare l'originale: gli amici devono sentirmi sempre.
/// La voce esce 30 ms dopo, ripulita o no: così le due sono allineate e il passaggio non si sente.
public sealed class VoiceCleaner(Func<float[], float[], bool> engine, bool live)
{
    public const int Late = 3; // i pezzi di ritardo del motore
    static readonly TimeSpan Piece = TimeSpan.FromMilliseconds(10);
    static readonly TimeSpan Slack = TimeSpan.FromMilliseconds(20); // oltre, la fila verso gli amici si svuota
    const int Rest = 1000; // dieci secondi prima di riprovare: il gioco ha ancora bisogno del processore
    const int WarmUp = 100; // al motore serve un secondo per riconoscere la voce

    readonly Queue<float[]> late = new(Enumerable.Range(0, Late).Select(_ => new float[NoiseFilter.Frame]));
    readonly float[] clean = new float[NoiseFilter.Frame];
    TimeSpan behind;
    int rest;
    float share = 1; // quanta voce ripulita c'è in uscita

    /// Sta passando la voce originale.
    public bool Resting => rest > 0;

    /// Sul posto.
    public void Process(float[] frame)
    {
        if (rest > 0) rest--;
        var usable = false;
        if (rest <= WarmUp)
        {
            var start = Stopwatch.GetTimestamp();
            usable = engine(frame, clean);
            behind += Stopwatch.GetElapsedTime(start) - Piece;
            if (behind < TimeSpan.Zero) behind = TimeSpan.Zero;
            if (!usable || live && behind > Slack) (rest, behind) = (Rest + WarmUp, TimeSpan.Zero);
        }

        late.Enqueue([.. frame]);
        late.Dequeue().CopyTo(frame, 0);
        var (before, after) = (usable ? share : 0, rest > 0 ? 0f : 1f);
        share = after;
        if (!usable) return;
        for (var i = 0; i < frame.Length; i++) frame[i] += (clean[i] - frame[i]) * (before + (after - before) * i / frame.Length);
    }
}

/// DeepFilterNet 3, dalla libreria in native/: toglie i rumori anche da sotto la voce.
/// gain porta la voce al volume che gli serve: sotto un certo livello crede che sia silenzio. In uscita il volume è quello di prima.
public sealed class DeepFilter(float gain) : IDisposable
{
    const float Limit = 12; // dB: scelto dall'utente all'ascolto. Di più toglie meglio i tasti, ma la voce è meno naturale

    readonly State engine = voicecleaner_create(Limit) is { IsInvalid: false } created ? created
        : throw new IOException("il motore che toglie i rumori non parte.");

    readonly float[] loud = new float[NoiseFilter.Frame];

    /// Falso se il risultato non si può usare.
    public bool Process(float[] input, float[] output)
    {
        for (var i = 0; i < loud.Length; i++) loud[i] = input[i] * gain;
        var usable = voicecleaner_process(engine, loud, output);
        for (var i = 0; i < loud.Length; i++) output[i] /= gain;
        return usable;
    }

    public void Dispose() => engine.Dispose();

    /// Usato dopo la chiusura dà un'eccezione, invece di far crollare il programma.
    sealed class State() : SafeHandleZeroOrMinusOneIsInvalid(ownsHandle: true)
    {
        protected override bool ReleaseHandle()
        {
            voicecleaner_destroy(handle);
            return true;
        }
    }

    [DllImport("voicecleaner")] static extern State voicecleaner_create(float limitDb);
    [DllImport("voicecleaner")] static extern void voicecleaner_destroy(IntPtr engine);
    [DllImport("voicecleaner")] [return: MarshalAs(UnmanagedType.I1)]
    static extern bool voicecleaner_process(State engine, float[] input, [Out] float[] output);
}
