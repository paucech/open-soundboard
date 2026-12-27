using System.Globalization;
using System.IO;
using System.Speech.AudioFormat;
using System.Speech.Synthesis;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace OpenSoundboard;

/// Dice in cuffia il nome del gruppo. Gli amici non possono sentirlo: qui l'uscita verso di loro non c'è.
public sealed class GroupVoice(Func<string, IWavePlayer> open) : IDisposable
{
    readonly Player player = new(open);
    readonly string wav = Path.Combine(Path.GetTempPath(), "open-soundboard-gruppo.wav");
    readonly Task<SpeechSynthesizer?> italian = Task.Run(FindItalianVoice); // ci mette un po': meglio prima che serva

    public string? HeadphonesId { get => player.HeadphonesId; set => player.HeadphonesId = value; }
    public float Volume { get; set; } = 0.5f;

    public void Say(string name)
    {
        player.Stop(); // libera anche il file
        if (HeadphonesId is null) return;

        if (!Speak(name))
            WaveFileWriter.CreateWaveFile16(wav, new SignalGenerator(48000, 2) { Gain = 0.3, Frequency = 880 }.Take(TimeSpan.FromSeconds(0.15)));
        using (var reader = new AudioFileReader(wav)) player.MyVolume = Volume * AudioImport.Gain(reader);
        player.Toggle(Guid.NewGuid(), wav);
    }

    public void Dispose()
    {
        player.Dispose();
        italian.Result?.Dispose();
    }

    /// Falso se manca la voce o se il nome non si pronuncia, come "...".
    bool Speak(string name)
    {
        if (italian.Result is not { } voice) return false;
        try
        {
            voice.SetOutputToWaveFile(wav, new SpeechAudioFormatInfo(48000, AudioBitsPerSample.Sixteen, AudioChannel.Stereo));
            voice.Speak(name);
        }
        catch (Exception)
        {
            return false;
        }
        finally
        {
            voice.SetOutputToNull(); // chiude il file
        }
        return AudioImport.Peaks(wav, 1)[0] > 0.01;
    }

    static SpeechSynthesizer? FindItalianVoice()
    {
        try
        {
            var voice = new SpeechSynthesizer();
            var found = voice.GetInstalledVoices(new CultureInfo("it-IT")).FirstOrDefault(v => v.Enabled);
            if (found is null) return null;
            voice.SelectVoice(found.VoiceInfo.Name);
            return voice;
        }
        catch (Exception)
        {
            return null; // senza voce resta il segnale
        }
    }
}
