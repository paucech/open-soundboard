namespace OpenSoundboard.Tests;

public class TrimTests
{
    [Theory]
    [InlineData(0, "0:00,00")]
    [InlineData(12.4, "0:12,40")]
    [InlineData(59.999, "1:00,00")]
    [InlineData(75.056, "1:15,06")]
    [InlineData(3723.4, "1:02:03,40")]
    public void Il_tempo_si_legge_in_minuti_e_secondi(double seconds, string text) =>
        Assert.Equal(text, TimeText.Format(seconds));

    [Theory]
    [InlineData("90", 90)]
    [InlineData(" 12,4 ", 12.4)]
    [InlineData("1:30.5", 90.5)]
    [InlineData("1:02:03,4", 3723.4)]
    public void Il_tempo_si_può_scrivere(string text, double seconds)
    {
        Assert.True(TimeText.TryParse(text, out var read));
        Assert.Equal(seconds, read, 6);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("-5")]
    [InlineData("NaN")]
    [InlineData("1:75")]
    [InlineData("1,5:30")]
    [InlineData("1::30")]
    [InlineData("1:2:3:4")]
    public void Un_tempo_sbagliato_si_rifiuta(string text) => Assert.False(TimeText.TryParse(text, out _));

    [Fact]
    public void Le_maniglie_si_fermano_una_contro_l_altra_e_ai_bordi()
    {
        var piece = new Selection(5);
        Assert.Equal((0, 5), (piece.Start, piece.End));

        piece.Start = 9;
        Assert.Equal(4.9, piece.Start, 6);
        piece.End = 99; // 4,9 + 0,1 può venire un filo più di 5: non deve dare errore
        Assert.Equal(5, piece.End);

        piece.Start = -1;
        Assert.Equal(0, piece.Start);
        piece.End = -1;
        Assert.Equal(0.1, piece.End, 6);
    }

    [Fact]
    public void Un_file_cortissimo_resta_intero()
    {
        var piece = new Selection(0.05);
        piece.Start = 1;
        piece.End = 0;
        Assert.Equal((0, 0.05), (piece.Start, piece.End));
    }

    [Fact]
    public void Un_estremo_scritto_oltre_l_altro_sposta_tutto_il_pezzo()
    {
        var piece = new Selection(100) { Start = 12, End = 15 };

        piece.TypeStart(72);
        Assert.Equal((72, 75), (piece.Start, piece.End));
        piece.TypeEnd(20);
        Assert.Equal((17, 20), (piece.Start, piece.End));

        piece.TypeStart(18); // dentro il pezzo: si accorcia soltanto
        Assert.Equal((18, 20), (piece.Start, piece.End));
        piece.TypeStart(500);
        Assert.Equal((99.9, 100), (piece.Start, piece.End));
    }
}
