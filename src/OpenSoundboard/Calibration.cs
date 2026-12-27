namespace OpenSoundboard;

/// La pulizia regolata su un microfono: quanto alzare la voce prima del filtro, e quanto dev'essere sicuro che sia voce per farla passare.
public record Calibration(float Gain, float Threshold)
{
    const float Usual = 0.08f; // -22 dB: il volume della voce a cui il filtro lavora meglio
    static readonly float[] Thresholds = [0.5f, 0.6f, 0.7f, 0.8f, 0.9f, 0.95f, 0.98f];

    /// Prova tutte le soglie sulle due registrazioni, e tra quelle che salvano la voce tiene quella che toglie più rumori.
    /// Kept: quanta voce passa. Left: per quanto tempo passano i rumori. Niente, se nella seconda non c'è una voce.
    public static (Calibration Best, double Kept, double Left)? Find(float[] noise, float[] voice)
    {
        var levels = Levels(voice);
        var loud = levels.Order().ElementAtOrDefault(levels.Length * 9 / 10);
        if (loud < 1e-5f) return null;
        // È voce ciò che spicca sul fondo della stanza: con una voce bassa la ventola non è molto più piano.
        var room = new[] { levels, Levels(noise) }.Min(all => all.Order().ElementAtOrDefault(all.Length / 10));
        var spoken = Enumerable.Range(0, levels.Length).Where(i => levels[i] > Math.Max(loud / 10, room * 2)).ToList();

        var results = Thresholds.AsParallel().AsOrdered().Select(threshold =>
        {
            var calibration = new Calibration(Usual / loud, threshold);
            var clean = Levels(NoiseFilter.Clean(voice, calibration));
            var left = Levels(NoiseFilter.Clean(noise, calibration)).Skip(100); // il primo secondo gli serve per ambientarsi
            return (Best: calibration,
                Kept: spoken.Select(i => clean[i] > levels[i] / 2 ? 1.0 : 0).DefaultIfEmpty().Average(),
                Left: left.DefaultIfEmpty().Average(level => level > 0 ? 1.0 : 0));
        }).ToList();

        var most = results.Max(r => r.Kept);
        if (most < 0.5) return null;
        return results.Where(r => r.Kept >= most - 0.04).OrderBy(r => r.Left).ThenByDescending(r => r.Kept).First();
    }

    /// Il volume di ogni pezzo da 10 ms.
    static float[] Levels(float[] samples) =>
        [.. samples.Chunk(NoiseFilter.Frame).Select(chunk => MathF.Sqrt(chunk.Sum(s => s * s) / chunk.Length))];
}
