using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using System.Windows.Input;
using System.Windows.Interop;

namespace OpenSoundboard;

public readonly record struct Hotkey(ModifierKeys Modifiers, Key Key)
{
    /// Per RegisterHotKey: i modificatori di WPF hanno già i valori giusti, più MOD_NOREPEAT.
    [JsonIgnore] public uint NativeModifiers => (uint)Modifiers | 0x4000;
    [JsonIgnore] public uint VirtualKey => (uint)KeyInterop.VirtualKeyFromKey(Key);

    /// Da soli valgono solo i tasti funzione: gli altri, anche con Maiusc, servono per scrivere.
    [JsonIgnore] public bool IsAllowed => Key switch
    {
        Key.F4 when Modifiers == ModifierKeys.Alt => false,
        >= Key.F1 and <= Key.F24 => true,
        Key.Tab or Key.LWin or Key.RWin or (>= Key.LeftShift and <= Key.RightAlt) => false,
        _ => VirtualKey != 0 && (Modifiers & ~ModifierKeys.Shift) != 0,
    };

    public override string ToString() =>
        (Modifiers.HasFlag(ModifierKeys.Control) ? "Ctrl+" : "") +
        (Modifiers.HasFlag(ModifierKeys.Alt) ? "Alt+" : "") +
        (Modifiers.HasFlag(ModifierKeys.Shift) ? "Shift+" : "") +
        (Modifiers.HasFlag(ModifierKeys.Windows) ? "Win+" : "") +
        KeyName();

    string KeyName()
    {
        if (Key is >= Key.NumPad0 and <= Key.NumPad9) return $"Num{Key - Key.NumPad0}";
        // Il carattere stampato sul tasto, secondo la tastiera in uso (2 = MAPVK_VK_TO_CHAR).
        var printed = (char)MapVirtualKey(VirtualKey, 2);
        return printed > ' ' ? printed.ToString() : Key.ToString();
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern uint MapVirtualKey(uint code, uint mapType);
}

/// Tasti rapidi che funzionano anche in gioco. Solo RegisterHotKey: niente hook e niente tasti simulati.
public sealed class Hotkeys : IDisposable
{
    const int WmHotkey = 0x0312;

    readonly HwndSource window;
    readonly Dictionary<(uint Modifiers, uint Key), Action> actions = [];
    int registered;

    public Hotkeys(IntPtr hwnd)
    {
        window = HwndSource.FromHwnd(hwnd);
        window.AddHook(OnMessage);
    }

    /// Sostituisce tutti i tasti e restituisce quelli già usati da un altro programma.
    public IReadOnlyList<Hotkey> Replace(IEnumerable<(Hotkey Key, Action Run)> all)
    {
        Clear();
        var refused = new List<Hotkey>();
        foreach (var (hotkey, run) in all)
        {
            if (RegisterHotKey(window.Handle, registered, hotkey.NativeModifiers, hotkey.VirtualKey))
            {
                registered++;
                actions[((uint)hotkey.Modifiers, hotkey.VirtualKey)] = run;
            }
            else refused.Add(hotkey);
        }
        return refused;
    }

    public void Dispose()
    {
        Clear();
        window.RemoveHook(OnMessage);
    }

    void Clear()
    {
        while (registered > 0) UnregisterHotKey(window.Handle, --registered);
        actions.Clear();
    }

    IntPtr OnMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        // Conta la combinazione premuta, non l'id: un tasto premuto mentre si cambia gruppo vale per il gruppo nuovo.
        if (message == WmHotkey && actions.TryGetValue(((uint)lParam & 0xFFFF, (uint)lParam >> 16), out var run))
        {
            handled = true;
            run();
        }
        return IntPtr.Zero;
    }

    [DllImport("user32.dll")]
    static extern bool RegisterHotKey(IntPtr hwnd, int id, uint modifiers, uint virtualKey);

    [DllImport("user32.dll")]
    static extern bool UnregisterHotKey(IntPtr hwnd, int id);
}
