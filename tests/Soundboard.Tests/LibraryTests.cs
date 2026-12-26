using System.Windows.Input;

namespace Soundboard.Tests;

public class LibraryTests
{
    static Hotkey Alt(int digit) => new(ModifierKeys.Alt, Key.D0 + digit);
    static SoundItem Sound(Hotkey? hotkey = null) => new() { Hotkey = hotkey };
    static SoundGroup Group(string name, params SoundItem[] sounds) => new() { Name = name, Sounds = [.. sounds] };
    static AppConfig Config(params SoundGroup[] groups) => new() { Groups = [.. groups] };

    [Fact]
    public void Dopo_l_ultimo_gruppo_torna_al_primo()
    {
        var config = Config(Group("a"), Group("b"), Group("c"));

        Library.NextGroup(config);
        Assert.Equal(1, config.ActiveGroup);
        Library.NextGroup(config);
        Library.NextGroup(config);
        Assert.Equal(0, config.ActiveGroup);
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
        var config = Config(a, Group("b", Sound(Alt(4))));

        Assert.False(Library.IsFree(config, a, Alt(6), except: null));
        Assert.False(Library.IsFreeForNextGroup(config, Alt(4)));
        Assert.True(Library.IsFreeForNextGroup(config, Alt(5)));

        config.NextGroupHotkey = Alt(1);
        Assert.Equal(Alt(2), Library.FirstFreeHotkey(config, a));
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
