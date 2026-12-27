using System.IO;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace OpenSoundboard.Tests;

public sealed class AudioImportTests : IDisposable
{
    readonly string root = Directory.CreateTempSubdirectory("open-soundboard-test-").FullName;
    readonly string library;
    readonly AudioImport import;

    public AudioImportTests()
    {
        library = Path.Combine(root, "Open Soundboard");
        import = new AudioImport(library);
    }

    public void Dispose() => Directory.Delete(root, recursive: true);

    static ISampleProvider Tone(double seconds, double gain = 0.5, int rate = 48000, int channels = 2) =>
        new SignalGenerator(rate, channels) { Gain = gain, Frequency = 1000 }.Take(TimeSpan.FromSeconds(seconds));

    string WriteWav(string name, ISampleProvider audio)
    {
        var path = Path.Combine(root, name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        WaveFileWriter.CreateWaveFile16(path, audio);
        return path;
    }

    static float[] ReadAll(string path)
    {
        using var reader = new AudioFileReader(path);
        var samples = new float[reader.Length / sizeof(float)];
        return samples[..reader.Read(samples.AsSpan())];
    }

    static double Rms(float[] samples) => Math.Sqrt(samples.Average(s => (double)s * s));

    /// Campioni scritti a mano.
    sealed class Samples(params float[] all) : ISampleProvider
    {
        int position;
        public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(48000, 2);

        public int Read(Span<float> buffer)
        {
            var count = Math.Min(buffer.Length, all.Length - position);
            all.AsSpan(position, count).CopyTo(buffer);
            position += count;
            return count;
        }
    }

    [Theory]
    [InlineData("a.mp3", true)]
    [InlineData("a.WAV", true)]
    [InlineData("a.m4a", true)]
    [InlineData("video.Mp4", true)]
    [InlineData("a.ogg", false)]
    [InlineData("mp3", false)]
    public void Formati_accettati(string path, bool supported) => Assert.Equal(supported, AudioImport.IsSupported(path));

    [Fact]
    public void Volume_portato_a_meno_20() =>
        Assert.Equal(0.2828f, AudioImport.Gain(Tone(1)), 0.001f); // RMS 0,35355 -> 0,1

    [Fact]
    public void Il_picco_non_supera_meno_1()
    {
        var spike = new float[10000];
        spike[5000] = 0.5f;
        Assert.Equal(1.7825f, AudioImport.Gain(new Samples(spike)), 0.001f); // l'RMS chiederebbe 20, il picco lo ferma a 0,8913
    }

    [Fact]
    public void File_muto_non_esplode()
    {
        Assert.Equal(1f, AudioImport.Gain(new Samples(new float[10000])));
        Assert.Equal(1f, AudioImport.Gain(new Samples([.. Enumerable.Repeat(1f / 32768, 10000)]))); // solo fruscio
        Assert.Equal(1f, AudioImport.Gain(new Samples()));
    }

    [Fact]
    public void Mono_44100_diventa_stereo_48000_tagliato()
    {
        var item = import.Add(WriteWav("mono.wav", Tone(2, rate: 44100, channels: 1)));
        item.StartSeconds = 0.5;
        item.EndSeconds = 1.5;
        import.Render(item);

        using (var reader = new WaveFileReader(import.ReadyPath(item)))
        {
            Assert.Equal((48000, 2, 16), (reader.WaveFormat.SampleRate, reader.WaveFormat.Channels, reader.WaveFormat.BitsPerSample));
            Assert.Equal(1.0, reader.TotalTime.TotalSeconds, 0.02);
        }
        var samples = ReadAll(import.ReadyPath(item));
        Assert.All(Enumerable.Range(0, samples.Length / 2), i => Assert.Equal(samples[2 * i], samples[2 * i + 1]));
        Assert.Equal(0.1, Rms(samples), 0.005);
    }

    [Fact]
    public void Prende_proprio_il_pezzo_scelto()
    {
        // 1 s muto, 1 s di suono, 1 s muto: scegliendo il secondo centrale deve esserci solo suono
        var item = import.Add(WriteWav("tre.wav",
            new ConcatenatingSampleProvider([Tone(1, gain: 0), Tone(1), Tone(1, gain: 0)])));
        item.StartSeconds = 1;
        item.EndSeconds = 2;
        import.Render(item);

        var samples = ReadAll(import.ReadyPath(item));
        Assert.Equal(96000, samples.Length, 2000d);
        Assert.Equal(0.1, Rms(samples[..9600]), 0.01);
        Assert.Equal(0.1, Rms(samples[^9600..]), 0.01);
    }

    [Fact]
    public void Un_suono_nuovo_e_intero_e_pronto()
    {
        var source = WriteWav("Risata.wav", Tone(1.5));
        var item = import.Add(source);

        Assert.Equal("Risata", item.Name);
        Assert.Equal((0, 1.5), (item.StartSeconds, item.EndSeconds));
        Assert.Null(item.Hotkey);
        Assert.Equal(1.5, AudioImport.Duration(import.ReadyPath(item)).TotalSeconds, 0.01);
        Assert.Equal(File.ReadAllBytes(source), File.ReadAllBytes(import.OriginalPath(item)));
    }

    [Fact]
    public void Un_file_lungo_aspetta_il_taglio()
    {
        var item = import.Add(WriteWav("canzone.wav", Tone(11)));
        Assert.Equal(11, item.EndSeconds, 0.01);
        Assert.False(File.Exists(import.ReadyPath(item)));
    }

    [Fact]
    public void Stesso_nome_due_suoni()
    {
        var a = import.Add(WriteWav("a/x.wav", Tone(1)));
        var b = import.Add(WriteWav("b/x.wav", Tone(2)));

        Assert.NotEqual(a.Id, b.Id);
        Assert.Equal(1, AudioImport.Duration(import.ReadyPath(a)).TotalSeconds, 0.01);
        Assert.Equal(2, AudioImport.Duration(import.ReadyPath(b)).TotalSeconds, 0.01);
    }

    [Theory]
    [InlineData("x.mp3", "non è un mp3")]
    [InlineData("x.wav", "non è un wav")]
    [InlineData("x.mp4", "")]
    public void File_rovinato_non_lascia_resti(string name, string content)
    {
        var path = Path.Combine(root, name);
        File.WriteAllText(path, content);

        Assert.ThrowsAny<Exception>(() => import.Add(path));
        Assert.Empty(Directory.GetFiles(library));
        Assert.True(File.Exists(path));
    }

    [Fact]
    public void File_senza_audio_rifiutato()
    {
        var path = WriteWav("vuoto.wav", new Samples());
        Assert.ThrowsAny<Exception>(() => import.Add(path));
        Assert.Empty(Directory.GetFiles(library));
    }

    [Fact]
    public void Taglio_vuoto_rifiutato()
    {
        var item = import.Add(WriteWav("x.wav", Tone(1)));
        item.StartSeconds = item.EndSeconds = 0.5;
        Assert.Throws<ArgumentException>(() => import.Render(item));
    }

    [Fact]
    public void Se_il_nuovo_taglio_non_riesce_resta_il_vecchio()
    {
        var item = import.Add(WriteWav("x.wav", Tone(1)));
        var before = File.ReadAllBytes(import.ReadyPath(item));
        File.WriteAllText(import.OriginalPath(item), "rovinato");

        Assert.ThrowsAny<Exception>(() => import.Render(item));
        Assert.Equal(before, File.ReadAllBytes(import.ReadyPath(item)));
        Assert.Equal(2, Directory.GetFiles(library).Length);
    }

    [Fact]
    public void Eliminare_non_tocca_l_originale()
    {
        var source = WriteWav("x.wav", Tone(1));
        File.SetAttributes(source, FileAttributes.ReadOnly); // anche un file di sola lettura si deve poter togliere
        var item = import.Add(source);
        import.Delete(item);

        Assert.Empty(Directory.GetFiles(library));
        Assert.True(File.Exists(source));
        File.SetAttributes(source, FileAttributes.Normal);
    }

    [Fact]
    public void Forma_d_onda_segue_il_suono()
    {
        var path = WriteWav("mezzo.wav", new ConcatenatingSampleProvider([Tone(1, gain: 0), Tone(1)]));
        var peaks = AudioImport.Peaks(path, 10);

        Assert.Equal(10, peaks.Length);
        Assert.All(peaks[..5], p => Assert.Equal(0f, p, 0.01f));
        Assert.All(peaks[5..], p => Assert.Equal(0.5f, p, 0.01f));
    }

    [Fact]
    public void Chiudendo_il_taglio_la_lettura_si_interrompe()
    {
        var path = WriteWav("x.wav", Tone(1));
        Assert.All(AudioImport.Peaks(path, 10, new CancellationToken(canceled: true)), p => Assert.Equal(0f, p));
        File.Delete(path); // e il file è di nuovo libero
    }

    [Fact]
    public void Legge_anche_l_audio_compresso()
    {
        // Un M4A vero, scritto con il codificatore di Windows.
        var path = Path.Combine(root, "voce.m4a");
        MediaFoundationEncoder.EncodeToAac(Tone(2, rate: 44100).ToWaveProvider16(), path);

        var item = import.Add(path);

        Assert.Equal(2, item.EndSeconds, 0.1);
        Assert.Equal(0.1, Rms(ReadAll(import.ReadyPath(item))), 0.01);
    }
}
