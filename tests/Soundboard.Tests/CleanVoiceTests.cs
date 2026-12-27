namespace Soundboard.Tests;

public class CleanVoiceTests
{
    /// Il microfono scrive a pezzi mentre il cavo legge col suo orologio, e il programma non può metterli d'accordo.
    [Theory]
    [InlineData(480, 1)]
    [InlineData(441, 1)]
    [InlineData(1000, 1)]
    [InlineData(480, 1.01)]
    [InlineData(480, 0.99)]
    public void Il_ritardo_resta_piccolo_e_la_voce_intera(int chunk, double speed)
    {
        // Quattro frasi di fila: con l'1% di differenza, senza rimedio si accumulerebbe un terzo di secondo.
        var noisy = Voices.Mix(Voices.Speech, Voices.Hiss(-65));
        var loudest = Enumerable.Range(1, noisy.Length / 4800 - 1).MaxBy(i => Voices.Db(noisy.AsSpan(i * 4800, 4800)));
        float[] spoken = [.. noisy, .. noisy, .. noisy, .. noisy[..((loudest + 1) * 4800)]]; // finisce mentre si parla

        using var voice = new CleanVoice();
        var heard = new List<float>();
        var due = 0.0;
        foreach (var piece in spoken.Chunk(chunk))
        {
            voice.Write(piece);
            due += piece.Length / speed;
            heard.AddRange(Read(voice, (int)due));
            due -= (int)due;
        }

        var late = Array.FindLastIndex(Read(voice, NoiseFilter.Rate), s => s != 0);
        Assert.InRange(late, 0, NoiseFilter.Rate / 10);
        Assert.Equal(Voices.Db(spoken), Voices.Db(heard.ToArray()), 1.0);
        Assert.Equal(spoken.Length, voice.Received);
    }

    [Fact]
    public void Senza_microfono_l_uscita_resta_aperta_e_muta()
    {
        using var voice = new CleanVoice();
        Assert.DoesNotContain(Read(voice, 4800), s => s != 0);
    }

    [Fact]
    public void Un_pezzo_arrivato_dopo_la_chiusura_non_fa_crollare_il_programma()
    {
        var voice = new CleanVoice();
        voice.Dispose();
        Assert.Throws<ObjectDisposedException>(() => voice.Write(new float[NoiseFilter.Frame]));
    }

    /// Quello che arriva al cavo: stereo, con la stessa voce sui due lati.
    static float[] Read(CleanVoice voice, int count)
    {
        var stereo = new float[count * 2];
        Assert.Equal(stereo.Length, voice.Output.Read(stereo.AsSpan()));
        var (left, right) = (new float[count], new float[count]);
        for (var i = 0; i < count; i++) (left[i], right[i]) = (stereo[2 * i], stereo[2 * i + 1]);
        Assert.True(left.AsSpan().SequenceEqual(right));
        return left;
    }
}
