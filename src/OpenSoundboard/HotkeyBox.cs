using System.Windows.Controls;
using System.Windows.Input;

namespace OpenSoundboard;

/// Un campo in cui la combinazione si preme invece di scriverla.
public class HotkeyBox : TextBox
{
    public const string Help = "Premi insieme i tasti che vuoi: Alt+1, V+1, F5, o anche uno solo.";

    Key first; // il primo dei tasti normali premuti insieme: la V di V+1

    public HotkeyBox()
    {
        SetResourceReference(StyleProperty, typeof(TextBox)); // lo stile del tema non arriva da solo a chi deriva da TextBox
        IsReadOnly = true;
    }

    public Hotkey? Hotkey
    {
        get;
        set
        {
            field = value;
            Text = value?.ToString() ?? "Nessuno";
        }
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        var key = e.Key switch
        {
            Key.System => e.SystemKey,
            Key.DeadCharProcessed => e.DeadCharProcessedKey, // gli accenti da comporre delle tastiere internazionali
            _ => e.Key,
        };
        var holding = first != Key.None && first != key && e.KeyboardDevice.IsKeyDown(first);
        var pressed = new Hotkey(e.KeyboardDevice.Modifiers, key, holding ? first : Key.None);
        // Gli altri tasti proseguono: Tab, Invio ed Esc devono fare il loro solito lavoro.
        if (pressed.IsAllowed)
        {
            if (!holding) first = key;
            Hotkey = pressed;
            e.Handled = true;
        }
        base.OnPreviewKeyDown(e);
    }
}
