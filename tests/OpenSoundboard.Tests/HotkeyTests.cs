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
    public void Si_legge_come_sulla_tastiera(ModifierKeys modifiers, Key key, string text) =>
        Assert.Equal(text, new Hotkey(modifiers, key).ToString());

    [Theory]
    [InlineData(ModifierKeys.Alt, 0x4001u)]
    [InlineData(ModifierKeys.Control | ModifierKeys.Alt, 0x4003u)]
    [InlineData(ModifierKeys.Shift | ModifierKeys.Windows, 0x400Cu)]
    public void Tenuto_premuto_non_si_ripete(ModifierKeys modifiers, uint native) => // 0x4000 = MOD_NOREPEAT
        Assert.Equal(native, new Hotkey(modifiers, Key.D1).NativeModifiers);

    [Theory]
    [InlineData(ModifierKeys.Alt, Key.D1, true)]
    [InlineData(ModifierKeys.None, Key.F5, true)]
    [InlineData(ModifierKeys.Shift, Key.F5, true)]
    [InlineData(ModifierKeys.None, Key.A, false)]
    [InlineData(ModifierKeys.Shift, Key.A, false)] // bloccherebbe la A maiuscola in tutti i programmi
    [InlineData(ModifierKeys.Alt, Key.F4, false)]
    [InlineData(ModifierKeys.Alt, Key.Tab, false)]
    [InlineData(ModifierKeys.Alt, Key.LeftAlt, false)]
    [InlineData(ModifierKeys.Control, Key.RightCtrl, false)]
    [InlineData(ModifierKeys.Alt, Key.None, false)]
    public void Accetta_solo_combinazioni_che_non_disturbano(ModifierKeys modifiers, Key key, bool allowed) =>
        Assert.Equal(allowed, new Hotkey(modifiers, key).IsAllowed);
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

    [Theory]
    [InlineData(Key.D2, ModifierKeys.Alt, "Alt+2")]
    [InlineData(Key.F9, ModifierKeys.None, "F9")]
    [InlineData(Key.D2, ModifierKeys.None, "Alt+1")] // da solo serve per scrivere: resta quello di prima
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

    sealed class FakeKeyboard(ModifierKeys modifiers) : KeyboardDevice(InputManager.Current)
    {
        protected override KeyStates GetKeyStatesFromSystem(Key key) =>
            key == Key.LeftAlt && modifiers == ModifierKeys.Alt ? KeyStates.Down : KeyStates.None;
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
