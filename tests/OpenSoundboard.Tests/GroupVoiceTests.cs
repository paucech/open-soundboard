using NAudio.Wave;

namespace OpenSoundboard.Tests;

public sealed class GroupVoiceTests : IDisposable
{
    readonly List<(string Device, FakeOutput Output)> opened = [];
    readonly GroupVoice voice;

    public GroupVoiceTests() => voice = new GroupVoice(Open) { HeadphonesId = "cuffie", Volume = 1 };

    public void Dispose() => voice.Dispose();

    IWavePlayer Open(string device)
    {
        var output = new FakeOutput();
        opened.Add((device, output));
        return output;
    }

    [Fact]
    public void Parla_solo_in_cuffia_e_forte_come_i_suoni()
    {
        voice.Say("Meme");

        var (device, output) = Assert.Single(opened);
        Assert.Equal("cuffie", device);
        Assert.Equal(PlaybackState.Playing, output.PlaybackState);
        Assert.Equal(0.1, Math.Sqrt(output.ReadAll().Average(s => (double)s * s)), 0.01);
    }

    [Fact]
    public void Segue_il_volume_di_chi_ascolta()
    {
        voice.Volume = 0;
        voice.Say("Meme");
        Assert.All(opened[0].Output.ReadAll(), s => Assert.Equal(0f, s));
    }

    [Fact]
    public void Un_nuovo_nome_interrompe_il_vecchio()
    {
        voice.Say("Meme");
        voice.Say("Vittoria");
        Assert.Equal([PlaybackState.Stopped, PlaybackState.Playing], opened.Select(o => o.Output.PlaybackState));
    }

    [Fact]
    public void Un_nome_che_non_si_pronuncia_fa_un_segnale()
    {
        voice.Say("...");
        var heard = opened[0].Output.ReadAll();
        Assert.Equal(0.15 * 48000 * 2, heard.Length);
        Assert.True(heard.Max() > 0.05);
    }

    [Fact]
    public void Senza_cuffie_non_fa_nulla()
    {
        voice.HeadphonesId = null;
        voice.Say("Meme");
        Assert.Empty(opened);
    }
}
