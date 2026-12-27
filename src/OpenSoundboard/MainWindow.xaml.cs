using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Win32;

namespace OpenSoundboard;

/// Quello che si vede su un pad. WaveBrush riempie l'onda mentre il suono va.
public record PadView(string? Emoji, string Name, string Key, bool KeyRefused, Geometry? Wave, LinearGradientBrush WaveBrush);

public partial class MainWindow : Window
{
    readonly ConfigStore store;
    readonly AudioImport import;
    readonly AppConfig config;
    readonly Player player = new(Devices.Open);
    readonly GroupVoice voice = new(Devices.Open);
    readonly Microphone microphone = new(Devices.ListenedMicrophone, Devices.MuteListened, Devices.Capture, Devices.Open);
    readonly PhonePanel phone = new(PhonePanel.Address, TimeSpan.FromMinutes(1));
    readonly CancellationTokenSource closed = new();
    string? guarded; // l'uscita su cui la guardia ridarà la voce
    readonly Dictionary<Guid, Button> pads = [];
    readonly Dictionary<Guid, Geometry> waves = [];
    readonly Dictionary<Guid, DateTime> started = [];
    readonly DispatcherTimer undoTime = new() { Interval = TimeSpan.FromSeconds(10) };
    (Action Restore, Action Forget)? removed; // l'ultima cosa eliminata, finché si può annullare
    SoundItem? dragged; // il suono che si sta trascinando
    Hotkeys? hotkeys; // ha bisogno della finestra: nasce in OnSourceInitialized
    OverlayWindow? overlay; // anche lui: la prima finestra che nasce è quella che chiude il programma
    bool quitting;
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
        undoTime.Tick += (_, _) => ForgetRemoved();
        player.OutputFailed += OutputFailed;
        microphone.ProblemChanged += () => Dispatcher.BeginInvoke(ShowWarnings);
        Warn(setAside is null ? null : $"Le impostazioni erano rovinate e sono ripartite da zero. Il vecchio file è {setAside}");
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        hotkeys = new Hotkeys(new WindowInteropHelper(this).Handle);
        overlay = new OverlayWindow();
        var tray = NewTrayIcon();
        Closing += (_, e) =>
        {
            if (!quitting)
            {
                // Con la X i tasti continuano a funzionare: si chiude dall'icona vicino all'orologio.
                e.Cancel = true;
                Hide();
                return;
            }
            tray.Dispose();
            microphone.Dispose();
            hotkeys.Dispose();
            player.Dispose();
            voice.Dispose();
            ForgetRemoved();
            closed.Cancel();
            phone.Dispose();
        };
        // Spegnendo il PC, Windows può chiudere il programma prima di Closing: la voce va ridata prima di rispondergli.
        Application.Current.SessionEnding += (_, _) =>
        {
            quitting = true;
            microphone.Dispose();
        };
        Refresh();
        microphone.Start();
        _ = Remote.Listen(Remote.PipeName, number => Dispatcher.BeginInvoke(() => PlayFromPhone(number)), closed.Token);
    }

    // --- Aperta e in background

    System.Windows.Forms.NotifyIcon NewTrayIcon()
    {
        var menu = new System.Windows.Forms.ContextMenuStrip();
        menu.Items.Add("Apri", null, (_, _) => Open());
        menu.Items.Add("Mostra o nascondi l'overlay", null, (_, _) => ToggleOverlay());
        menu.Items.Add("Chiudi del tutto", null, (_, _) => Quit());
        var icon = new System.Windows.Forms.NotifyIcon
        {
            Text = "Open Soundboard", Icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!), ContextMenuStrip = menu, Visible = true,
        };
        icon.MouseClick += (_, e) =>
        {
            if (e.Button == System.Windows.Forms.MouseButtons.Left) Open();
        };
        return icon;
    }

    public void Open()
    {
        Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
    }

    void Quit()
    {
        quitting = true;
        Close();
    }

    // --- Suoni

    void Play(SoundItem item)
    {
        if (notice is not null) Warn(null);
        FindOutputs();
        var path = import.ReadyPath(item);
        if (File.Exists(path))
        {
            started[item.Id] = DateTime.UtcNow;
            player.Toggle(item.Id, path);
        }
        else Warn($"Manca il file di «{item.Name}»: eliminalo e aggiungilo di nuovo.");
    }

    void PlayFromPhone(int number)
    {
        if (ComponentDispatcher.IsThreadModal) return; // con una finestra aperta tacciono anche i tasti
        if (number == Remote.StopAll) player.Stop();
        else if (Remote.Find(config, number) is { } item) Play(item);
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
                Title = $"Open Soundboard - aggiungo {name}…";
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
            Title = "Open Soundboard";
        }
        Warn(failed.Count == 0 ? null : $"Non riesco ad aprire {string.Join(", ", failed)}. Servono file MP3, WAV, M4A o MP4 con dell'audio.");
    }

    void EditSound(SoundGroup group, SoundItem item) => OpenDialog(new EditSoundWindow(config, group, item));

    void TrimSound(SoundItem item)
    {
        if (File.Exists(import.OriginalPath(item)))
        {
            waves.Remove(item.Id);
            Trim(item);
        }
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
        player.Stop(item.Id);
        var index = group.Sounds.IndexOf(item);
        group.Sounds.Remove(item);
        Changed();
        Removed(item.Name, () => Library.RestoreSound(config, item, group, index), () => import.Delete(item));
    }

    /// Niente domande: per qualche secondo si può annullare, e i file spariscono solo dopo.
    void Removed(string name, Action restore, Action forget)
    {
        ForgetRemoved();
        removed = (restore, forget);
        RemovedText.Text = $"«{name}» eliminato";
        RemovedBar.Visibility = Visibility.Visible;
        undoTime.Start();
    }

    void ForgetRemoved() => EndRemoved()?.Forget();

    void Undo_Click(object sender, RoutedEventArgs e) => Undo();

    void Undo()
    {
        if (EndRemoved() is not { } last) return;
        last.Restore();
        Changed();
    }

    (Action Restore, Action Forget)? EndRemoved()
    {
        var last = removed;
        removed = null;
        undoTime.Stop();
        RemovedBar.Visibility = Visibility.Collapsed;
        return last;
    }

    void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Z && e.KeyboardDevice.Modifiers == ModifierKeys.Control) Undo();
    }

    void Stop_Click(object sender, RoutedEventArgs e) => player.Stop();

    void Window_DragOver(object sender, DragEventArgs e)
    {
        // Di un file sempre una copia: con "sposta" Esplora file toglierebbe l'originale.
        e.Effects = dragged is not null ? DragDropEffects.Move : e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    async void Window_Drop(object sender, DragEventArgs e)
    {
        Window_DragOver(sender, e);
        if (dragged is not null)
        {
            if (!pads.TryGetValue(dragged.Id, out var pad)) return; // intanto si è cambiato gruppo con il tasto
            Library.PlaceSound(config, dragged, config.Active, SoundsPanel.Children.IndexOf(pad));
            Changed();
        }
        else if (e.Data.GetData(DataFormats.FileDrop) is string[] files) await AddFiles(files);
    }

    /// Mentre si trascina gli altri fanno posto: lasciandolo, resta dove lo si vede.
    void Drag(SoundItem item)
    {
        dragged = item;
        pads[item.Id].Opacity = 0.5;
        try
        {
            DragDrop.DoDragDrop(SoundsPanel, new DataObject("Open Soundboard", item.Name), DragDropEffects.Move);
        }
        finally
        {
            dragged = null;
            ShowSounds(); // lasciato fuori dalla finestra, o con Esc, torna dov'era
        }
    }

    void MakeRoom(UIElement over)
    {
        if (dragged is null || !pads.TryGetValue(dragged.Id, out var pad) || pad == over) return;
        var place = SoundsPanel.Children.IndexOf(over);
        SoundsPanel.Children.Remove(pad);
        SoundsPanel.Children.Insert(Math.Min(place, SoundsPanel.Children.Count - 1), pad); // il riquadro per aggiungere resta ultimo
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
    void ChangeGroup(int step)
    {
        Library.ChangeGroup(config, step);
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
        player.Stop();
        Library.DeleteGroup(config, index);
        Changed();
        Removed(group.Name, () =>
        {
            config.ActiveGroup = Math.Min(index, config.Groups.Count);
            config.Groups.Insert(config.ActiveGroup, group);
        }, () => group.Sounds.ForEach(import.Delete));
    }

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
        ForgetRemoved(); // qui i tasti cambiano, e chi è già eliminato resterebbe con i vecchi
        OpenDialog(new SettingsWindow(config, player.HeadphonesId, player.CableId));
        ShowWarnings();
    }

    void Overlay_Click(object sender, RoutedEventArgs e)
    {
        overlay!.Hide(); // al suo posto c'è l'anteprima
        OpenDialog(new OverlaySettingsWindow(config));
    }

    void ToggleOverlay()
    {
        config.OverlayOn = !config.OverlayOn;
        store.Save(config);
        ShowOverlay();
    }

    void ShowOverlay()
    {
        if (config.OverlayOn) overlay!.Show(config.Active, config.OverlayLook);
        else overlay!.Hide();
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
        microphone.CleanSpeech = config.CleanSpeech;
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
        (player.Overlap, player.Restart) = (config.Overlap, config.Restart);
        refused = hotkeys!.Replace(config.Active.Sounds
            .Where(s => s.Hotkey is not null)
            .Select(s => (s.Hotkey!.Value, (Action)(() => Play(s))))
            .Concat([(config.PreviousGroupHotkey, () => ChangeGroup(-1)), (config.NextGroupHotkey, () => ChangeGroup(+1)), (config.StopHotkey, player.Stop),
                (config.OverlayHotkey, ToggleOverlay)]));
        StopButton.ToolTip = config.StopHotkey.ToString();
        OverlayButton.ToolTip = $"{config.OverlayHotkey} lo mostra e lo nasconde";
        ShowGroups();
        ShowSounds();
        ShowOverlay();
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
                        Entry("Elimina", () => DeleteGroup(index), config.Groups.Count > 1),
                    },
                },
            };
            tab.Click += (_, _) => OpenGroup(index);
            // Il gruppo di partenza si cerca: trascinando si può cambiare quello aperto con il tasto.
            SoundGroup? Source() => dragged is null || group.Sounds.Contains(dragged) ? null : config.Groups.Find(g => g.Sounds.Contains(dragged));
            tab.DragEnter += (_, _) => tab.Tag = Source() is null ? null : "drop";
            tab.DragLeave += (_, _) => tab.Tag = null;
            tab.Drop += (_, e) =>
            {
                if (Source() is not { } from) return; // ci pensa la finestra
                MoveSound(dragged!, from, group);
                e.Handled = true;
            };
            GroupsPanel.Children.Add(tab);
            if (hadFocus && index == config.ActiveGroup) tab.Focus();
        }

        var add = new Button { Style = (Style)FindResource("GroupTab"), Content = "+", ToolTip = "Nuovo gruppo" };
        AutomationProperties.SetName(add, "Nuovo gruppo");
        add.Click += NewGroup_Click;
        GroupsPanel.Children.Add(add);

        var taken = config.Reserved.Where(refused.Contains).ToList();
        GroupKeysText.Text = taken.Count > 0
            ? $"{string.Join(", ", taken)}: già in uso da un altro programma"
            : $"Gruppi: {config.PreviousGroupHotkey} indietro, {config.NextGroupHotkey} avanti";
        GroupKeysText.Foreground = (Brush)FindResource(taken.Count > 0 ? "Wrong" : "Quiet");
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
                BorderBrush = Palette.Side(item.Color),
                ToolTip = item.Name,
                Content = new PadView(item.Emoji, Library.Readable(item.Name), item.Hotkey + (isRefused ? " già usato" : ""), isRefused,
                    waves.GetValueOrDefault(item.Id), NewWaveBrush()),
                ContextMenu = new ContextMenu
                {
                    Items =
                    {
                        Entry("Modifica…", () => EditSound(group, item)),
                        Entry("Taglia…", () => TrimSound(item)),
                        move,
                        Entry("Elimina", () => DeleteSound(group, item)),
                    },
                },
            };
            AutomationProperties.SetName(pad, $"{item.Name} {item.Hotkey}");
            pad.Click += (_, e) =>
            {
                if (e.OriginalSource == pad) Play(item);
                else DeleteSound(group, item); // la X che compare sul pad
            };
            Point grabbed = default;
            pad.PreviewMouseLeftButtonDown += (_, e) => grabbed = e.GetPosition(this);
            pad.PreviewMouseMove += (_, e) =>
            {
                // Un clic veloce trema di qualche punto: non deve diventare un trascinamento.
                if (pad.IsPressed && e.LeftButton == MouseButtonState.Pressed && (e.GetPosition(this) - grabbed).Length > 10) Drag(item);
            };
            pad.DragEnter += (_, _) => MakeRoom(pad);
            pad.KeyDown += (_, e) =>
            {
                if (e.Key == Key.Delete) DeleteSound(group, item);
            };
            pads[item.Id] = pad;
            SoundsPanel.Children.Add(pad);
            if (!waves.ContainsKey(item.Id)) DrawWave(item);
        }

        var tile = new Button { Style = (Style)FindResource("DropTile"), Content = "Trascina qui un file, o fai clic per sceglierlo" };
        tile.Click += ChooseFiles_Click;
        tile.DragEnter += (_, _) => MakeRoom(tile);
        SoundsPanel.Children.Add(tile);
        ShowPlaying();
    }

    void ShowPlaying()
    {
        var playing = player.Playing;
        foreach (var (id, pad) in pads)
        {
            var isPlaying = playing.Contains(id);
            pad.Tag = isPlaying ? "playing" : null;
            AutomationProperties.SetItemStatus(pad, isPlaying ? "in riproduzione" : "");
            FillWave(id, isPlaying);
        }
        StopButton.IsEnabled = playing.Count > 0;
        phone.Show(config.PhoneBox ? PhonePanel.State(config, playing) : null);
    }

    static LinearGradientBrush NewWaveBrush()
    {
        var ink = (Color)ColorConverter.ConvertFromString("#1D1926");
        return new LinearGradientBrush([new GradientStop(ink, 0), new GradientStop(ink with { A = 90 }, 0)], 0);
    }

    /// L'onda si legge dal file: non deve far aspettare un cambio di gruppo in partita.
    async void DrawWave(SoundItem item)
    {
        var path = import.ReadyPath(item);
        if (await Task.Run(() => Wave(path)) is not { } wave) return;
        waves[item.Id] = wave;
        if (pads.TryGetValue(item.Id, out var pad)) pad.Content = (PadView)pad.Content with { Wave = wave };
    }

    static Geometry? Wave(string path)
    {
        const int Bars = 14;
        try
        {
            var peaks = AudioImport.Peaks(path, Bars);
            var top = Math.Max(0.01, peaks.Max());
            var lines = peaks.Select((peak, i) => FormattableString.Invariant($"M{i},{-Math.Max(0.05, peak / top):0.###}V{Math.Max(0.05, peak / top):0.###}"));
            var wave = Geometry.Parse(string.Concat(lines));
            wave.Freeze();
            return wave;
        }
        catch (Exception)
        {
            return null; // un file che manca o è rovinato si scopre lanciandolo, con il suo avviso
        }
    }

    void FillWave(Guid id, bool isPlaying)
    {
        DoubleAnimation? fill = null;
        if (isPlaying && config.Active.Sounds.Find(s => s.Id == id) is { } item && started.TryGetValue(id, out var start))
        {
            var length = Math.Max(0.01, item.EndSeconds - item.StartSeconds);
            var gone = Math.Clamp((DateTime.UtcNow - start).TotalSeconds / length, 0, 1);
            fill = new DoubleAnimation(gone, 1, TimeSpan.FromSeconds(length * (1 - gone)));
        }
        foreach (var stop in ((PadView)pads[id].Content).WaveBrush.GradientStops) stop.BeginAnimation(GradientStop.OffsetProperty, fill);
    }

    static MenuItem Entry(string text, Action run, bool enabled = true)
    {
        var entry = new MenuItem { Header = text.Replace("_", "__"), IsEnabled = enabled }; // un "_" solo sarebbe una scorciatoia
        entry.Click += (_, _) => run();
        return entry;
    }
}
