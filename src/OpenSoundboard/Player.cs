using NAudio.Wave;

namespace OpenSoundboard;

public enum Output { Headphones, Friends }

/// Riproduce i suoni su due uscite indipendenti: se una manca, l'altra funziona lo stesso.
public sealed class Player(Func<string, IWavePlayer> open) : IDisposable
{
    /// Quanti suoni insieme, al massimo: ognuno apre due uscite audio.
    public const int Most = 8;

    /// Turn dice a quale lancio appartiene: lo stesso suono può esserci due volte.
    sealed record Channel(Guid Sound, int Turn, Output Output, IWavePlayer Device, AudioFileReader Reader) : IDisposable
    {
        public void Dispose()
        {
            Device.Dispose();
            Reader.Dispose();
        }
    }

    readonly List<Channel> channels = [];
    int turn;

    public string? HeadphonesId { get; set; }
    public string? CableId { get; set; }
    public float MyVolume { get; set { field = value; ApplyVolumes(); } } = 0.5f;
    public float FriendsVolume { get; set { field = value; ApplyVolumes(); } } = 0.5f;
    /// Un suono nuovo si aggiunge a quelli in corso, invece di prenderne il posto.
    public bool Overlap { get; set; }
    /// Un suono in corso, rilanciato, riparte invece di fermarsi.
    public bool Restart { get; set; }
    public IReadOnlyCollection<Guid> Playing => [.. channels.Select(c => c.Sound).Distinct()];

    public event Action? PlayingChanged;
    public event Action<Output, string>? OutputFailed;

    /// Lancia il suono; se è già in corso lo ferma, o lo rilancia con Restart.
    public void Toggle(Guid id, string wavPath)
    {
        if (!Restart && Playing.Contains(id))
        {
            Stop(id);
            return;
        }
        if (!Overlap) Stop();
        else if (channels.Select(c => c.Turn).Distinct().Count() >= Most) Stop(channels[0].Turn);

        turn++;
        Start(id, Output.Headphones, HeadphonesId, wavPath);
        Start(id, Output.Friends, CableId, wavPath);
        PlayingChanged?.Invoke();
    }

    public void Stop() => Stop([.. channels]);
    public void Stop(Guid id) => Stop([.. channels.Where(c => c.Sound == id)]);
    void Stop(int oldest) => Stop([.. channels.Where(c => c.Turn == oldest)]);

    void Stop(Channel[] old)
    {
        if (old.Length == 0) return;
        // Tolti prima di chiudere: la fine di questi canali non deve più toccare gli altri.
        channels.RemoveAll(old.Contains);
        foreach (var channel in old) channel.Dispose();
        PlayingChanged?.Invoke();
    }

    public void Dispose() => Stop();

    void Start(Guid id, Output output, string? deviceId, string wavPath)
    {
        if (deviceId is null)
        {
            OutputFailed?.Invoke(output, "Nessun dispositivo scelto");
            return;
        }

        AudioFileReader? reader = null;
        IWavePlayer? device = null;
        try
        {
            reader = new AudioFileReader(wavPath) { Volume = VolumeOf(output) };
            device = open(deviceId);
            device.Init(reader);
            var channel = new Channel(id, turn, output, device, reader);
            device.PlaybackStopped += (_, e) => Ended(channel, e.Exception);
            device.Play();
            channels.Add(channel);
        }
        catch (Exception e)
        {
            device?.Dispose();
            reader?.Dispose();
            OutputFailed?.Invoke(output, e.Message);
        }
    }

    void Ended(Channel channel, Exception? error)
    {
        if (!channels.Remove(channel)) return;
        channel.Dispose();
        if (error is not null) OutputFailed?.Invoke(channel.Output, error.Message);
        if (!Playing.Contains(channel.Sound)) PlayingChanged?.Invoke();
    }

    void ApplyVolumes()
    {
        foreach (var channel in channels) channel.Reader.Volume = VolumeOf(channel.Output);
    }

    float VolumeOf(Output output) => output == Output.Headphones ? MyVolume : FriendsVolume;
}
