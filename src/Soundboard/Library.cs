using System.Windows.Input;

namespace Soundboard;

/// Le regole su gruppi e tasti: un tasto è unico dentro il suo gruppo, e quello che cambia gruppo lo è ovunque.
public static class Library
{
    /// Le file di tasti, come sono sulla tastiera: 1-9 e 0, le stesse sul tastierino, F1-F24.
    static readonly Key[][] Rows =
    [
        [.. Enumerable.Range((int)Key.D1, 9).Append((int)Key.D0).Select(k => (Key)k)],
        [.. Enumerable.Range((int)Key.NumPad1, 9).Append((int)Key.NumPad0).Select(k => (Key)k)],
        [.. Enumerable.Range((int)Key.F1, 24).Select(k => (Key)k)],
    ];

    public static void NextGroup(AppConfig config) =>
        config.ActiveGroup = (config.ActiveGroup + 1) % config.Groups.Count;

    /// I tasti dei suoni di un gruppo, in ordine: dal primo in poi lungo la fila, saltando quello che cambia gruppo.
    public static List<Hotkey> SoundKeys(Hotkey first, int count, Hotkey nextGroup) =>
        [.. (Rows.FirstOrDefault(row => row.Contains(first.Key)) ?? []).SkipWhile(key => key != first.Key)
            .Select(key => first with { Key = key }).Where(key => key.IsAllowed && key != nextGroup).Take(count)];

    static List<Hotkey> SoundKeys(AppConfig config) => SoundKeys(config.FirstHotkey, config.SoundsPerGroup, config.NextGroupHotkey);

    /// Cambia i tasti in tutti i gruppi. Ogni suono tiene il suo posto nella fila, e chi non aveva un tasto ne prende uno libero.
    /// Quelli scelti a mano, fuori dalla fila, non si toccano.
    public static void ChangeKeys(AppConfig config, Hotkey first, int count, Hotkey nextGroup)
    {
        var before = SoundKeys(config);
        (config.FirstHotkey, config.SoundsPerGroup, config.NextGroupHotkey) = (first, count, nextGroup);
        var after = SoundKeys(config);
        if (after.SequenceEqual(before)) return;

        foreach (var group in config.Groups)
        {
            var places = group.Sounds.Select(s => (Sound: s, Place: s.Hotkey is { } key ? before.IndexOf(key) : -1)).Where(p => p.Place >= 0).ToList();
            foreach (var (sound, _) in places) sound.Hotkey = null;
            foreach (var (sound, place) in places)
                if (place < after.Count && IsFree(config, group, after[place], except: null)) sound.Hotkey = after[place];
            foreach (var sound in group.Sounds) sound.Hotkey ??= FirstFreeHotkey(config, group);
        }
    }

    /// Finiti i tasti della fila, si usa il clic.
    public static Hotkey? FirstFreeHotkey(AppConfig config, SoundGroup group) =>
        SoundKeys(config).Where(key => IsFree(config, group, key, except: null)).Select(key => (Hotkey?)key).FirstOrDefault();

    public static bool IsFree(AppConfig config, SoundGroup group, Hotkey hotkey, SoundItem? except) =>
        hotkey != config.NextGroupHotkey && !group.Sounds.Any(s => s != except && s.Hotkey == hotkey);

    /// I tasti della fila vanno bene: ChangeKeys la sposta e li lascia liberi.
    public static bool IsFreeForNextGroup(AppConfig config, Hotkey hotkey) =>
        SoundKeys(config).Contains(hotkey) || !config.Groups.Any(g => g.Sounds.Any(s => s.Hotkey == hotkey));

    public static void MoveSound(AppConfig config, SoundItem item, SoundGroup from, SoundGroup to)
    {
        from.Sounds.Remove(item);
        if (item.Hotkey is { } hotkey && !IsFree(config, to, hotkey, except: null))
            item.Hotkey = FirstFreeHotkey(config, to);
        to.Sounds.Add(item);
    }

    /// Rimette un suono eliminato dov'era. Se intanto il suo tasto è stato preso, ne riceve un altro.
    public static void RestoreSound(AppConfig config, SoundItem item, SoundGroup group, int index)
    {
        if (item.Hotkey is { } hotkey && !IsFree(config, group, hotkey, except: null))
            item.Hotkey = FirstFreeHotkey(config, group);
        group.Sounds.Insert(Math.Min(index, group.Sounds.Count), item);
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
