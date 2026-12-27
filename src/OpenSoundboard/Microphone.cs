using System.IO;
using NAudio.Wave;

namespace OpenSoundboard;

/// Manda agli amici la voce ripulita al posto di quella che arriva da Windows.
/// Appena qualcosa non va torna quella di Windows: gli amici devono sentirmi sempre.
public sealed class Microphone(
    Func<string, string?> listened,
    Func<string, bool, bool> mute,
    Func<string, Action<ReadOnlySpan<float>>, IDisposable> capture,
    Func<string, IWavePlayer> open) : IDisposable
{
    sealed record Line(string OutputId, string MicrophoneId, Calibration Calibration, bool CleanSpeech, CleanVoice Voice, IDisposable Capture)
    {
        public long Received { get; set; }
        public IWavePlayer? Output { get; set; }
    }

    readonly Lock busy = new();
    volatile bool closed;
    Line? line;
    string? taken; // l'uscita su cui abbiamo messo le mani: smettendo va ridata la voce di Windows

    /// L'uscita su cui mandare la voce ripulita. Vuota: pulizia spenta.
    public string? OutputId { get; set; }

    /// Serve prima di dare OutputId.
    public Calibration Calibration { get; set; } = new(1, 0.5f);

    /// Toglie i rumori anche mentre parlo.
    public bool CleanSpeech { get; set; }

    /// Cosa non va, da dire all'utente. Cambia fuori dal thread della finestra.
    public string? Problem { get; private set; }
    public event Action? ProblemChanged;

    /// Controlla ogni secondo, mai due volte insieme.
    public void Start() => Task.Run(async () =>
    {
        while (!closed)
        {
            Check();
            await Task.Delay(1000);
        }
    });

    public void Check()
    {
        string? problem;
        lock (busy)
        {
            try
            {
                problem = Update();
            }
            catch (Exception e)
            {
                Close();
                problem = $"Gli amici ti sentono senza pulizia: {e.Message}";
            }
        }
        if (problem == Problem) return;
        Problem = problem;
        ProblemChanged?.Invoke();
    }

    public void Dispose()
    {
        closed = true;
        OutputId = null;
        lock (busy) Close();
    }

    string? Update()
    {
        var (outputId, calibration, cleanSpeech) = (OutputId, Calibration, CleanSpeech);
        var microphoneId = outputId is null ? null : listened(outputId);
        if (line is null || line.OutputId != outputId || line.MicrophoneId != microphoneId
            || line.Calibration != calibration || line.CleanSpeech != cleanSpeech) Close();
        if (outputId is null) return null;
        taken = outputId; // già da ora: può essere rimasta zittita da una volta finita male
        if (microphoneId is null) return "Gli amici non ti sentono: il microfono è staccato, o in Windows è spento «Ascolta il dispositivo».";

        if (line is null)
        {
            var voice = new CleanVoice(calibration, cleanSpeech);
            line = new Line(outputId, microphoneId, calibration, cleanSpeech, voice, capture(microphoneId, voice.Write));
            return Problem; // al prossimo controllo si vede se arriva davvero qualcosa
        }

        if (line.Voice.Received == line.Received) throw new IOException("il microfono non manda niente.");
        line.Received = line.Voice.Received;

        var starting = line.Output is null;
        if (starting)
        {
            line.Output = open(outputId);
            line.Output.Init(line.Voice.Output);
        }
        else if (line.Output!.PlaybackState != PlaybackState.Playing) throw new IOException("l'uscita si è fermata.");

        mute(outputId, true); // ogni volta: Windows può averla ricreata
        if (starting) line.Output.Play();
        return line.Voice.Resting ? "Il processore è troppo occupato: per qualche secondo, mentre parli, si sentono anche i rumori." : null;
    }

    void Close()
    {
        // Prima di tutto la voce di Windows. Se adesso non c'è, per esempio col microfono staccato, si riprova al prossimo controllo.
        if (taken is not null && TryGiveBack(taken, mute)) taken = null;
        var old = line;
        line = null;
        old?.Output?.Dispose();
        old?.Capture.Dispose();
        old?.Voice.Dispose();
    }

    /// Ridà la voce di Windows. Se adesso non c'è, per esempio col microfono staccato, aspetta che torni: sarebbe ancora zittita.
    public static async Task GiveBack(string outputId, Func<string, bool, bool> mute)
    {
        while (!TryGiveBack(outputId, mute)) await Task.Delay(1000);
    }

    static bool TryGiveBack(string outputId, Func<string, bool, bool> mute)
    {
        try
        {
            return mute(outputId, false);
        }
        catch (Exception)
        {
            return false;
        }
    }
}
