using System.Globalization;
using System.IO;
using System.Speech.AudioFormat;
using System.Speech.Synthesis;
using NAudio.Dsp;

namespace OpenSoundboard.Tests;

/// Voce e rumori finti a 48 kHz, a livelli da microfono.
static class Voices
{
    const int Rate = NoiseFilter.Rate;

    /// Prima della frase ci sono due secondi di silenzio.
    public const int Start = 2 * Rate;

    static readonly Lazy<float[]> speech = new(() => Synthesize("Sono sul sito B, ne ho visti due in fondo al corridoio. Aspettate che lancio il fumo e poi entriamo."));
    public static float[] Speech => speech.Value;

    /// Quello che si dice per calibrare: altre parole.
    static readonly Lazy<float[]> sample = new(() => Synthesize("Sinistra, sinistra! Subito dopo, fermi. Che schifo, sei scarso. Zitto, sento i passi, forse è dietro di noi."));
    public static float[] Sample => sample.Value;

    static float[] Synthesize(string text)
    {
        var pcm = new MemoryStream();
        using (var synthesizer = new SpeechSynthesizer())
        {
            synthesizer.SelectVoice(synthesizer.GetInstalledVoices(new CultureInfo("it-IT"))[0].VoiceInfo.Name);
            synthesizer.SetOutputToAudioStream(pcm, new SpeechAudioFormatInfo(Rate, AudioBitsPerSample.Sixteen, AudioChannel.Mono));
            synthesizer.Speak(text);
        }
        var bytes = pcm.ToArray();
        var samples = new float[(Start + bytes.Length / 2) / NoiseFilter.Frame * NoiseFilter.Frame];
        for (var i = Start; i < samples.Length; i++) samples[i] = BitConverter.ToInt16(bytes, 2 * (i - Start)) / 32768f;
        return ToLevel(samples, -26, Rms(samples.AsSpan(Start)));
    }

    /// Rumore continuo: a -65 dB è il fruscio di una stanza silenziosa, a -40 una ventola.
    public static float[] Hiss(double db, int length = 0)
    {
        var random = new Random(1);
        var samples = new float[length > 0 ? length : Speech.Length];
        var low = 0.0;
        for (var i = 0; i < samples.Length; i++) samples[i] = (float)(low = low * 0.95 + random.NextDouble() * 2 - 1);
        return ToLevel(samples, db, Rms(samples));
    }

    /// Una tastiera meccanica: pressione e rilascio, con schiocco, tonfo della scrivania e plastica che risuona.
    public static float[] Keys(double peakDb, int seed = 2, int length = 0)
    {
        var random = new Random(seed);
        var samples = new float[length > 0 ? length : Speech.Length];
        for (var at = Rate / 5; at < samples.Length - Rate / 4; at += random.Next(Rate / 10, Rate / 4))
        {
            Hit(at, 1);
            Hit(at + random.Next(Rate / 15, Rate / 9), 0.5);
        }
        return ToLevel(samples, peakDb, samples.Max(Math.Abs));

        void Hit(int at, double strength)
        {
            double desk = 160 + 120 * random.NextDouble(), plastic = 2200 + 2600 * random.NextDouble();
            for (var i = 0; i < Rate / 15; i++)
            {
                var t = (double)i / Rate;
                samples[at + i] += (float)(strength * ((random.NextDouble() * 2 - 1) * Math.Exp(-t / 0.003)
                    + 0.25 * Math.Sin(2 * Math.PI * desk * t) * Math.Exp(-t / 0.02)
                    + 0.4 * Math.Sin(2 * Math.PI * plastic * t) * Math.Exp(-t / 0.005)));
            }
        }
    }

    /// Tasti che fanno rimbombare la scrivania su cui sta il microfono.
    public static float[] Thumps(double peakDb, int seed = 3, int length = 0)
    {
        var random = new Random(seed);
        var samples = new float[length > 0 ? length : Speech.Length];
        for (var at = Rate / 5; at < samples.Length - Rate / 4; at += random.Next(Rate / 10, Rate / 4))
        {
            double desk = 90 + 120 * random.NextDouble(), plastic = 1500 + 2600 * random.NextDouble();
            for (var i = 0; i < Rate / 5; i++)
            {
                var t = (double)i / Rate;
                samples[at + i] += (float)(0.6 * (random.NextDouble() * 2 - 1) * Math.Exp(-t / 0.004)
                    + Math.Sin(2 * Math.PI * desk * t) * Math.Exp(-t / 0.045)
                    + 0.4 * Math.Sin(2 * Math.PI * plastic * t) * Math.Exp(-t / 0.008));
            }
        }
        return ToLevel(samples, peakDb, samples.Max(Math.Abs));
    }

    /// La voce che «gratta» a fine frase, quando ci si trascina: un colpetto ogni 30 ms invece di una nota.
    public static float[] Creak(double db, int length)
    {
        var random = new Random(3);
        var samples = new float[length];
        for (var at = 0; at < length; at += random.Next(Rate * 27 / 1000, Rate * 33 / 1000)) samples[at] = 1;
        BiQuadFilter[] mouth = [BiQuadFilter.BandPassFilterConstantPeakGain(Rate, 500, 7), BiQuadFilter.BandPassFilterConstantPeakGain(Rate, 1700, 12), BiQuadFilter.BandPassFilterConstantPeakGain(Rate, 2500, 14)];
        for (var i = 0; i < length; i++) samples[i] = mouth[0].Transform(samples[i]) + 0.5f * mouth[1].Transform(samples[i]) + 0.3f * mouth[2].Transform(samples[i]);
        return ToLevel(samples, db, Rms(samples));
    }

    public static float[] Mix(params float[][] parts)
    {
        var mix = new float[parts[0].Length];
        foreach (var part in parts)
            for (var i = 0; i < mix.Length; i++) mix[i] += part[i];
        return mix;
    }

    public static double Db(ReadOnlySpan<float> samples) => 20 * Math.Log10(Math.Max(1e-7, Rms(samples)));

    static double Rms(ReadOnlySpan<float> samples)
    {
        var squares = 0.0;
        foreach (var sample in samples) squares += (double)sample * sample;
        return Math.Sqrt(squares / samples.Length);
    }

    /// Lo stesso suono a un altro volume medio, misurato da un certo punto in poi.
    public static float[] At(float[] samples, double db, int from = 0) => ToLevel(samples, db, Rms(samples.AsSpan(from)));

    static float[] ToLevel(float[] samples, double db, double now)
    {
        var gain = (float)(Math.Pow(10, db / 20) / now);
        return Array.ConvertAll(samples, s => s * gain);
    }
}
