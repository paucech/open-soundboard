using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using System.Windows.Input;
using System.Windows.Interop;

namespace OpenSoundboard;

/// Held è un tasto normale da tenere premuto, come la V di V+1. Key.None se non serve.
public readonly record struct Hotkey(ModifierKeys Modifiers, Key Key, Key Held = Key.None)
{
    /// Per RegisterHotKey: i modificatori di WPF hanno già i valori giusti, più MOD_NOREPEAT.
    [JsonIgnore] public uint NativeModifiers => (uint)Modifiers | 0x4000;
    [JsonIgnore] public uint VirtualKey => (uint)KeyInterop.VirtualKeyFromKey(Key);

    [JsonIgnore] public bool IsAllowed => Key switch
    {
        Key.F4 when Modifiers == ModifierKeys.Alt => false,
        Key.LWin or Key.RWin or (>= Key.LeftShift and <= Key.RightAlt) or Key.ImeProcessed => false,
        Key.Tab => Held != Key.None && Modifiers == ModifierKeys.None,
        Key.Enter or Key.Escape => !IsTyped, // da soli confermano e chiudono le finestre
        _ => VirtualKey != 0,
    };

    /// Un tasto che da solo serve per scrivere. Quelli funzione no.
    [JsonIgnore] public bool IsTyped =>
        Held == Key.None && (Modifiers & ~ModifierKeys.Shift) == 0 && Key is < Key.F1 or > Key.F24;

    /// Windows non dà queste combinazioni ai programmi: bisogna ascoltare la tastiera.
    [JsonIgnore] public bool NeedsListening => IsTyped || Held != Key.None;

    /// Cosa cambia fuori dalla soundboard. Vuota se non cambia niente.
    [JsonIgnore] public string Note => IsTyped ? $"{this} parte anche mentre scrivi." : Held != Key.None ? $"{Name(Held)} arriva anche al gioco." : "";

    /// In gioco si cammina e ci si abbassa con Maiusc e Ctrl: con i tasti normali non contano.
    public bool Matches(ModifierKeys pressed) => pressed == Modifiers || NeedsListening
        && (pressed & Modifiers) == Modifiers && (pressed & ~Modifiers & ~(ModifierKeys.Shift | ModifierKeys.Control)) == 0;

    public override string ToString() => Prefix + Name(Key);

    /// Quello che si tiene premuto, "V+" o "Alt+".
    [JsonIgnore] public string Prefix =>
        (Modifiers.HasFlag(ModifierKeys.Control) ? "Ctrl+" : "") +
        (Modifiers.HasFlag(ModifierKeys.Alt) ? "Alt+" : "") +
        (Modifiers.HasFlag(ModifierKeys.Shift) ? "Shift+" : "") +
        (Modifiers.HasFlag(ModifierKeys.Windows) ? "Win+" : "") +
        (Held == Key.None ? "" : Name(Held) + "+");

    /// Il prefisso più usato, da scrivere una volta sola. Vuoto se qualcuno non ne ha: "F9" sotto "V+" sembrerebbe "V+F9".
    public static string SharedPrefix(IEnumerable<Hotkey> keys)
    {
        var prefixes = keys.Select(key => key.Prefix).ToList();
        return prefixes.Contains("") ? "" : prefixes.GroupBy(prefix => prefix).MaxBy(same => same.Count())?.Key ?? "";
    }

    static string Name(Key key)
    {
        switch (key)
        {
            case >= Key.NumPad0 and <= Key.NumPad9: return $"Num{key - Key.NumPad0}";
            case Key.Space: return "Spazio";
            case Key.Enter: return "Invio";
            case Key.CapsLock: return "Bloc Maiusc";
            case Key.PageUp: return "Pag su";
            case Key.PageDown: return "Pag giù";
            case Key.Left: return "←";
            case Key.Up: return "↑";
            case Key.Right: return "→";
            case Key.Down: return "↓";
        }
        // Il carattere stampato sul tasto, secondo la tastiera in uso (2 = MAPVK_VK_TO_CHAR).
        var printed = (char)MapVirtualKey((uint)KeyInterop.VirtualKeyFromKey(key), 2);
        return key is >= Key.Multiply and <= Key.Divide ? $"Num{printed}" : printed > ' ' ? printed.ToString() : key.ToString();
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern uint MapVirtualKey(uint code, uint mapType);
}

/// Tasti rapidi che funzionano anche in gioco. Le combinazioni con Ctrl, Alt e Win e i tasti funzione li dà Windows, con RegisterHotKey.
/// V+1, o K da solo, Windows non li conosce: per quelli si ascolta la tastiera. Niente hook e niente tasti simulati.
public sealed class Hotkeys : IDisposable
{
    const int WmHotkey = 0x0312, WmInput = 0x00FF;

    readonly HwndSource window;
    readonly Func<Key, bool> isDown;
    readonly HashSet<Key> pressed = []; // solo i tasti che servono alle combinazioni: gli altri non si guardano
    List<(Hotkey Key, Action Run)> all = [];
    bool listening;
    int registered, always; // prima quelli che valgono sempre, poi quelli che valgono finché un tasto è tenuto premuto

    public Hotkeys(IntPtr hwnd, Func<Key, bool>? isDown = null)
    {
        this.isDown = isDown ?? (key => GetAsyncKeyState(KeyInterop.VirtualKeyFromKey(key)) < 0);
        window = HwndSource.FromHwnd(hwnd);
        window.AddHook(OnMessage);
    }

    /// Sostituisce tutti i tasti e restituisce quelli già usati da un altro programma.
    public IReadOnlyList<Hotkey> Replace(IEnumerable<(Hotkey Key, Action Run)> hotkeys)
    {
        Unregister(0);
        all = [.. hotkeys];
        var refused = all.Select(h => h.Key).Where(key => !key.NeedsListening && !Register(key)).ToList();
        always = registered;
        if (!Listen(all.Exists(h => h.Key.NeedsListening))) refused.AddRange(all.Select(h => h.Key).Where(key => key.NeedsListening));
        RegisterHeld(); // il gruppo si può cambiare senza lasciare il tasto
        return refused;
    }

    public void Dispose()
    {
        Replace([]);
        window.RemoveHook(OnMessage);
    }

    bool Register(Hotkey hotkey)
    {
        if (!RegisterHotKey(window.Handle, registered, hotkey.NativeModifiers, hotkey.VirtualKey)) return false;
        registered++;
        return true;
    }

    void Unregister(int downTo)
    {
        while (registered > downTo) UnregisterHotKey(window.Handle, --registered);
    }

    /// Finché V è premuto, 1 è della soundboard: al gioco non arriva, e non cambia arma. Appena si lascia torna di tutti.
    void RegisterHeld()
    {
        Unregister(always);
        foreach (var (hotkey, _) in all.Where(h => pressed.Contains(h.Key.Held)))
            foreach (var extra in new[] { ModifierKeys.None, ModifierKeys.Shift, ModifierKeys.Control, ModifierKeys.Shift | ModifierKeys.Control })
                Register(hotkey with { Modifiers = hotkey.Modifiers | extra });
    }

    public void KeyChanged(Key key, bool down)
    {
        if (!down)
        {
            if (pressed.Remove(key)) RegisterHeld();
        }
        else if (all.Exists(h => h.Key.Held == key || h.Key.IsTyped && h.Key.Key == key) && pressed.Add(key)) // tenuto premuto, si ripete
        {
            RegisterHeld();
            if (Find(key, PressedModifiers()) is { Key.IsTyped: true } typed) typed.Run();
        }
    }

    (Hotkey Key, Action Run)? Find(Key key, ModifierKeys modifiers) => all
        .Where(h => h.Key.Key == key && h.Key.Matches(modifiers) && (h.Key.Held == Key.None || pressed.Contains(h.Key.Held)))
        .OrderByDescending(h => h.Key.Held != Key.None).ThenByDescending(h => h.Key.Modifiers == modifiers)
        .Select(h => ((Hotkey, Action)?)h).FirstOrDefault();

    ModifierKeys PressedModifiers() =>
        (isDown(Key.LeftShift) || isDown(Key.RightShift) ? ModifierKeys.Shift : 0) |
        (isDown(Key.LeftCtrl) || isDown(Key.RightCtrl) ? ModifierKeys.Control : 0) |
        (isDown(Key.LeftAlt) || isDown(Key.RightAlt) ? ModifierKeys.Alt : 0) |
        (isDown(Key.LWin) || isDown(Key.RWin) ? ModifierKeys.Windows : 0);

    IntPtr OnMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        // Conta la combinazione premuta, non l'id: un tasto premuto mentre si cambia gruppo vale per il gruppo nuovo.
        if (message == WmHotkey && Find(KeyInterop.KeyFromVirtualKey((int)((uint)lParam >> 16)), (ModifierKeys)((uint)lParam & 0xFFFF)) is { } found)
        {
            handled = true;
            found.Run();
            // Se il rilascio si è perso, per esempio bloccando il PC, il secondo tasto non deve restare preso.
            if (found.Key.Held != Key.None && !isDown(found.Key.Held)) KeyChanged(found.Key.Held, down: false);
        }
        else if (message == WmInput)
        {
            var size = (uint)Marshal.SizeOf<KeyboardInput>();
            // 0x10000003 = RID_INPUT; tipo 1 = tastiera; nei Flags il primo bit dice che il tasto è stato lasciato.
            if (GetRawInputData(lParam, 0x10000003, out var input, ref size, (uint)(8 + 2 * IntPtr.Size)) != uint.MaxValue && input.Type == 1)
                KeyChanged(KeyInterop.KeyFromVirtualKey(input.VirtualKey), down: (input.Flags & 1) == 0);
        }
        return IntPtr.Zero;
    }

    bool Listen(bool on)
    {
        if (!on) pressed.Clear();
        if (on == listening) return true;
        // Pagina 1, uso 6: le tastiere. 0x100 = RIDEV_INPUTSINK, anche con il gioco in primo piano; 1 = RIDEV_REMOVE, basta.
        var keyboards = new InputDevice { Page = 1, Usage = 6, Flags = on ? 0x100u : 1u, Window = on ? window.Handle : 0 };
        if (!RegisterRawInputDevices(in keyboards, 1, (uint)Marshal.SizeOf<InputDevice>())) return false;
        listening = on;
        return true;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct InputDevice
    {
        public ushort Page, Usage;
        public uint Flags;
        public IntPtr Window;
    }

    /// RAWINPUT, quando viene da una tastiera.
    [StructLayout(LayoutKind.Sequential)]
    struct KeyboardInput
    {
        public uint Type, Size;
        public IntPtr Device, WParam;
        public ushort MakeCode, Flags, Reserved, VirtualKey;
        public uint Message, ExtraInformation;
    }

    [DllImport("user32.dll")]
    static extern bool RegisterHotKey(IntPtr hwnd, int id, uint modifiers, uint virtualKey);

    [DllImport("user32.dll")]
    static extern bool UnregisterHotKey(IntPtr hwnd, int id);

    [DllImport("user32.dll")]
    static extern bool RegisterRawInputDevices(in InputDevice devices, uint count, uint size);

    [DllImport("user32.dll")]
    static extern uint GetRawInputData(IntPtr input, uint command, out KeyboardInput data, ref uint size, uint headerSize);

    [DllImport("user32.dll")]
    static extern short GetAsyncKeyState(int virtualKey);
}
