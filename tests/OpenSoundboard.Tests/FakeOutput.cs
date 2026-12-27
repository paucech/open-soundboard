using NAudio.Wave;

namespace OpenSoundboard.Tests;

/// Al posto di una scheda audio vera: come WasapiPlayer, Dispose ferma e la fine arriva con PlaybackStopped.
sealed class FakeOutput : IWavePlayer
{
    public IWaveProvider? Source { get; private set; }
    public PlaybackState PlaybackState { get; private set; }
    public float Volume { get; set; } = 1;
    public WaveFormat OutputWaveFormat => Source!.WaveFormat;
    public event EventHandler<StoppedEventArgs>? PlaybackStopped;

    public void Init(IWaveProvider waveProvider) => Source = waveProvider;
    public void Play() => PlaybackState = PlaybackState.Playing;
    public void Pause() => PlaybackState = PlaybackState.Paused;
    public void Stop() => PlaybackState = PlaybackState.Stopped;
    public void Dispose() => Stop();

    public void Finish(Exception? error = null)
    {
        PlaybackState = PlaybackState.Stopped;
        PlaybackStopped?.Invoke(this, new StoppedEventArgs(error));
    }

    /// Tutto quello che andrebbe alla scheda audio.
    public float[] ReadAll()
    {
        var samples = new List<float>();
        var bytes = new byte[4800 * 4];
        int read;
        while ((read = Source!.Read(bytes.AsSpan())) > 0)
            for (var i = 0; i < read; i += 4) samples.Add(BitConverter.ToSingle(bytes, i));
        return [.. samples];
    }

    /// Legge un pezzo di quello che andrebbe alla scheda audio e ne restituisce il picco.
    public float ReadPeak()
    {
        var bytes = new byte[4800 * 4];
        var read = Source!.Read(bytes.AsSpan());
        var peak = 0f;
        for (var i = 0; i < read; i += 4) peak = Math.Max(peak, Math.Abs(BitConverter.ToSingle(bytes, i)));
        return peak;
    }
}
