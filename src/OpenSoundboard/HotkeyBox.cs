using System.Windows.Controls;
using System.Windows.Input;

namespace OpenSoundboard;

/// Un campo in cui la combinazione si preme invece di scriverla.
public class HotkeyBox : TextBox
{
    public const string Help = "Premi la nuova combinazione: Ctrl o Alt con un altro tasto, oppure un tasto da F1 in su.";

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
        var pressed = new Hotkey(e.KeyboardDevice.Modifiers, e.Key == Key.System ? e.SystemKey : e.Key);
        // Gli altri tasti proseguono: Tab, Invio ed Esc devono fare il loro solito lavoro.
        if (pressed.IsAllowed)
        {
            Hotkey = pressed;
            e.Handled = true;
        }
        base.OnPreviewKeyDown(e);
    }
}
