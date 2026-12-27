namespace OpenSoundboard.Tests;

public class VoiceCleanerTests
{
    const int Frame = NoiseFilter.Frame;

    /// Un motore finto: ripulire è dimezzare, tre pezzi dopo come quello vero.
    sealed class Engine
    {
        readonly Queue<float[]> late = new(Enumerable.Range(0, VoiceCleaner.Late).Select(_ => new float[Frame]));
        public bool Slow, Broken;
        public int Calls;

        public bool Process(float[] input, float[] output)
        {
            Calls++;
            if (Slow) Thread.Sleep(30);
            late.Enqueue([.. input]);
            var old = late.Dequeue();
            for (var i = 0; i < Frame; i++) output[i] = Broken ? float.NaN : old[i] / 2;
            return !Broken;
        }
    }

    /// Una voce che sale piano: ogni salto si vede.
    static float[] Voice(int frame) => [.. Enumerable.Range(frame * Frame, Frame).Select(i => 0.2f + i * 1e-7f)];

    static float[] Next(VoiceCleaner cleaner, int frame)
    {
        var samples = Voice(frame);
        cleaner.Process(samples);
        return samples;
    }

    static void AssertVoice(int frame, float share, float[] heard)
    {
        var expected = Voice(frame - VoiceCleaner.Late);
        for (var i = 0; i < Frame; i++) Assert.Equal(expected[i] * share, heard[i], 1e-5f);
    }

    [Fact]
    public void Passa_la_voce_ripulita_finché_il_motore_tiene_il_passo()
    {
        var cleaner = new VoiceCleaner(new Engine().Process, live: true);
        for (var i = 0; i < 50; i++)
        {
            var heard = Next(cleaner, i);
            if (i >= VoiceCleaner.Late) AssertVoice(i, 0.5f, heard);
        }
        Assert.False(cleaner.Resting);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Se_il_motore_resta_indietro_o_sbaglia_passa_la_voce_originale_e_poi_ci_riprova(bool slow)
    {
        var engine = new Engine();
        var cleaner = new VoiceCleaner(engine.Process, live: true);
        var i = 0;
        for (; i < 10; i++) Next(cleaner, i);

        (engine.Slow, engine.Broken) = (slow, !slow);
        for (var tries = 0; !cleaner.Resting; tries++)
        {
            Assert.InRange(tries, 0, 2); // non può accumulare ritardo: la fila verso gli amici si svuoterebbe
            Assert.All(Next(cleaner, i++), s => Assert.True(float.IsFinite(s)));
        }
        (engine.Slow, engine.Broken) = (false, false);

        var calls = engine.Calls;
        for (var n = 0; n < 500; n++, i++) AssertVoice(i, 1, Next(cleaner, i));
        Assert.Equal(calls, engine.Calls); // riposa davvero: il processore serve al gioco

        for (var n = 0; n < 1000; n++) Next(cleaner, i++);
        Assert.False(cleaner.Resting);
        AssertVoice(i, 0.5f, Next(cleaner, i));
    }

    /// Le due voci sono allineate: il passaggio dura 10 ms e non fa scatti.
    [Fact]
    public void Il_passaggio_non_si_sente()
    {
        var engine = new Engine();
        var cleaner = new VoiceCleaner(engine.Process, live: true);
        var heard = new List<float>();
        for (var i = 0; i < 1300; i++)
        {
            engine.Slow = i is >= 20 and < 25;
            heard.AddRange(Next(cleaner, i));
        }
        var steps = heard.Skip(VoiceCleaner.Late * Frame + 1).Zip(heard.Skip(VoiceCleaner.Late * Frame), (after, before) => Math.Abs(after - before));
        Assert.InRange(steps.Max(), 0, 0.001f);
    }

    [Fact]
    public void Su_una_registrazione_non_ha_fretta()
    {
        var engine = new Engine { Slow = true };
        var cleaner = new VoiceCleaner(engine.Process, live: false);
        for (var i = 0; i < 10; i++) Next(cleaner, i);
        Assert.False(cleaner.Resting);
    }

    // Da qui il motore vero

    [Fact]
    public void Il_motore_vero_toglie_i_tasti_e_lascia_la_voce()
    {
        var keys = Voices.Keys(-10); // forti: sotto quelli deboli c'è poco da togliere
        var noisy = Voices.Mix(Voices.Speech, keys);
        var clean = Clean(noisy);
        var only = Clean(keys);
        Assert.InRange(Voices.Db(keys.AsSpan(Voices.Start)) - Voices.Db(only.AsSpan(Voices.Start)), 8, 13); // al massimo 12 dB
        Assert.InRange(Error(noisy, Voices.Speech) - Error(clean, Voices.Speech), 4, 30);
    }

    /// Sotto un certo livello il motore crede che sia silenzio: gli serve il volume trovato calibrando.
    [Fact]
    public void Con_un_microfono_basso_la_voce_resta_intera()
    {
        var low = Voices.Mix(Voices.Speech, Voices.Hiss(-50)).Select(s => s / 30).ToArray();
        Assert.InRange(Voices.Db(low.AsSpan(Voices.Start)) - Voices.Db(Clean(low, gain: 30).AsSpan(Voices.Start)), -1, 1);
    }

    /// Un microfono col muto fisico manda zeri esatti, anche per minuti.
    [Fact]
    public void Dopo_due_minuti_di_silenzio_assoluto_funziona_ancora()
    {
        using var engine = new DeepFilter(1);
        var (silence, output) = (new float[Frame], new float[Frame]);
        for (var i = 0; i < 12_000; i++) Assert.True(engine.Process(silence, output));

        var energy = 0.0;
        foreach (var frame in Voices.Speech.AsSpan(Voices.Start, 2 * NoiseFilter.Rate).ToArray().Chunk(Frame))
        {
            Assert.True(engine.Process(frame, output));
            energy += output.Sum(s => s * s);
        }
        Assert.InRange(energy, 1, double.MaxValue);
    }

    static float[] Clean(float[] recording, float gain = 1)
    {
        using var engine = new DeepFilter(gain);
        var cleaner = new VoiceCleaner(engine.Process, live: false);
        float[] padded = [.. recording, .. new float[VoiceCleaner.Late * Frame]];
        return [.. padded.Chunk(Frame).SelectMany(frame => { cleaner.Process(frame); return frame; }).Skip(VoiceCleaner.Late * Frame)];
    }

    /// Quanto è lontano dalla voce pulita, in dB.
    static double Error(float[] heard, float[] voice) => Voices.Db(heard.Zip(voice, (a, b) => a - b).ToArray().AsSpan(Voices.Start));
}
