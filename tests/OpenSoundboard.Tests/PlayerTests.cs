using System.IO;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace OpenSoundboard.Tests;

public sealed class PlayerTests : IDisposable
{
    static readonly Guid A = Guid.NewGuid(), B = Guid.NewGuid();

    readonly string folder = Directory.CreateTempSubdirectory("open-soundboard-test-").FullName;
    readonly string wav;
    readonly List<(string Device, FakeOutput Output)> opened = [];
    readonly List<Output> failed = [];
    readonly Player player;
    string? broken;

    public PlayerTests()
    {
        wav = Path.Combine(folder, "suono.wav");
        WaveFileWriter.CreateWaveFile16(wav,
            new SignalGenerator(48000, 2) { Gain = 0.4, Frequency = 440 }.Take(TimeSpan.FromSeconds(0.5)));
        player = new Player(Open) { HeadphonesId = "cuffie", CableId = "cavo" };
        player.OutputFailed += (output, _) => failed.Add(output);
    }

    IWavePlayer Open(string device)
    {
        if (device == broken) throw new InvalidOperationException("dispositivo scollegato");
        var output = new FakeOutput();
        opened.Add((device, output));
        return output;
    }

    public void Dispose()
    {
        player.Dispose();
        Directory.Delete(folder, recursive: true);
    }

    [Fact]
    public void Suona_su_entrambe_le_uscite()
    {
        player.Toggle(A, wav);

        Assert.Equal(["cuffie", "cavo"], opened.Select(o => o.Device));
        Assert.All(opened, o => Assert.Equal(PlaybackState.Playing, o.Output.PlaybackState));
        Assert.Equal([A], player.Playing);
        Assert.Empty(failed);
    }

    [Fact]
    public void Stesso_suono_due_volte_si_ferma()
    {
        player.Toggle(A, wav);
        player.Toggle(A, wav);

        Assert.Equal(2, opened.Count);
        Assert.All(opened, o => Assert.Equal(PlaybackState.Stopped, o.Output.PlaybackState));
        Assert.Empty(player.Playing);
    }

    [Fact]
    public void Nuovo_suono_ferma_il_vecchio()
    {
        player.Toggle(A, wav);
        player.Toggle(B, wav);

        Assert.All(opened.Take(2), o => Assert.Equal(PlaybackState.Stopped, o.Output.PlaybackState));
        Assert.All(opened.Skip(2), o => Assert.Equal(PlaybackState.Playing, o.Output.PlaybackState));
        Assert.Equal([B], player.Playing);
    }

    [Fact]
    public void Sovrapposti_si_sentono_insieme_e_si_fermano_uno_alla_volta()
    {
        player.Overlap = true;
        player.Toggle(A, wav);
        player.Toggle(B, wav);
        Assert.All(opened, o => Assert.Equal(PlaybackState.Playing, o.Output.PlaybackState));
        Assert.Equal([A, B], player.Playing.Order(Comparer<Guid>.Create((x, y) => x == A ? -1 : 1)));

        player.Toggle(A, wav); // di nuovo il primo: si ferma solo lui
        Assert.Equal(4, opened.Count);
        Assert.Equal([B], player.Playing);
        Assert.All(opened.Skip(2), o => Assert.Equal(PlaybackState.Playing, o.Output.PlaybackState));

        player.Stop();
        Assert.Empty(player.Playing);
    }

    [Fact]
    public void Riattivato_riparte_dall_inizio()
    {
        var changes = 0;
        player.Restart = true;
        player.PlayingChanged += () => changes++;
        player.Toggle(A, wav);
        player.Toggle(A, wav);

        Assert.All(opened.Take(2), o => Assert.Equal(PlaybackState.Stopped, o.Output.PlaybackState));
        Assert.All(opened.Skip(2), o => Assert.Equal(PlaybackState.Playing, o.Output.PlaybackState));
        Assert.Equal([A], player.Playing);
        Assert.True(changes >= 2); // la finestra deve far ripartire anche la barra
    }

    [Fact]
    public void Sovrapposto_e_riattivato_si_somma_a_se_stesso()
    {
        (player.Overlap, player.Restart) = (true, true);
        player.Toggle(A, wav);
        player.Toggle(A, wav);

        Assert.Equal(4, opened.Count);
        Assert.All(opened, o => Assert.Equal(PlaybackState.Playing, o.Output.PlaybackState));
        opened[0].Output.Finish();
        opened[1].Output.Finish();
        Assert.Equal([A], player.Playing); // il secondo suona ancora
        opened[2].Output.Finish();
        opened[3].Output.Finish();
        Assert.Empty(player.Playing);
    }

    /// Ogni suono apre due uscite audio: tenendo premuto un tasto non devono crescere senza fine.
    [Fact]
    public void Troppi_insieme_si_ferma_il_più_vecchio()
    {
        (player.Overlap, player.Restart) = (true, true);
        for (var i = 0; i < 20; i++) player.Toggle(A, wav);

        Assert.Equal(2 * Player.Most, opened.Count(o => o.Output.PlaybackState == PlaybackState.Playing));
        Assert.Equal(PlaybackState.Playing, opened[^1].Output.PlaybackState);
        Assert.Equal(PlaybackState.Stopped, opened[0].Output.PlaybackState);
    }

    [Fact]
    public void Fine_del_vecchio_non_spegne_il_nuovo()
    {
        player.Toggle(A, wav);
        player.Toggle(B, wav);

        opened[0].Output.Finish();
        opened[1].Output.Finish();

        Assert.Equal([B], player.Playing);
        Assert.All(opened.Skip(2), o => Assert.Equal(PlaybackState.Playing, o.Output.PlaybackState));
    }

    [Fact]
    public void Finisce_quando_finiscono_entrambe()
    {
        var changes = 0;
        player.Toggle(A, wav);
        player.PlayingChanged += () => changes++;

        opened[0].Output.Finish();
        Assert.Equal([A], player.Playing);
        opened[1].Output.Finish();

        Assert.Empty(player.Playing);
        Assert.Equal(1, changes);
    }

    [Fact]
    public void Senza_cavo_si_sente_in_cuffia()
    {
        broken = "cavo";
        player.Toggle(A, wav);

        var headphones = Assert.Single(opened);
        Assert.Equal("cuffie", headphones.Device);
        Assert.Equal(PlaybackState.Playing, headphones.Output.PlaybackState);
        Assert.Equal([Output.Friends], failed);
        Assert.Equal([A], player.Playing);
    }

    [Fact]
    public void Cavo_non_impostato_segnala_amici()
    {
        player.CableId = null;
        player.Toggle(A, wav);

        Assert.Equal("cuffie", Assert.Single(opened).Device);
        Assert.Equal([Output.Friends], failed);
        Assert.Equal([A], player.Playing);
    }

    [Fact]
    public void Cuffie_staccate_durante_il_suono_gli_amici_continuano_a_sentire()
    {
        player.Toggle(A, wav);
        opened[0].Output.Finish(new InvalidOperationException("cuffie staccate"));

        Assert.Equal([Output.Headphones], failed);
        Assert.Equal([A], player.Playing);
        Assert.Equal(PlaybackState.Playing, opened[1].Output.PlaybackState);
    }

    [Fact]
    public void I_due_volumi_sono_separati_e_cambiano_durante_il_suono()
    {
        player.MyVolume = 0.5f;
        player.FriendsVolume = 0.25f;
        player.Toggle(A, wav);

        Assert.Equal(0.2f, opened[0].Output.ReadPeak(), 0.01f);
        Assert.Equal(0.1f, opened[1].Output.ReadPeak(), 0.01f);

        player.MyVolume = 0;
        Assert.Equal(0f, opened[0].Output.ReadPeak());
        Assert.Equal(0.1f, opened[1].Output.ReadPeak(), 0.01f);
    }

    [Fact]
    public void Dopo_lo_stop_il_file_si_puo_sostituire()
    {
        player.Toggle(A, wav);
        player.Stop();

        File.Delete(wav);
        Assert.False(File.Exists(wav));
    }
}
