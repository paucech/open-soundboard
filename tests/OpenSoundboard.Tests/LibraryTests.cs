using System.Windows.Input;

namespace OpenSoundboard.Tests;

public class LibraryTests
{
    static Hotkey Alt(int digit) => new(ModifierKeys.Alt, Key.D0 + digit);
    static readonly Hotkey Back = new(ModifierKeys.Alt, Key.Z), Stop = new(ModifierKeys.Alt, Key.C), Overlay = new(ModifierKeys.None, Key.F8);
    static SoundItem Sound(Hotkey? hotkey = null) => new() { Hotkey = hotkey };
    static SoundGroup Group(string name, params SoundItem[] sounds) => new() { Name = name, Sounds = [.. sounds] };
    static AppConfig Config(params SoundGroup[] groups) => new() { Groups = [.. groups] };

    [Fact]
    public void Dopo_l_ultimo_gruppo_torna_al_primo()
    {
        var config = Config(Group("a"), Group("b"), Group("c"));

        Library.ChangeGroup(config, +1);
        Assert.Equal(1, config.ActiveGroup);
        Library.ChangeGroup(config, +1);
        Library.ChangeGroup(config, +1);
        Assert.Equal(0, config.ActiveGroup);
        Library.ChangeGroup(config, -1); // e indietro dal primo si va all'ultimo
        Assert.Equal(2, config.ActiveGroup);
        Library.ChangeGroup(config, -1);
        Assert.Equal(1, config.ActiveGroup);
    }

    [Fact]
    public void Primo_tasto_libero()
    {
        var group = Group("a", Sound(Alt(1)), Sound(Alt(3)));
        Assert.Equal(Alt(2), Library.FirstFreeHotkey(Config(group), group));
    }

    [Fact]
    public void Dal_sesto_suono_niente_tasto()
    {
        var group = Group("a", [.. Enumerable.Range(1, 5).Select(n => Sound(Alt(n)))]);
        Assert.Null(Library.FirstFreeHotkey(Config(group), group));
    }

    static string Keys(string first, int count, string next) => string.Join(" ", Library.SoundKeys(Key_(first), count, [Key_(next), Alt(7)]));

    static Hotkey Key_(string text) => text.Split('+') switch
    {
        [var modifiers, var key, var held] => new(Enum.Parse<ModifierKeys>(modifiers), Enum.Parse<Key>(key), Enum.Parse<Key>(held)),
        [var modifiers, var key] => new(Enum.Parse<ModifierKeys>(modifiers), Enum.Parse<Key>(key)),
        _ => new(ModifierKeys.None, Enum.Parse<Key>(text)),
    };

    [Theory]
    [InlineData("Alt+D1", 5, "Alt+D6", "Alt+1 Alt+2 Alt+3 Alt+4 Alt+5")]
    [InlineData("Alt+D1", 9, "Alt+D6", "Alt+1 Alt+2 Alt+3 Alt+4 Alt+5 Alt+8 Alt+9 Alt+0")] // salta quelli riservati
    [InlineData("Alt+D1", 12, "Alt+D6", "Alt+1 Alt+2 Alt+3 Alt+4 Alt+5 Alt+8 Alt+9 Alt+0")] // la fila finisce
    [InlineData("Control+NumPad8", 3, "Alt+D6", "Ctrl+Num8 Ctrl+Num9 Ctrl+Num0")]
    [InlineData("F5", 3, "Alt+D6", "F5 F6 F7")]
    [InlineData("Alt+F3", 2, "Alt+D6", "Alt+F3 Alt+F5")] // Alt+F4 chiude i giochi
    [InlineData("None+D1+V", 3, "None+D2+V", "V+1 V+3 V+4")]
    [InlineData("Alt+Q", 3, "Alt+D6", "")]
    public void La_fila_dei_tasti(string first, int count, string next, string expected) => Assert.Equal(expected, Keys(first, count, next));

    [Fact]
    public void Con_piu_suoni_per_gruppo_anche_i_nuovi_hanno_il_tasto()
    {
        var group = Group("a", Sound(Alt(2)), Sound(Alt(1)), Sound(Alt(3)), Sound(Alt(4)), Sound(Alt(5)), Sound());
        var config = Config(group);

        Library.ChangeKeys(config, Alt(1), 7, Back, Alt(6), Stop, Overlay);

        Assert.Equal([Alt(2), Alt(1), Alt(3), Alt(4), Alt(5), Alt(7)], group.Sounds.Select(s => s.Hotkey!.Value)); // chi l'aveva lo tiene
        Assert.Equal(Alt(8), Library.FirstFreeHotkey(config, group));
    }

    [Fact]
    public void Con_meno_suoni_per_gruppo_gli_ultimi_perdono_il_tasto()
    {
        var group = Group("a", Sound(Alt(1)), Sound(Alt(2)), Sound(Alt(3)));
        Library.ChangeKeys(Config(group), Alt(1), 2, Back, Alt(6), Stop, Overlay);
        Assert.Equal([Alt(1), Alt(2), null], group.Sounds.Select(s => s.Hotkey));
    }

    [Fact]
    public void Cambiando_combinazione_cambia_in_tutti_i_gruppi_ma_non_i_tasti_scelti_a_mano()
    {
        Hotkey Ctrl(int digit) => new(ModifierKeys.Control, Key.D0 + digit);
        var special = new Hotkey(ModifierKeys.None, Key.F9);
        var a = Group("a", Sound(Alt(1)), Sound(special), Sound(Alt(3)));
        var b = Group("b", Sound(Ctrl(2)), Sound(Alt(2)), Sound(Alt(1)));
        var config = Config(a, b);

        Library.ChangeKeys(config, Ctrl(1), 5, Back, Alt(6), Stop, Overlay);

        Assert.Equal([Ctrl(1), special, Ctrl(3)], a.Sounds.Select(s => s.Hotkey!.Value));
        Assert.Equal([Ctrl(2), Ctrl(3), Ctrl(1)], b.Sounds.Select(s => s.Hotkey!.Value)); // Ctrl+2 era già preso: va al primo libero
        Assert.Equal((Ctrl(1), 5), (config.FirstHotkey, config.SoundsPerGroup));
    }

    [Fact]
    public void Il_cambio_gruppo_puo_prendere_il_posto_di_un_suono()
    {
        var group = Group("a", Sound(Alt(1)), Sound(Alt(2)), Sound(Alt(3)));
        var config = Config(group);
        Library.ChangeKeys(config, Alt(1), 5, Back, Alt(2), Stop, Overlay);
        Assert.Equal([Alt(1), Alt(3), Alt(4)], group.Sounds.Select(s => s.Hotkey!.Value));
        Assert.Equal(Alt(2), config.NextGroupHotkey);
    }

    /// Chi ha tolto un tasto apposta non se lo ritrova salvando altre impostazioni.
    [Fact]
    public void Se_i_tasti_non_cambiano_i_suoni_restano_come_sono()
    {
        var group = Group("a", Sound(Alt(1)), Sound());
        Library.ChangeKeys(Config(group), Alt(1), 5, Back, new(ModifierKeys.Alt, Key.D0), Stop, Overlay);
        Assert.Equal([Alt(1), null], group.Sounds.Select(s => s.Hotkey));
    }

    [Fact]
    public void Tasto_doppio_vietato_nel_gruppo_ma_non_tra_gruppi()
    {
        var first = Sound(Alt(1));
        var a = Group("a", first, Sound(Alt(2)));
        var b = Group("b");
        var config = Config(a, b);

        Assert.False(Library.IsFree(config, a, Alt(2), except: first));
        Assert.True(Library.IsFree(config, a, Alt(1), except: first)); // il suo stesso tasto non è un doppione
        Assert.True(Library.IsFree(config, b, Alt(1), except: null));
    }

    [Fact]
    public void Il_tasto_cambia_gruppo_non_va_ai_suoni_e_viceversa()
    {
        var a = Group("a");
        var config = Config(a, Group("b", Sound(Alt(4)), Sound(Alt(9))));

        Assert.False(Library.IsFree(config, a, Alt(6), except: null));
        Assert.False(Library.IsFree(config, a, Back, except: null));
        Assert.False(Library.IsFree(config, a, Stop, except: null));
        Assert.False(Library.IsFreeEverywhere(config, Alt(9))); // scelto a mano, fuori dalla fila
        Assert.True(Library.IsFreeEverywhere(config, Alt(4))); // la fila si sposta e lo lascia libero
        Assert.True(Library.IsFreeEverywhere(config, Alt(8)));

        config.NextGroupHotkey = Alt(1);
        Assert.Equal(Alt(2), Library.FirstFreeHotkey(config, a));
    }

    /// Il primo suono ha sempre il primo tasto: trascinare serve anche a cambiare i tasti.
    [Fact]
    public void Spostando_un_suono_nel_gruppo_i_tasti_restano_al_loro_posto()
    {
        var special = new Hotkey(ModifierKeys.None, Key.F9);
        SoundItem a = Sound(Alt(1)), b = Sound(Alt(2)), mine = Sound(special), c = Sound(Alt(4)), last = Sound();
        var group = Group("a", a, b, mine, c, last);
        var config = Config(group);

        Library.PlaceSound(config, last, group, 0); // chi era senza tasto prende il primo, e l'ultimo resta senza
        Assert.Equal([last, a, b, mine, c], group.Sounds);
        Assert.Equal([Alt(1), Alt(2), Alt(4), special, null], group.Sounds.Select(s => s.Hotkey)); // quello scelto a mano segue il suo suono

        Library.PlaceSound(config, last, group, 4);
        Assert.Equal([a, b, mine, c, last], group.Sounds);
        Assert.Equal([Alt(1), Alt(2), special, Alt(4), null], group.Sounds.Select(s => s.Hotkey));
    }

    [Fact]
    public void Spostando_un_suono_con_tasto_occupato_prende_il_primo_libero()
    {
        var moved = Sound(Alt(1));
        var a = Group("a", moved);
        var b = Group("b", Sound(Alt(1)), Sound(Alt(2)));

        Library.MoveSound(Config(a, b), moved, a, b);

        Assert.Empty(a.Sounds);
        Assert.Same(moved, b.Sounds[2]);
        Assert.Equal(Alt(3), moved.Hotkey);
    }

    [Fact]
    public void Spostando_un_suono_con_tasto_libero_lo_tiene()
    {
        var moved = Sound(Alt(5));
        var a = Group("a", moved);
        var b = Group("b", Sound(Alt(1)));

        Library.MoveSound(Config(a, b), moved, a, b);

        Assert.Equal(Alt(5), moved.Hotkey);
    }

    [Fact]
    public void Un_suono_eliminato_torna_al_suo_posto()
    {
        var (first, second, third) = (Sound(Alt(1)), Sound(Alt(2)), Sound(Alt(3)));
        var group = Group("a", first, second, third);
        var config = Config(group);

        group.Sounds.Remove(second);
        Library.RestoreSound(config, second, group, 1);
        Assert.Equal([first, second, third], group.Sounds);
        Assert.Equal(Alt(2), second.Hotkey);

        // Intanto un altro ha preso il suo tasto, e gli altri non ci sono più.
        group.Sounds.Clear();
        group.Sounds.Add(Sound(Alt(3)));
        Library.RestoreSound(config, third, group, 2);
        Assert.Same(third, group.Sounds[1]);
        Assert.Equal(Alt(1), third.Hotkey);
    }

    [Fact]
    public void Spostando_un_gruppo_resta_attivo_lo_stesso_gruppo()
    {
        var config = Config(Group("a"), Group("b"), Group("c"));
        config.ActiveGroup = 1;

        Library.MoveGroup(config, 0, +1);
        Assert.Equal(["b", "a", "c"], config.Groups.Select(g => g.Name));
        Assert.Equal(0, config.ActiveGroup);

        Library.MoveGroup(config, 0, -1); // già primo: non succede niente
        Library.MoveGroup(config, 2, +1); // già ultimo
        Assert.Equal(["b", "a", "c"], config.Groups.Select(g => g.Name));
    }

    [Fact]
    public void L_ultimo_gruppo_non_si_elimina()
    {
        var config = Config(Group("a"));
        Assert.False(Library.DeleteGroup(config, 0));
        Assert.Single(config.Groups);
    }

    [Theory]
    [InlineData(2, 0, 1)] // tolto uno prima dell'attivo: l'attivo resta lo stesso, spostato di uno
    [InlineData(0, 2, 0)] // tolto uno dopo
    [InlineData(1, 1, 1)] // tolto l'attivo: vale quello che prende il suo posto
    [InlineData(2, 2, 1)] // tolto l'attivo, che era l'ultimo
    public void Eliminando_un_gruppo_l_attivo_resta_valido(int active, int deleted, int expected)
    {
        var config = Config(Group("a"), Group("b"), Group("c"));
        config.ActiveGroup = active;

        Assert.True(Library.DeleteGroup(config, deleted));
        Assert.Equal(2, config.Groups.Count);
        Assert.Equal(expected, config.ActiveGroup);
    }
}
