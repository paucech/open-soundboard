using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;

namespace OpenSoundboard.Tests;

public class HotkeyTests
{
    [Theory]
    [InlineData(ModifierKeys.Alt, Key.D1, "Alt+1")]
    [InlineData(ModifierKeys.Control | ModifierKeys.Alt, Key.F5, "Ctrl+Alt+F5")]
    [InlineData(ModifierKeys.Shift | ModifierKeys.Windows, Key.M, "Shift+Win+M")]
    [InlineData(ModifierKeys.Alt, Key.Oem5, @"Alt+\")]
    [InlineData(ModifierKeys.Alt, Key.NumPad1, "Alt+Num1")]
    [InlineData(ModifierKeys.None, Key.F5, "F5")]
    [InlineData(ModifierKeys.None, Key.D1, "V+1", Key.V)]
    [InlineData(ModifierKeys.Control, Key.F5, "Ctrl+Spazio+F5", Key.Space)]
    [InlineData(ModifierKeys.None, Key.PageDown, "Pag giù")]
    [InlineData(ModifierKeys.None, Key.Add, "Num+")]
    public void Si_legge_come_sulla_tastiera(ModifierKeys modifiers, Key key, string text, Key held = Key.None) =>
        Assert.Equal(text, new Hotkey(modifiers, key, held).ToString());

    [Fact]
    public void Il_prefisso_comune_si_scrive_una_volta_sola()
    {
        Hotkey v1 = new(ModifierKeys.None, Key.D1, Key.V), v2 = v1 with { Key = Key.D2 }, alt = new(ModifierKeys.Alt, Key.D3), f9 = new(ModifierKeys.None, Key.F9);

        Assert.Equal("V+", Hotkey.SharedPrefix([alt, v1, v2]));
        Assert.Equal("", Hotkey.SharedPrefix([v1, v2, f9])); // "F9" sotto "V+" sembrerebbe "V+F9"
        Assert.Equal("", Hotkey.SharedPrefix([]));
    }

    [Theory]
    [InlineData(ModifierKeys.Alt, 0x4001u)]
    [InlineData(ModifierKeys.Control | ModifierKeys.Alt, 0x4003u)]
    [InlineData(ModifierKeys.Shift | ModifierKeys.Windows, 0x400Cu)]
    public void Tenuto_premuto_non_si_ripete(ModifierKeys modifiers, uint native) => // 0x4000 = MOD_NOREPEAT
        Assert.Equal(native, new Hotkey(modifiers, Key.D1).NativeModifiers);

    [Theory]
    [InlineData(ModifierKeys.Alt, Key.D1, true)]
    [InlineData(ModifierKeys.None, Key.F5, true)]
    [InlineData(ModifierKeys.None, Key.A, true)]
    [InlineData(ModifierKeys.Shift, Key.A, true)]
    [InlineData(ModifierKeys.None, Key.D1, true, Key.V)]
    [InlineData(ModifierKeys.None, Key.Tab, true, Key.V)]
    [InlineData(ModifierKeys.Control, Key.Enter, true)]
    [InlineData(ModifierKeys.None, Key.Tab, false)] // questi tre servono a girare nelle finestre
    [InlineData(ModifierKeys.None, Key.Enter, false)]
    [InlineData(ModifierKeys.None, Key.Escape, false)]
    [InlineData(ModifierKeys.Alt, Key.F4, false)]
    [InlineData(ModifierKeys.Alt, Key.F4, false, Key.V)]
    [InlineData(ModifierKeys.Alt, Key.Tab, false)]
    [InlineData(ModifierKeys.Alt, Key.LeftAlt, false)]
    [InlineData(ModifierKeys.None, Key.LeftShift, false, Key.V)]
    [InlineData(ModifierKeys.Control, Key.RightCtrl, false)]
    [InlineData(ModifierKeys.Alt, Key.None, false)]
    public void Accetta_tutto_tranne_quello_che_serve_a_Windows(ModifierKeys modifiers, Key key, bool allowed, Key held = Key.None) =>
        Assert.Equal(allowed, new Hotkey(modifiers, key, held).IsAllowed);

    /// Windows dice il codice del tasto premuto: deve tornare proprio quello scelto.
    [Fact]
    public void Ogni_tasto_si_riconosce_dal_suo_codice() =>
        Assert.All(Enum.GetValues<Key>().Where(key => new Hotkey(ModifierKeys.Alt, key).IsAllowed),
            key => Assert.Equal(key, KeyInterop.KeyFromVirtualKey((int)new Hotkey(ModifierKeys.Alt, key).VirtualKey)));
}

/// Usa davvero RegisterHotKey, su finestre invisibili e con combinazioni che nessuno preme.
public class HotkeysTests
{
    // Anche queste possono essere già prese da un altro programma: si usano le prime due libere.
    static readonly Hotkey[] Free = [.. Enumerable.Range((int)Key.F1, 24)
        .Select(key => new Hotkey(ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Shift, (Key)key))
        .Where(IsFree).TakeLast(2)];
    static readonly Hotkey First = Free[0], Second = Free[1];

    [Fact]
    public void La_combinazione_premuta_lancia_la_sua_azione() => OnUiThread(() =>
    {
        using var window = NewWindow();
        using var hotkeys = new Hotkeys(window.Handle);
        var pressed = new List<string>();

        Assert.Empty(hotkeys.Replace([(First, () => pressed.Add("primo")), (Second, () => pressed.Add("secondo"))]));
        Press(window, Second);
        Press(window, First);

        Assert.Equal(["secondo", "primo"], pressed);
    });

    [Fact]
    public void Dopo_il_cambio_di_gruppo_lo_stesso_tasto_lancia_il_suono_nuovo() => OnUiThread(() =>
    {
        using var window = NewWindow();
        using var hotkeys = new Hotkeys(window.Handle);
        var pressed = new List<string>();

        hotkeys.Replace([(First, () => pressed.Add("vecchio")), (Second, () => pressed.Add("tolto"))]);
        hotkeys.Replace([(First, () => pressed.Add("nuovo"))]);
        Press(window, First);
        Press(window, Second);

        Assert.Equal(["nuovo"], pressed);
    });

    [Fact]
    public void Tasto_gia_usato_da_un_altro_programma_viene_segnalato() => OnUiThread(() =>
    {
        using var otherWindow = NewWindow();
        using var window = NewWindow();
        var other = new Hotkeys(otherWindow.Handle);
        using var hotkeys = new Hotkeys(window.Handle);
        other.Replace([(First, () => { })]);

        Assert.Equal([First], hotkeys.Replace([(First, () => { }), (Second, () => { })]));

        other.Dispose();
        Assert.Empty(hotkeys.Replace([(First, () => { }), (Second, () => { })]));
    });

    // Un tasto da tenere premuto, uno che scrive e uno che scatta: nessuna tastiera ha questi tre.
    const Key Holding = Key.F13, Typed = Key.CrSel;
    static readonly Hotkey Chord = new(ModifierKeys.None, First.Key, Holding);

    [Fact]
    public void Con_un_tasto_tenuto_premuto_scatta_anche_camminando_o_abbassati() => OnUiThread(() =>
    {
        using var window = NewWindow();
        using var hotkeys = new Hotkeys(window.Handle, key => key == Holding);
        var pressed = 0;
        Assert.Empty(hotkeys.Replace([(Chord, () => pressed++)]));
        var alone = Chord with { Held = Key.None };

        Assert.True(IsFree(alone)); // finché non si tiene premuto, il secondo tasto resta agli altri programmi
        hotkeys.KeyChanged(Holding, down: true);
        foreach (var modifiers in new[] { ModifierKeys.None, ModifierKeys.Shift, ModifierKeys.Control, ModifierKeys.Shift | ModifierKeys.Control })
        {
            Assert.False(IsFree(alone with { Modifiers = modifiers })); // e poi al gioco non arriva: con V+1 non si cambia arma
            Press(window, alone with { Modifiers = modifiers });
        }
        Assert.Equal(4, pressed);

        hotkeys.KeyChanged(Holding, down: false);
        Assert.True(IsFree(alone));
        Press(window, alone);
        Assert.Equal(4, pressed);
    });

    [Fact]
    public void Si_cambia_gruppo_senza_lasciare_il_tasto() => OnUiThread(() =>
    {
        using var window = NewWindow();
        using var hotkeys = new Hotkeys(window.Handle, key => key == Holding);
        var pressed = new List<string>();
        hotkeys.Replace([(Chord, () => pressed.Add("vecchio"))]);
        hotkeys.KeyChanged(Holding, down: true);

        hotkeys.Replace([(Chord, () => pressed.Add("nuovo"))]);
        Press(window, Chord);

        Assert.Equal(["nuovo"], pressed);
    });

    /// Per esempio bloccando il PC con il tasto premuto: i numeri non devono restare presi.
    [Fact]
    public void Se_il_rilascio_si_perde_il_secondo_tasto_torna_libero() => OnUiThread(() =>
    {
        using var window = NewWindow();
        using var hotkeys = new Hotkeys(window.Handle, _ => false);
        var pressed = 0;
        hotkeys.Replace([(Chord, () => pressed++)]);
        hotkeys.KeyChanged(Holding, down: true);

        Press(window, Chord);

        Assert.Equal(1, pressed); // può anche essere stato lasciato in fretta: il suono parte
        Assert.True(IsFree(Chord with { Held = Key.None }));
    });

    [Fact]
    public void Un_tasto_da_solo_scatta_una_volta_e_continua_a_scrivere() => OnUiThread(() =>
    {
        using var window = NewWindow();
        var down = new HashSet<Key>();
        using var hotkeys = new Hotkeys(window.Handle, down.Contains);
        var pressed = 0;
        var typed = new Hotkey(ModifierKeys.None, Typed);
        Assert.Empty(hotkeys.Replace([(typed, () => pressed++)]));
        Assert.True(IsFree(typed)); // non è preso: arriva anche a chi sta scrivendo

        void Hit()
        {
            hotkeys.KeyChanged(Typed, down: true);
            hotkeys.KeyChanged(Typed, down: true); // tenuto premuto, Windows lo ripete
            hotkeys.KeyChanged(Typed, down: false);
        }
        Hit();
        Hit();
        Assert.Equal(2, pressed);
        down.Add(Key.LeftCtrl);
        Hit();
        Assert.Equal(3, pressed);
        down.Add(Key.LeftAlt);
        Hit();
        Assert.Equal(3, pressed);
    });

    [Fact]
    public void La_combinazione_vince_sul_tasto_da_solo() => OnUiThread(() =>
    {
        using var window = NewWindow();
        using var hotkeys = new Hotkeys(window.Handle, key => key == Holding);
        var pressed = new List<string>();
        var both = new Hotkey(ModifierKeys.None, Typed, Holding);
        hotkeys.Replace([(both with { Held = Key.None }, () => pressed.Add("solo")), (both, () => pressed.Add("insieme"))]);

        hotkeys.KeyChanged(Holding, down: true);
        hotkeys.KeyChanged(Typed, down: true);
        Press(window, both);

        Assert.Equal(["insieme"], pressed);
    });

    [Fact]
    public void Ascolta_la_tastiera_solo_se_serve() => OnUiThread(() =>
    {
        using var window = NewWindow();
        using var hotkeys = new Hotkeys(window.Handle);

        hotkeys.Replace([(First, () => { })]);
        Assert.Equal(0, Listening());
        hotkeys.Replace([(First, () => { }), (Chord, () => { })]);
        Assert.Equal(1, Listening());
        hotkeys.Replace([]);
        Assert.Equal(0, Listening());

        static int Listening()
        {
            var count = 0u;
            GetRegisteredRawInputDevices(0, ref count, IntPtr.Size == 8 ? 16u : 12u);
            return (int)count;
        }
    });

    [Theory]
    [InlineData(Key.D2, ModifierKeys.Alt, "Alt+2")]
    [InlineData(Key.F9, ModifierKeys.None, "F9")]
    [InlineData(Key.D2, ModifierKeys.None, "2")]
    [InlineData(Key.Tab, ModifierKeys.None, "Alt+1")] // deve continuare a passare al campo dopo
    public void Il_campo_prende_la_combinazione_premuta(Key key, ModifierKeys modifiers, string expected) => OnUiThread(() =>
    {
        using var window = NewWindow();
        var box = new HotkeyBox { Hotkey = new Hotkey(ModifierKeys.Alt, Key.D1) };
        window.RootVisual = box;

        var e = new KeyEventArgs(new FakeKeyboard(modifiers), window, 0, key) { RoutedEvent = Keyboard.PreviewKeyDownEvent };
        // Con Alt premuto WPF riporta Key.System e tiene da parte il tasto vero.
        if (modifiers == ModifierKeys.Alt)
            typeof(KeyEventArgs).GetMethod("MarkSystem", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(e, null);
        box.RaiseEvent(e);

        Assert.Equal(expected, box.Text);
        Assert.Equal(expected != "Alt+1", e.Handled);
    });

    [Fact]
    public void Il_campo_prende_due_tasti_premuti_insieme() => OnUiThread(() =>
    {
        using var window = NewWindow();
        var box = new HotkeyBox();
        window.RootVisual = box;
        string Hit(Key key, params Key[] down)
        {
            box.RaiseEvent(new KeyEventArgs(new FakeKeyboard(ModifierKeys.None, down), window, 0, key) { RoutedEvent = Keyboard.PreviewKeyDownEvent });
            return box.Text;
        }

        Assert.Equal("V", Hit(Key.V, Key.V));
        Assert.Equal("V", Hit(Key.V, Key.V)); // tenendolo premuto si ripete
        Assert.Equal("V+1", Hit(Key.D1, Key.V, Key.D1));
        Assert.Equal("V+2", Hit(Key.D2, Key.V, Key.D2)); // V è ancora giù: si può cambiare idea
        Assert.Equal("3", Hit(Key.D3, Key.D3)); // lasciato V, si riparte
    });

    sealed class FakeKeyboard(ModifierKeys modifiers, params Key[] down) : KeyboardDevice(InputManager.Current)
    {
        protected override KeyStates GetKeyStatesFromSystem(Key key) =>
            key == Key.LeftAlt && modifiers == ModifierKeys.Alt || down.Contains(key) ? KeyStates.Down : KeyStates.None;
    }

    static HwndSource NewWindow() => new(new HwndSourceParameters("prova") { WindowStyle = 0 });

    // Il messaggio che Windows manda quando si preme la combinazione: niente tasti simulati.
    static void Press(HwndSource window, Hotkey hotkey) => SendMessage(window.Handle, 0x0312, 0,
        (nint)((hotkey.NativeModifiers & 0xFF) | (uint)KeyInterop.VirtualKeyFromKey(hotkey.Key) << 16));

    static bool IsFree(Hotkey hotkey) =>
        RegisterHotKey(0, 1, hotkey.NativeModifiers, hotkey.VirtualKey) && UnregisterHotKey(0, 1);

    [DllImport("user32.dll")]
    static extern nint SendMessage(nint window, uint message, nint wParam, nint lParam);

    [DllImport("user32.dll")]
    static extern bool RegisterHotKey(nint window, int id, uint modifiers, uint virtualKey);

    [DllImport("user32.dll")]
    static extern bool UnregisterHotKey(nint window, int id);

    [DllImport("user32.dll")]
    static extern uint GetRegisteredRawInputDevices(nint devices, ref uint count, uint size);

    static void OnUiThread(Action test)
    {
        Exception? failure = null;
        var thread = new Thread(() => failure = Record.Exception(test));
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure is not null) throw failure;
    }
}
