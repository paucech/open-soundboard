using System.IO;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace OpenSoundboard;

/// Per ogni suono tiene due file: la copia dell'originale e il WAV pronto, già tagliato e a volume uniforme.
public class AudioImport(string folder)
{
    /// Oltre questa durata il WAV pronto non si prepara subito: prima si sceglie il taglio.
    public const double LongSoundSeconds = 10;

    const int SampleRate = 48000;
    const float TargetRms = 0.1f;      // -20 dBFS
    const float MaxPeak = 0.8913f;     // -1 dBFS
    const float SilentPeak = 0.001f;   // -60 dBFS: più piano di così è fruscio, amplificarlo dà solo rumore

    static readonly string[] Extensions = [".mp3", ".wav", ".m4a", ".mp4"];

    public static bool IsSupported(string path) =>
        Extensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);

    public static TimeSpan Duration(string path)
    {
        using var reader = new AudioFileReader(path);
        return reader.TotalTime;
    }

    public string ReadyPath(SoundItem item) => Path.Combine(folder, $"{item.Id}.wav");
    public string OriginalPath(SoundItem item) => Path.Combine(folder, item.OriginalFile);

    public SoundItem Add(string sourcePath)
    {
        Directory.CreateDirectory(folder);
        var item = new SoundItem { Name = Path.GetFileNameWithoutExtension(sourcePath) };
        item.OriginalFile = $"{item.Id}-originale{Path.GetExtension(sourcePath)}";
        try
        {
            File.Copy(sourcePath, OriginalPath(item));
            File.SetAttributes(OriginalPath(item), FileAttributes.Normal); // la copia si deve poter eliminare
            item.EndSeconds = Duration(OriginalPath(item)).TotalSeconds;
            if (item.EndSeconds <= LongSoundSeconds) Render(item);
            return item;
        }
        catch
        {
            Delete(item);
            throw;
        }
    }

    public void Render(SoundItem item) =>
        RenderTo(OriginalPath(item), item.StartSeconds, item.EndSeconds, ReadyPath(item));

    public void Delete(SoundItem item)
    {
        File.Delete(ReadyPath(item));
        File.Delete(OriginalPath(item));
    }

    public static void RenderTo(string source, double start, double end, string destination)
    {
        if (end <= start) throw new ArgumentException("Il pezzo scelto è vuoto.");

        // shortcut: il file si legge due volte, per misurare e per scrivere (1,5 s verso la fine di una canzone).
        // Se pesa, misurare mentre si scrive un file intermedio.
        float gain;
        using (var reader = new AudioFileReader(source)) gain = Gain(Cut(reader, start, end));

        var temp = destination + ".tmp";
        try
        {
            using (var reader = new AudioFileReader(source) { Volume = gain })
                WaveFileWriter.CreateWaveFile16(temp, Cut(reader, start, end));
            File.Move(temp, destination, overwrite: true);
        }
        finally
        {
            File.Delete(temp);
        }
    }

    static ISampleProvider Cut(AudioFileReader reader, double start, double end)
    {
        var cut = new OffsetSampleProvider(reader) { SkipOver = TimeSpan.FromSeconds(start) };
        // Fino alla fine si legge tutto quello che c'è: la durata dichiarata da un MP3 può essere imprecisa.
        if (end < reader.TotalTime.TotalSeconds) cut.Take = TimeSpan.FromSeconds(end - start);
        return new WdlResamplingSampleProvider(new MultiplexingSampleProvider([cut], 2), SampleRate);
    }

    /// Di quanto alzare o abbassare per avere lo stesso volume medio di tutti gli altri suoni.
    public static float Gain(ISampleProvider source)
    {
        var buffer = new float[SampleRate];
        double squares = 0;
        long count = 0;
        var peak = 0f;
        int read;
        while ((read = source.Read(buffer.AsSpan())) > 0)
        {
            foreach (var sample in buffer.AsSpan(0, read))
            {
                squares += (double)sample * sample;
                peak = Math.Max(peak, Math.Abs(sample));
            }
            count += read;
        }
        return peak < SilentPeak ? 1 : (float)Math.Min(TargetRms / Math.Sqrt(squares / count), MaxPeak / peak);
    }

    /// Il picco di ogni fetta del file, da 0 a 1, per disegnare la forma d'onda.
    public static float[] Peaks(string path, int buckets, CancellationToken cancel = default)
    {
        using var reader = new AudioFileReader(path);
        var total = Math.Max(1, reader.Length / sizeof(float));
        var peaks = new float[buckets];
        var buffer = new float[SampleRate];
        long position = 0;
        int read;
        while (!cancel.IsCancellationRequested && (read = reader.Read(buffer.AsSpan())) > 0)
            foreach (var sample in buffer.AsSpan(0, read))
            {
                var bucket = (int)Math.Min(buckets - 1, position++ * buckets / total);
                peaks[bucket] = Math.Max(peaks[bucket], Math.Min(1, Math.Abs(sample)));
            }
        return peaks;
    }
}
