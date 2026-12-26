using System.Windows.Input;

namespace Soundboard;

/// Le regole su gruppi e tasti: un tasto è unico dentro il suo gruppo, e quello che cambia gruppo lo è ovunque.
public static class Library
{
    public static void NextGroup(AppConfig config) =>
        config.ActiveGroup = (config.ActiveGroup + 1) % config.Groups.Count;

    /// Il primo tra Alt+1 e Alt+5; dal sesto suono in poi si usa il clic.
    public static Hotkey? FirstFreeHotkey(AppConfig config, SoundGroup group)
    {
        for (var key = Key.D1; key <= Key.D5; key++)
        {
            var hotkey = new Hotkey(ModifierKeys.Alt, key);
            if (IsFree(config, group, hotkey, except: null)) return hotkey;
        }
        return null;
    }

    public static bool IsFree(AppConfig config, SoundGroup group, Hotkey hotkey, SoundItem? except) =>
        hotkey != config.NextGroupHotkey && !group.Sounds.Any(s => s != except && s.Hotkey == hotkey);

    public static bool IsFreeForNextGroup(AppConfig config, Hotkey hotkey) =>
        !config.Groups.Any(g => g.Sounds.Any(s => s.Hotkey == hotkey));

    public static void MoveSound(AppConfig config, SoundItem item, SoundGroup from, SoundGroup to)
    {
        from.Sounds.Remove(item);
        if (item.Hotkey is { } hotkey && !IsFree(config, to, hotkey, except: null))
            item.Hotkey = FirstFreeHotkey(config, to);
        to.Sounds.Add(item);
    }

    public static void MoveGroup(AppConfig config, int index, int delta)
    {
        var target = index + delta;
        if (target < 0 || target >= config.Groups.Count) return;
        var active = config.Active;
        (config.Groups[index], config.Groups[target]) = (config.Groups[target], config.Groups[index]);
        config.ActiveGroup = config.Groups.IndexOf(active);
    }

    /// Falso se è l'unico gruppo rimasto: quello non si elimina.
    public static bool DeleteGroup(AppConfig config, int index)
    {
        if (config.Groups.Count == 1) return false;
        var active = config.Active;
        config.Groups.RemoveAt(index);
        var stillThere = config.Groups.IndexOf(active);
        config.ActiveGroup = stillThere >= 0 ? stillThere : Math.Min(index, config.Groups.Count - 1);
        return true;
    }
}
