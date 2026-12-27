namespace OpenSoundboard.Tests;

public class NoiseFilterTests
{
    const int Tenth = NoiseFilter.Rate / 10;
    const int Settled = NoiseFilter.Rate; // RNNoise ci mette quasi un secondo a conoscere la stanza
    const int Long = 15 * NoiseFilter.Rate;

    /// I rumori sotto la voce: ventola, tasti secchi e tasti che rimbombano, in dB. I tasti sono picchi.
    public static TheoryData<double, double, double?, double?> Rooms => new()
    {
        { -26, -65, null, null }, // microfono alto, stanza silenziosa
        { -26, -40, -15, null },
        { -50, -59, null, null }, // microfono basso, com'è quello dell'utente
        { -50, -59, -30, null },
        { -50, -59, null, -30 },
        { -50, -65, -20, null }, // tasti molto più forti della voce
        { -50, -59, null, -20 },
        { -58, -70, -30, null },
    };

    static float[] Noise(double fan, double? keys, double? thumps, int seed, int length)
    {
        var noise = Voices.Hiss(fan, length);
        if (keys is { } peak) noise = Voices.Mix(noise, Voices.Keys(peak, seed, length));
        if (thumps is { } low) noise = Voices.Mix(noise, Voices.Thumps(low, seed, length));
        return noise;
    }

    /// Come fa l'utente: prima solo rumori, poi la voce senza scrivere.
    static (Calibration Best, double Kept, double Left) Calibrate(double level, double fan, double? keys, double? thumps)
    {
        var voice = Voices.At(Voices.Sample, level, Voices.Start);
        return Calibration.Find(Noise(fan, keys, thumps, seed: 7, Long), Voices.Mix(voice, Voices.Hiss(fan, voice.Length)))!.Value;
    }

    static readonly Calibration Usual = Calibrate(-26, -65, null, null).Best;

    [Theory, MemberData(nameof(Rooms))]
    public void Una_volta_calibrata_la_voce_passa_e_i_rumori_no(double level, double fan, double? keys, double? thumps)
    {
        var (calibration, kept, left) = Calibrate(level, fan, keys, thumps);
        Assert.InRange(kept, 0.9, 1);
        var few = keys is -20 ? 0.08 : 0.05; // con tasti 30 dB sopra la voce qualcuno passa: chiudere prima taglierebbe la voce
        Assert.InRange(left, 0, few);

        // Altre parole e altri tasti rispetto a quelli della calibrazione.
        var voice = Voices.At(Voices.Speech, level, Voices.Start);
        var clean = NoiseFilter.Clean(Voices.Mix(voice, Voices.Hiss(fan)), calibration);
        Assert.Equal(level, Voices.Db(clean.AsSpan(Voices.Start)), 2.0);

        var silent = NoiseFilter.Clean(Noise(fan, keys, thumps, seed: 11, Long), calibration).Skip(Settled).ToList();
        Assert.InRange(silent.Count(s => s != 0) / (double)silent.Count, 0, few);
    }

    /// RNNoise toglie gli acuti alle voci vere, e a quella finta di queste prove no: conta solo che passi l'originale.
    [Fact]
    public void La_voce_che_passa_è_quella_originale()
    {
        var heard = Voices.Mix(Voices.Speech, Voices.Hiss(-50));
        var passed = NoiseFilter.Clean(heard, Usual).Zip(heard).Where(s => s.First != 0).ToList();
        Assert.True(passed.Count > 2 * NoiseFilter.Rate);
        Assert.InRange(passed.Count(s => Math.Abs(s.First - s.Second) < 1e-6) / (double)passed.Count, 0.9, 1); // il resto sfuma
    }

    /// «Sono», «sito», «sinistra»: la S somiglia a un fruscio, ma deve arrivare.
    [Fact]
    public void La_S_iniziale_non_si_perde()
    {
        var clean = NoiseFilter.Clean(Voices.Mix(Voices.Speech, Voices.Hiss(-65)), Usual);
        var first = Array.FindIndex(Voices.Speech, s => Math.Abs(s) > 0.01);
        Assert.Equal(Voices.Db(Voices.Speech.AsSpan(first, Tenth)), Voices.Db(clean.AsSpan(first, Tenth)), 1.5);
    }

    static readonly int SpeechEnd = Array.FindLastIndex(Voices.Speech, s => Math.Abs(s) > 0.01);

    /// Successo con la voce vera dell'utente: un «eeeh» trascinato, parlando piano, spariva.
    [Fact]
    public void La_voce_che_gratta_a_fine_frase_non_si_perde()
    {
        float[] heard = [.. Voices.Speech.AsSpan(0, SpeechEnd), .. Voices.Creak(-32, NoiseFilter.Rate)];
        var clean = NoiseFilter.Clean(Voices.Mix(heard, Voices.Hiss(-65, heard.Length)), Usual);
        Assert.InRange(clean.Skip(SpeechEnd).Count(s => s != 0) / (double)NoiseFilter.Rate, 0.95, 1);
    }

    /// Restare aperti più facilmente non deve bastare ai tasti battuti subito dopo aver parlato.
    /// Un quarto passa solo nella stanza peggiore, dove la scrivania rimbomba.
    [Theory, MemberData(nameof(Rooms))]
    public void Finita_la_frase_i_tasti_non_tengono_aperto(double level, double fan, double? keys, double? thumps)
    {
        var voice = Voices.At(Voices.Speech, level, Voices.Start)[..SpeechEnd];
        float[] heard = [.. voice, .. new float[Long]];
        Noise(-120, keys, thumps, seed: 11, Long).CopyTo(heard, SpeechEnd);
        var clean = NoiseFilter.Clean(Voices.Mix(heard, Voices.Hiss(fan, heard.Length)), Calibrate(level, fan, keys, thumps).Best);
        var late = clean.AsSpan(SpeechEnd + 6 * Tenth).ToArray();
        Assert.InRange(late.Count(s => s != 0) / (double)late.Length, 0, thumps is -30 ? 0.25 : 0.08);
    }

    [Fact]
    public void Ripulisce_una_registrazione_di_qualsiasi_durata()
    {
        Assert.Equal(1000, NoiseFilter.Clean(new float[1000], Usual).Length);
        Assert.Empty(NoiseFilter.Clean([], Usual));
    }

    [Fact]
    public void Dice_quando_c_è_voce()
    {
        using var filter = new NoiseFilter(Usual);
        var heard = Voices.Mix(Voices.Speech, Voices.Hiss(-65)).Chunk(NoiseFilter.Frame).Select(filter.Process).ToList();
        Assert.DoesNotContain(true, heard[(Settled / NoiseFilter.Frame)..(Voices.Start / NoiseFilter.Frame)]);
        Assert.True(heard.Count(h => h) > 200);
    }

    /// Se quando toccava alla voce non ha parlato nessuno, meglio dirlo che regolarsi sul fruscio.
    [Fact]
    public void Senza_una_voce_non_si_calibra()
    {
        var noise = Noise(-59, -30, null, seed: 7, Long);
        Assert.Null(Calibration.Find(noise, Voices.Hiss(-59)));
        Assert.Null(Calibration.Find(noise, Noise(-59, -30, null, seed: 8, Long)));
        Assert.Null(Calibration.Find(noise, new float[Long]));
        Assert.Null(Calibration.Find(noise, []));
    }
}
