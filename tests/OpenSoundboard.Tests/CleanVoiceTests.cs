namespace OpenSoundboard.Tests;

public class CleanVoiceTests
{
    static readonly Calibration Usual = Calibration.Find(Voices.Hiss(-65), Voices.Mix(Voices.Speech, Voices.Hiss(-65)))!.Value.Best;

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

        using var voice = new CleanVoice(Usual);
        var heard = Listen(voice, spoken, chunk, speed);

        var late = Array.FindLastIndex(Read(voice, NoiseFilter.Rate), s => s != 0);
        Assert.InRange(late, 0, NoiseFilter.Rate / 10);
        Assert.Equal(Voices.Db(spoken), Voices.Db(heard), 1.0);
        Assert.Equal(spoken.Length, voice.Received);
    }

    /// Se il microfono è più lento del cavo la fila si svuota: il silenzio che la riempie deve cadere nelle pause.
    [Theory]
    [InlineData(0.998)]
    [InlineData(0.999)]
    [InlineData(1.002)]
    public void Nessun_buco_dentro_le_parole(double speed)
    {
        var noisy = Voices.Mix(Voices.Speech, Voices.Hiss(-65));
        using var voice = new CleanVoice(Usual);
        var heard = Listen(voice, [.. noisy, .. noisy, .. noisy, .. noisy], NoiseFilter.Frame, speed);

        var holes = 0;
        for (var (start, end) = (NoiseFilter.Frame, 0); start < heard.Length; start = end + 1)
        {
            end = start;
            while (end < heard.Length && heard[end] == 0) end++;
            if (end - start > 48 && Loud(start - NoiseFilter.Frame) && Loud(end)) holes++;
        }
        Assert.Equal(0, holes);

        bool Loud(int from) => heard.Skip(from).Take(NoiseFilter.Frame).Any(s => Math.Abs(s) > 0.01f);
    }

    [Fact]
    public void Senza_microfono_l_uscita_resta_aperta_e_muta()
    {
        using var voice = new CleanVoice(Usual);
        Assert.DoesNotContain(Read(voice, 4800), s => s != 0);
    }

    [Fact]
    public void Un_pezzo_arrivato_dopo_la_chiusura_non_fa_crollare_il_programma()
    {
        var voice = new CleanVoice(Usual);
        voice.Dispose();
        Assert.Throws<ObjectDisposedException>(() => voice.Write(new float[NoiseFilter.Frame]));
    }

    /// Il microfono scrive a pezzi mentre il cavo legge col suo orologio.
    static float[] Listen(CleanVoice voice, float[] spoken, int chunk, double speed)
    {
        var heard = new List<float>();
        var due = 0.0;
        foreach (var piece in spoken.Chunk(chunk))
        {
            voice.Write(piece);
            due += piece.Length / speed;
            heard.AddRange(Read(voice, (int)due));
            due -= (int)due;
        }
        return [.. heard];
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
