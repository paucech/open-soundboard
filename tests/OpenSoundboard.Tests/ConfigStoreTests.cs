using System.IO;
using System.Windows.Input;

namespace OpenSoundboard.Tests;

public sealed class ConfigStoreTests : IDisposable
{
    readonly string folder = Path.Combine(Path.GetTempPath(), $"open-soundboard-test-{Guid.NewGuid():N}");
    readonly ConfigStore store;
    string ConfigFile => Path.Combine(folder, "config.json");

    public ConfigStoreTests() => store = new ConfigStore(folder);

    public void Dispose()
    {
        if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
    }

    void Write(string json)
    {
        Directory.CreateDirectory(folder);
        File.WriteAllText(ConfigFile, json);
    }

    [Fact]
    public void Prima_apertura_crea_il_gruppo_Meme()
    {
        var (config, setAside) = store.Load();

        Assert.Equal("Meme", Assert.Single(config.Groups).Name);
        Assert.Equal([new(ModifierKeys.Alt, Key.Z), new(ModifierKeys.Alt, Key.D6), new(ModifierKeys.Alt, Key.C)], config.Reserved);
        Assert.Null(setAside);
    }

    [Fact]
    public void Salva_e_rilegge_tutto()
    {
        var sound = new SoundItem
        {
            Name = "Perché no? «Bruh»", Color = "#ED4245", Emoji = "💀",
            Hotkey = new(ModifierKeys.Control | ModifierKeys.Alt, Key.F5),
            OriginalFile = "x-originale.mp3", StartSeconds = 1.25, EndSeconds = 3.5,
        };
        store.Save(new AppConfig
        {
            Groups = [new() { Name = "Città" }, new() { Name = "Fail", Sounds = [sound, new() { Name = "senza tasto" }] }],
            ActiveGroup = 1, NextGroupHotkey = new(ModifierKeys.Alt, Key.X),
            PreviousGroupHotkey = new(ModifierKeys.Alt, Key.W), StopHotkey = new(ModifierKeys.None, Key.F8),
            MyVolume = 0.3f, FriendsVolume = 0.8f, HeadphonesId = "{cuffie}", CableId = "{cavo}", CleanMicrophone = true, CleanSpeech = false,
            Calibration = new(16.5f, 0.9f), FirstHotkey = new(ModifierKeys.None, Key.F1), SoundsPerGroup = 8, Overlap = true, Restart = true,
        });

        var (config, setAside) = new ConfigStore(folder).Load();

        Assert.Null(setAside);
        Assert.Equal(["Città", "Fail"], config.Groups.Select(g => g.Name));
        Assert.Equal(1, config.ActiveGroup);
        Assert.Equal([new(ModifierKeys.Alt, Key.W), new(ModifierKeys.Alt, Key.X), new(ModifierKeys.None, Key.F8)], config.Reserved);
        Assert.Equal((0.3f, 0.8f, "{cuffie}", "{cavo}"),
            (config.MyVolume, config.FriendsVolume, config.HeadphonesId, config.CableId));
        Assert.True(config.CleanMicrophone);
        Assert.False(config.CleanSpeech);
        Assert.Equal(new Calibration(16.5f, 0.9f), config.Calibration);
        Assert.Equal((new Hotkey(ModifierKeys.None, Key.F1), 8), (config.FirstHotkey, config.SoundsPerGroup));
        Assert.True(config.Overlap && config.Restart);

        var read = config.Groups[1].Sounds[0];
        Assert.Equal(sound.Id, read.Id);
        Assert.Equal(("Perché no? «Bruh»", "#ED4245", "💀"), (read.Name, read.Color, read.Emoji));
        Assert.Equal(new Hotkey(ModifierKeys.Control | ModifierKeys.Alt, Key.F5), read.Hotkey);
        Assert.Equal(("x-originale.mp3", 1.25, 3.5), (read.OriginalFile, read.StartSeconds, read.EndSeconds));
        Assert.Null(config.Groups[1].Sounds[1].Hotkey);
    }

    [Theory]
    [InlineData("{rotto")]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("""{ "Groups": null }""")]
    [InlineData("""{ "Groups": [ { "Name": "a", "Sounds": null } ] }""")]
    public void File_rovinato_messo_da_parte(string broken)
    {
        Write(broken);
        var (config, setAside) = store.Load();

        Assert.Equal("Meme", Assert.Single(config.Groups).Name);
        Assert.Equal(broken, File.ReadAllText(setAside!));
        Assert.False(File.Exists(ConfigFile));
    }

    [Theory]
    [InlineData(7)]
    [InlineData(-1)]
    public void Gruppo_attivo_fuori_limiti_torna_a_zero(int active)
    {
        Write($$"""{ "Groups": [ { "Name": "a" }, { "Name": "b" } ], "ActiveGroup": {{active}} }""");
        var (config, setAside) = store.Load();

        Assert.Null(setAside);
        Assert.Equal(0, config.ActiveGroup);
        Assert.Equal(2, config.Groups.Count);
    }

    [Fact]
    public void Nessun_gruppo_nel_file_ne_crea_uno()
    {
        Write("""{ "Groups": [] }""");
        Assert.Equal("Meme", Assert.Single(store.Load().Config.Groups).Name);
    }

    [Fact]
    public void Volume_scritto_a_mano_non_supera_il_massimo()
    {
        Write("""{ "Groups": [ { "Name": "a" } ], "MyVolume": 50, "FriendsVolume": -2 }""");
        var config = store.Load().Config;
        Assert.Equal((1f, 0f), (config.MyVolume, config.FriendsVolume));
    }

    [Fact]
    public void Salvando_due_volte_resta_un_solo_file()
    {
        store.Save(store.Load().Config);
        store.Save(store.Load().Config);
        Assert.Equal([ConfigFile], Directory.GetFiles(folder));
    }
}
