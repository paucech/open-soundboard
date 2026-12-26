namespace Soundboard;

/// Il pezzo scelto di un file: dura almeno un decimo di secondo e gli estremi non si scavalcano.
public class Selection(double duration)
{
    readonly double shortest = Math.Min(0.1, duration);

    public double Start { get; set => field = Math.Max(0, Math.Min(value, End - shortest)); }
    public double End { get; set => field = Math.Min(duration, Math.Max(value, Start + shortest)); } = duration;

    /// Un inizio scritto oltre la fine porta con sé tutto il pezzo, senza cambiarne la durata.
    public void TypeStart(double value)
    {
        if (value >= End) End = value + (End - Start);
        Start = value;
    }

    public void TypeEnd(double value)
    {
        if (value <= Start) Start = value - (End - Start);
        End = value;
    }
}
