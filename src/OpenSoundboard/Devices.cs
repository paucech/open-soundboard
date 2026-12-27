using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;
using NAudio.Wave;

namespace OpenSoundboard;

public record AudioDevice(string Id, string Name);

public static class Devices
{
    /// Le uscite attive, con quella predefinita di Windows per prima.
    public static IReadOnlyList<AudioDevice> List()
    {
        using var enumerator = new MMDeviceEnumerator();
        var active = Active(enumerator, DataFlow.Render);
        if (active.Count == 0) return active;

        using var preferred = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
        return [.. active.OrderByDescending(d => d.Id == preferred.ID)];
    }

    static List<AudioDevice> Active(MMDeviceEnumerator enumerator, DataFlow flow)
    {
        using var devices = enumerator.EnumerateAudioEndPoints(flow, DeviceState.Active);
        return [.. devices.Select(device =>
        {
            using (device) return new AudioDevice(device.ID, device.FriendlyName);
        })];
    }

    public static string? GuessHeadphones(IReadOnlyList<AudioDevice> devices) =>
        (devices.FirstOrDefault(d => d.Name.StartsWith("Cuffie", StringComparison.OrdinalIgnoreCase))
            ?? devices.FirstOrDefault(d => !IsCable(d)))?.Id;

    public static string? GuessCable(IReadOnlyList<AudioDevice> devices) => devices.FirstOrDefault(IsCable)?.Id;

    // Non basta "CABLE": VB-Cable crea anche altre uscite, per esempio "CABLE In 16 Ch".
    static bool IsCable(AudioDevice device) => device.Name.StartsWith("CABLE Input", StringComparison.OrdinalIgnoreCase);

    public static IWavePlayer Open(string id)
    {
        using var enumerator = new MMDeviceEnumerator();
        return new WasapiPlayerBuilder().WithDevice(enumerator.GetDevice(id)).WithLatency(50)
            .WithMmcssThreadPriority("Pro Audio").Build(); // senza scatti anche col gioco che occupa il processore
    }

    /// Il microfono, a 48 kHz mono, finché non si chiama Dispose. I pezzi arrivano da un altro thread.
    public static IDisposable Capture(string id, Action<ReadOnlySpan<float>> write)
    {
        using var enumerator = new MMDeviceEnumerator();
        var recorder = new WasapiRecorderBuilder().WithDevice(enumerator.GetDevice(id)).WithBufferLength(50)
            .WithFormat(WaveFormat.CreateIeeeFloatWaveFormat(NoiseFilter.Rate, 1)).WithMmcssThreadPriority("Pro Audio").Build();
        recorder.DataAvailable += (samples, _, _, _) => write(MemoryMarshal.Cast<byte, float>(samples));
        try
        {
            recorder.StartRecording();
            return recorder;
        }
        catch
        {
            recorder.Dispose();
            throw;
        }
    }

    /// Il microfono che Windows manda su questa uscita con "Ascolta il dispositivo", se ce n'è uno.
    public static string? ListenedMicrophone(string outputId) => Listened(outputId, (microphoneId, _) => microphoneId);

    /// Zittisce o ridà la voce che Windows manda su questa uscita. Falso se adesso non c'è.
    public static bool MuteListened(string outputId, bool mute) => Listened(outputId, (_, voice) =>
    {
        voice.SimpleAudioVolume.Mute = mute;
        return true;
    });

    /// La voce mandata da Windows è una sessione audio come quella di un programma, col codice del microfono da cui viene.
    static T? Listened<T>(string outputId, Func<string, AudioSessionControl, T> use)
    {
        using var enumerator = new MMDeviceEnumerator();
        var microphones = Active(enumerator, DataFlow.Capture);
        using var output = enumerator.GetDevice(outputId);
        if (output.State != DeviceState.Active) return default;

        var sessions = output.AudioSessionManager.Sessions;
        for (var i = 0; i < sessions.Count; i++)
        {
            using var session = sessions[i];
            if (session.State == AudioSessionState.AudioSessionStateExpired) continue;
            var id = session.GetSessionIdentifier;
            if (microphones.Find(m => id.EndsWith(m.Id[m.Id.LastIndexOf('{')..], StringComparison.OrdinalIgnoreCase)) is { } microphone)
                return use(microphone.Id, session);
        }
        return default;
    }
}
