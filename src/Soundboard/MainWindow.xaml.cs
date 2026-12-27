using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;

namespace Soundboard;

/// Quello che si legge su un pad.
public record PadView(string? Emoji, string Name, string Key, bool KeyRefused);

public partial class MainWindow : Window
{
    readonly ConfigStore store;
    readonly AudioImport import;
    readonly AppConfig config;
    readonly Player player = new(Devices.Open);
    readonly GroupVoice voice = new(Devices.Open);
    readonly Microphone microphone = new(Devices.ListenedMicrophone, Devices.MuteListened, Devices.Capture, Devices.Open);
    string? guarded; // l'uscita su cui la guardia ridarà la voce
    readonly Dictionary<Guid, Button> pads = [];
    Hotkeys? hotkeys; // ha bisogno della finestra: nasce in OnSourceInitialized
    IReadOnlyList<Hotkey> refused = [];
    string? notice;

    public MainWindow(string folder)
    {
        InitializeComponent();
        Application.Current.DispatcherUnhandledException += (_, e) =>
        {
            Warn($"Qualcosa non ha funzionato: {e.Exception.Message}");
            e.Handled = true;
        };

        store = new ConfigStore(folder);
        import = new AudioImport(folder);
        (config, var setAside) = store.Load();
        MySlider.Value = player.MyVolume = config.MyVolume;
        FriendsSlider.Value = player.FriendsVolume = config.FriendsVolume;
        player.PlayingChanged += ShowPlaying;
        player.OutputFailed += OutputFailed;
        microphone.ProblemChanged += () => Dispatcher.BeginInvoke(ShowWarnings);
        Warn(setAside is null ? null : $"Le impostazioni erano rovinate e sono ripartite da zero. Il vecchio file è {setAside}");
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        hotkeys = new Hotkeys(new WindowInteropHelper(this).Handle);
        Closing += (_, _) =>
        {
            microphone.Dispose();
            hotkeys.Dispose();
            player.Dispose();
            voice.Dispose();
        };
        // Spegnendo il PC, Windows può chiudere il programma prima di Closing: la voce va ridata prima di rispondergli.
        Application.Current.SessionEnding += (_, _) => microphone.Dispose();
        Refresh();
        microphone.Start();
    }

    // --- Suoni

    void Play(SoundItem item)
    {
        if (notice is not null) Warn(null);
        FindOutputs();
        var path = import.ReadyPath(item);
        if (File.Exists(path)) player.Toggle(item.Id, path);
        else Warn($"Manca il file di «{item.Name}»: eliminalo e aggiungilo di nuovo.");
    }

    async Task AddFiles(IEnumerable<string> files)
    {
        var group = config.Active;
        var failed = new List<string>();
        IsEnabled = false;
        try
        {
            foreach (var file in files)
            {
                var name = Path.GetFileName(file);
                Title = $"Soundboard - aggiungo {name}…";
                SoundItem item;
                try
                {
                    if (!AudioImport.IsSupported(file)) throw new NotSupportedException();
                    item = await Task.Run(() => import.Add(file));
                }
                catch (Exception)
                {
                    failed.Add(name);
                    continue;
                }
                item.Color = Palette.Colors[group.Sounds.Count % Palette.Colors.Length].Value;
                if (item.EndSeconds > AudioImport.LongSoundSeconds && !Trim(item))
                {
                    import.Delete(item);
                    continue;
                }
                item.Hotkey = Library.FirstFreeHotkey(config, group);
                group.Sounds.Add(item);
                Changed();
            }
        }
        finally
        {
            IsEnabled = true;
            Title = "Soundboard";
        }
        Warn(failed.Count == 0 ? null : $"Non riesco ad aprire {string.Join(", ", failed)}. Servono file MP3, WAV, M4A o MP4 con dell'audio.");
    }

    void EditSound(SoundGroup group, SoundItem item) => OpenDialog(new EditSoundWindow(config, group, item));

    void TrimSound(SoundItem item)
    {
        if (File.Exists(import.OriginalPath(item))) Trim(item);
        else Warn($"Manca il file originale di «{item.Name}»: per tagliarlo eliminalo e aggiungilo di nuovo.");
    }

    bool Trim(SoundItem item) => OpenDialog(new TrimWindow(import, item, player.HeadphonesId, player.MyVolume));

    void MoveSound(SoundItem item, SoundGroup from, SoundGroup to)
    {
        Library.MoveSound(config, item, from, to);
        Changed();
    }

    void DeleteSound(SoundGroup group, SoundItem item)
    {
        if (!Confirm($"Eliminare «{item.Name}»?")) return;
        if (player.PlayingId == item.Id) player.Stop();
        group.Sounds.Remove(item);
        Changed();
        import.Delete(item);
    }

    void Window_DragOver(object sender, DragEventArgs e)
    {
        // Sempre una copia: con "sposta" Esplora file toglierebbe l'originale.
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    async void Window_Drop(object sender, DragEventArgs e)
    {
        Window_DragOver(sender, e);
        if (e.Data.GetData(DataFormats.FileDrop) is string[] files) await AddFiles(files);
    }

    async void ChooseFiles_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Multiselect = true, Filter = "Audio e video|*.mp3;*.wav;*.m4a;*.mp4" };
        if (dialog.ShowDialog(this) == true) await AddFiles(dialog.FileNames);
    }

    // --- Gruppi

    void OpenGroup(int index)
    {
        config.ActiveGroup = index;
        Changed();
    }

    /// Con il tasto rapido, quindi di solito senza vedere la finestra: il nome si sente in cuffia.
    void NextGroup()
    {
        Library.NextGroup(config);
        Changed();
        FindOutputs();
        voice.Volume = player.MyVolume;
        voice.Say(config.Active.Name);
    }

    void NewGroup_Click(object sender, RoutedEventArgs e)
    {
        if (NameWindow.Ask(this, "Nuovo gruppo") is not { } name) return;
        config.Groups.Add(new SoundGroup { Name = name });
        OpenGroup(config.Groups.Count - 1);
    }

    void RenameGroup(SoundGroup group)
    {
        if (NameWindow.Ask(this, "Rinomina gruppo", group.Name) is not { } name) return;
        group.Name = name;
        Changed();
    }

    void MoveGroup(int index, int delta)
    {
        Library.MoveGroup(config, index, delta);
        Changed();
    }

    void DeleteGroup(int index)
    {
        var group = config.Groups[index];
        var content = group.Sounds.Count switch
        {
            0 => "È vuoto.",
            1 => "Perderai il suono che contiene.",
            var count => $"Perderai i {count} suoni che contiene.",
        };
        if (!Confirm($"Eliminare il gruppo «{group.Name}»? {content}")) return;

        player.Stop();
        Library.DeleteGroup(config, index);
        Changed();
        group.Sounds.ForEach(import.Delete);
    }

    bool Confirm(string question) => MessageBox.Show(this, question + "\n\nI tuoi file originali non vengono toccati.", "Soundboard",
        MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes;

    // --- Volumi e impostazioni

    void Volume_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        player.MyVolume = (float)MySlider.Value;
        player.FriendsVolume = (float)FriendsSlider.Value;
    }

    void Volume_Released(object sender, RoutedEventArgs e)
    {
        config.MyVolume = player.MyVolume;
        config.FriendsVolume = player.FriendsVolume;
        store.Save(config);
    }

    void Settings_Click(object sender, RoutedEventArgs e)
    {
        OpenDialog(new SettingsWindow(config, player.HeadphonesId, player.CableId));
        ShowWarnings();
    }

    // --- Avvisi

    void Window_Activated(object sender, EventArgs e) => ShowWarnings();

    void CloseWarning_Click(object sender, RoutedEventArgs e)
    {
        notice = null;
        WarningBar.Visibility = Visibility.Collapsed;
    }

    void Warn(string? message)
    {
        notice = message;
        ShowWarnings();
    }

    void OutputFailed(Output output, string message)
    {
        var id = output == Output.Friends ? player.CableId : player.HeadphonesId;
        var missing = !Devices.List().Any(d => d.Id == id); // in questo caso l'avviso sul dispositivo basta
        Warn(missing ? null : output == Output.Friends
            ? $"Gli amici non hanno sentito il suono: {message}"
            : $"Non riesco a usare le cuffie: {message}");
    }

    void ShowWarnings()
    {
        var devices = FindOutputs();
        CleanMicrophone(config.CleanMicrophone && config.Calibration is not null ? player.CableId : null);

        var lines = new List<string>();
        if (!devices.Any(d => d.Id == player.HeadphonesId)) lines.Add("Cuffie non trovate: scegline altre da Impostazioni.");
        if (!devices.Any(d => d.Id == player.CableId)) lines.Add("Gli amici non sentono i suoni: VB-Cable non trovato.");
        else if (microphone.Problem is { } problem) lines.Add(problem);
        if (notice is not null) lines.Add(notice);
        WarningText.Text = string.Join("\n", lines);
        WarningBar.Visibility = lines.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// Le uscite di adesso. Si guardano a ogni tasto: in partita le cuffie si staccano e si riattaccano senza passare da questa finestra.
    IReadOnlyList<AudioDevice> FindOutputs()
    {
        var devices = Devices.List();
        voice.HeadphonesId = player.HeadphonesId = config.HeadphonesId ?? Devices.GuessHeadphones(devices);
        player.CableId = config.CableId ?? Devices.GuessCable(devices);
        return devices;
    }

    void CleanMicrophone(string? cableId)
    {
        if (cableId is not null && cableId != guarded)
        {
            guarded = cableId;
            App.StartGuard(cableId);
        }
        if (config.Calibration is not null) microphone.Calibration = config.Calibration;
        microphone.OutputId = cableId;
    }

    // --- Schermo e tasti

    /// Finché la finestra è aperta i tasti globali tacciono: scegliendo Alt+1 non deve partire un suono.
    bool OpenDialog(Window dialog)
    {
        player.Stop();
        hotkeys!.Replace([]);
        dialog.Owner = this;
        var saved = dialog.ShowDialog() == true;
        if (saved) Changed();
        else Refresh();
        return saved;
    }

    /// Dopo ogni modifica.
    void Changed()
    {
        Refresh();
        store.Save(config);
    }

    void Refresh()
    {
        refused = hotkeys!.Replace(config.Active.Sounds
            .Where(s => s.Hotkey is not null)
            .Select(s => (s.Hotkey!.Value, (Action)(() => Play(s))))
            .Append((config.NextGroupHotkey, NextGroup)));
        ShowGroups();
        ShowSounds();
    }

    void ShowGroups()
    {
        var hadFocus = GroupsPanel.IsKeyboardFocusWithin;
        GroupsPanel.Children.Clear();
        for (var i = 0; i < config.Groups.Count; i++)
        {
            var (index, group) = (i, config.Groups[i]);
            var tab = new RadioButton
            {
                Style = (Style)FindResource("GroupTab"),
                Content = group.Name,
                IsChecked = index == config.ActiveGroup,
                ContextMenu = new ContextMenu
                {
                    Items =
                    {
                        Entry("Rinomina…", () => RenameGroup(group)),
                        Entry("Sposta a sinistra", () => MoveGroup(index, -1), index > 0),
                        Entry("Sposta a destra", () => MoveGroup(index, +1), index < config.Groups.Count - 1),
                        Entry("Elimina…", () => DeleteGroup(index), config.Groups.Count > 1),
                    },
                },
            };
            tab.Click += (_, _) => OpenGroup(index);
            GroupsPanel.Children.Add(tab);
            if (hadFocus && index == config.ActiveGroup) tab.Focus();
        }

        var add = new Button { Style = (Style)FindResource("GroupTab"), Content = "+ gruppo" };
        add.Click += NewGroup_Click;
        GroupsPanel.Children.Add(add);

        var nextRefused = refused.Contains(config.NextGroupHotkey);
        NextGroupText.Text = nextRefused
            ? $"{config.NextGroupHotkey}: tasto già usato da un altro programma"
            : $"{config.NextGroupHotkey} passa al gruppo dopo";
        NextGroupText.Foreground = (Brush)FindResource(nextRefused ? "Wrong" : "Quiet");
    }

    void ShowSounds()
    {
        var group = config.Active;
        SoundsPanel.Children.Clear();
        pads.Clear();
        foreach (var item in group.Sounds)
        {
            var move = new MenuItem { Header = "Sposta in", IsEnabled = config.Groups.Count > 1 };
            foreach (var other in config.Groups.Where(g => g != group))
                move.Items.Add(Entry(other.Name, () => MoveSound(item, group, other)));

            var isRefused = item.Hotkey is { } key && refused.Contains(key);
            var pad = new Button
            {
                Style = (Style)FindResource("Pad"),
                Background = Palette.Brush(item.Color),
                Content = new PadView(item.Emoji, item.Name, item.Hotkey + (isRefused ? " già usato" : ""), isRefused),
                ContextMenu = new ContextMenu
                {
                    Items =
                    {
                        Entry("Modifica…", () => EditSound(group, item)),
                        Entry("Taglia…", () => TrimSound(item)),
                        move,
                        Entry("Elimina…", () => DeleteSound(group, item)),
                    },
                },
            };
            AutomationProperties.SetName(pad, $"{item.Name} {item.Hotkey}");
            pad.Click += (_, _) => Play(item);
            pads[item.Id] = pad;
            SoundsPanel.Children.Add(pad);
        }

        var tile = new Button { Style = (Style)FindResource("DropTile"), Content = "Trascina qui un file, o fai clic per sceglierlo" };
        tile.Click += ChooseFiles_Click;
        SoundsPanel.Children.Add(tile);
        ShowPlaying();
    }

    void ShowPlaying()
    {
        foreach (var (id, pad) in pads)
        {
            var playing = id == player.PlayingId;
            pad.Tag = playing ? "playing" : null;
            AutomationProperties.SetItemStatus(pad, playing ? "in riproduzione" : "");
        }
    }

    static MenuItem Entry(string text, Action run, bool enabled = true)
    {
        var entry = new MenuItem { Header = text.Replace("_", "__"), IsEnabled = enabled }; // un "_" solo sarebbe una scorciatoia
        entry.Click += (_, _) => run();
        return entry;
    }
}
