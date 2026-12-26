using NAudio.Wave;

namespace Soundboard;

public enum Output { Headphones, Friends }

/// Riproduce un suono alla volta su due uscite indipendenti: se una manca, l'altra funziona lo stesso.
public sealed class Player(Func<string, IWavePlayer> open) : IDisposable
{
    sealed record Channel(Output Output, IWavePlayer Device, AudioFileReader Reader) : IDisposable
    {
        public void Dispose()
        {
            Device.Dispose();
            Reader.Dispose();
        }
    }

    readonly List<Channel> channels = [];

    public string? HeadphonesId { get; set; }
    public string? CableId { get; set; }
    public float MyVolume { get; set { field = value; ApplyVolumes(); } } = 0.5f;
    public float FriendsVolume { get; set { field = value; ApplyVolumes(); } } = 0.5f;
    public Guid? PlayingId { get; private set; }

    public event Action? PlayingChanged;
    public event Action<Output, string>? OutputFailed;

    /// Lancia il suono al posto di quello in corso; se è già lui in corso, lo ferma.
    public void Toggle(Guid id, string wavPath)
    {
        var wasPlaying = PlayingId == id;
        Stop();
        if (wasPlaying) return;

        Start(Output.Headphones, HeadphonesId, wavPath);
        Start(Output.Friends, CableId, wavPath);
        if (channels.Count > 0) SetPlaying(id);
    }

    public void Stop()
    {
        // Svuotata prima di chiudere: la fine di questi canali non deve più toccare il suono successivo.
        var old = channels.ToArray();
        channels.Clear();
        foreach (var channel in old) channel.Dispose();
        SetPlaying(null);
    }

    public void Dispose() => Stop();

    void Start(Output output, string? deviceId, string wavPath)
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
            var channel = new Channel(output, device, reader);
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
        if (channels.Count == 0) SetPlaying(null);
    }

    void SetPlaying(Guid? id)
    {
        if (PlayingId == id) return;
        PlayingId = id;
        PlayingChanged?.Invoke();
    }

    void ApplyVolumes()
    {
        foreach (var channel in channels) channel.Reader.Volume = VolumeOf(channel.Output);
    }

    float VolumeOf(Output output) => output == Output.Headphones ? MyVolume : FriendsVolume;
}
