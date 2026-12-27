namespace Soundboard.Tests;

public class NoiseFilterTests
{
    const int Tenth = NoiseFilter.Rate / 10;
    const int Settled = NoiseFilter.Rate; // RNNoise ci mette quasi un secondo a conoscere la stanza

    /// Il rumore di una stanza silenziosa.
    static float[] Quiet => Voices.Hiss(-65);

    [Fact]
    public void La_voce_passa_allo_stesso_volume()
    {
        var clean = NoiseFilter.Clean(Voices.Mix(Voices.Speech, Quiet));
        Assert.Equal(Voices.Db(Voices.Speech.AsSpan(Voices.Start)), Voices.Db(clean.AsSpan(Voices.Start)), 1.0);
    }

    /// «Sono», «sito», «sinistra»: la S somiglia a un fruscio, ma deve arrivare.
    [Fact]
    public void La_S_iniziale_non_si_perde()
    {
        var clean = NoiseFilter.Clean(Voices.Mix(Voices.Speech, Quiet));
        var first = Array.FindIndex(Voices.Speech, s => Math.Abs(s) > 0.01);
        Assert.Equal(Voices.Db(Voices.Speech.AsSpan(first, Tenth)), Voices.Db(clean.AsSpan(first + NoiseFilter.Frame, Tenth)), 1.5);
    }

    /// La voce è a -26 dB: sotto i -50 non si sente quasi più niente.
    [Theory]
    [InlineData(-65, null)] // solo il fruscio della stanza
    [InlineData(-40, null)] // una ventola
    [InlineData(-65, -20)]  // tasti
    [InlineData(-75, -15)]  // tasti forti, in una stanza silenziosissima
    [InlineData(-65, -10)]  // tasti forti quanto la voce
    [InlineData(-40, -10)]  // tutto insieme
    public void Fondo_e_tasti_spariscono(int hiss, int? keys)
    {
        var noise = Voices.Hiss(hiss);
        if (keys is { } peak) noise = Voices.Mix(noise, Voices.Keys(peak));
        var levels = NoiseFilter.Clean(noise).Skip(Settled).Chunk(NoiseFilter.Frame).Select(f => Voices.Db(f)).Order().ToList();
        Assert.InRange(levels[levels.Count * 99 / 100], double.NegativeInfinity, -50);
    }

    [Fact]
    public void Ripulisce_una_registrazione_di_qualsiasi_durata()
    {
        Assert.Equal(1000, NoiseFilter.Clean(new float[1000]).Length);
        Assert.Empty(NoiseFilter.Clean([]));
    }

    [Fact]
    public void Dice_quando_c_è_voce()
    {
        using var filter = new NoiseFilter();
        var heard = Voices.Mix(Voices.Speech, Quiet).Chunk(NoiseFilter.Frame).Select(filter.Process).ToList();
        Assert.DoesNotContain(true, heard[(Settled / NoiseFilter.Frame)..(Voices.Start / NoiseFilter.Frame)]);
        Assert.True(heard.Count(h => h) > 200);
    }
}
