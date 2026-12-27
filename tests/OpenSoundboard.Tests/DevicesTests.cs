namespace OpenSoundboard.Tests;

public class DevicesTests
{
    static readonly AudioDevice Cable = new("1", "CABLE Input (VB-Audio Virtual Cable)");
    static readonly AudioDevice Speakers = new("2", "Altoparlanti (Realtek(R) Audio)");
    static readonly AudioDevice Headphones = new("3", "Cuffie (Realtek(R) Audio)");

    [Fact]
    public void Riconosce_cuffie_e_microfono_virtuale()
    {
        Assert.Equal("3", Devices.GuessHeadphones([Cable, Speakers, Headphones]));
        Assert.Equal("1", Devices.GuessCable([Speakers, Headphones, Cable]));
    }

    [Fact]
    public void Senza_cuffie_usa_la_prima_uscita_ma_mai_il_cavo()
    {
        Assert.Equal("2", Devices.GuessHeadphones([Cable, Speakers]));
        Assert.Null(Devices.GuessHeadphones([Cable]));
        Assert.Null(Devices.GuessCable([Speakers, Headphones]));
    }
}
