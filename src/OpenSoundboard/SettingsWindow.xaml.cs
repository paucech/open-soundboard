using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace OpenSoundboard;

/// Uscite, tasti e pulizia della voce. Cambia tutto solo con "Salva".
public partial class SettingsWindow : Window
{
    readonly AppConfig config;
    readonly string? headphonesId;
    readonly string? cableId;
    readonly Player player = new(Devices.Open); // usa sempre e solo l'uscita da provare
    readonly string melody = Path.Combine(Path.GetTempPath(), "open-soundboard-prova.wav");
    readonly string recording = Path.Combine(Path.GetTempPath(), "open-soundboard-voce.wav");
    Calibration? calibration;

    public SettingsWindow(AppConfig config, string? headphonesId, string? cableId)
    {
        (this.config, this.headphonesId, this.cableId, calibration) = (config, headphonesId, cableId, config.Calibration);
        InitializeComponent();
        HeadphonesList.ItemsSource = CableList.ItemsSource = Devices.List();
        HeadphonesList.SelectedValue = headphonesId;
        CableList.SelectedValue = cableId;
        foreach (var field in new[] { FirstField, PreviousField, NextField, StopField, OverlayField })
            field.TextChanged += Field_Changed; // da XAML servirebbe un metodo con il tipo esatto dell'evento
        CountList.ItemsSource = Enumerable.Range(1, 12);
        CountList.SelectedItem = Math.Clamp(config.SoundsPerGroup, 1, 12);
        FirstField.Hotkey = config.FirstHotkey;
        (PreviousField.Hotkey, NextField.Hotkey, StopField.Hotkey, OverlayField.Hotkey) =
            (config.PreviousGroupHotkey, config.NextGroupHotkey, config.StopHotkey, config.OverlayHotkey);
        (Overlap.IsChecked, Restart.IsChecked) = (config.Overlap, config.Restart);
        CleanMicrophone.IsEnabled = calibration is not null;
        CleanMicrophone.IsChecked = config.CleanMicrophone && calibration is not null;
        CleanSpeech.IsChecked = config.CleanSpeech;
        PhoneBox.IsChecked = config.PhoneBox;
        MicrophoneHint.Text = calibration is null
            ? "Prima calibrala sul tuo microfono: 30 secondi, 20 di rumori e 10 di voce. Poi senti la differenza, solo tu."
            : "È calibrata. Rifallo se cambi microfono, lo sposti o ne cambi il volume.";

        WaveFileWriter.CreateWaveFile16(melody, new ConcatenatingSampleProvider([Note(523), Note(659), Note(784), Note(1047)]));
        player.OutputFailed += (output, message) =>
        {
            if (output == Output.Headphones) Problem.Text = $"Non riesco a usare questa uscita: {message}";
        };
        Closed += (_, _) =>
        {
            player.Dispose();
            File.Delete(recording);
        };
    }

    static ISampleProvider Note(double frequency) =>
        new SignalGenerator(48000, 2) { Type = SignalGeneratorType.Triangle, Gain = 0.3, Frequency = frequency }
            .Take(TimeSpan.FromSeconds(0.3));

    void Field_Changed(object sender, RoutedEventArgs e)
    {
        Problem.Text = HeadphonesList.SelectedItem is { } chosen && chosen.Equals(CableList.SelectedItem)
            ? "Hai scelto due volte la stessa uscita: o non senti tu, o non sentono gli amici."
            : "";
        if (FirstField.Hotkey is not { } first || PreviousField.Hotkey is not { } previous || NextField.Hotkey is not { } next
            || StopField.Hotkey is not { } stop || OverlayField.Hotkey is not { } overlay || CountList.SelectedItem is not int count) return; // si sta ancora aprendo

        Hotkey[] reserved = [previous, next, stop, overlay];
        var keys = Library.SoundKeys(first, count, reserved);
        var firstWrong = keys.Count == count ? null
            : keys.Count == 0 ? $"Da {first} non parte nessuna fila: scegli un numero o un tasto da F1 in su."
            : $"Da {first} ci stanno solo {keys.Count} suoni: abbassa il numero, o parti da un altro tasto.";
        var twice = reserved.Append(first).GroupBy(key => key).FirstOrDefault(same => same.Count() > 1);
        var reservedWrong = twice is not null ? $"Hai scelto {twice.Key} per due cose diverse."
            : reserved.Where(key => !Library.IsFreeEverywhere(config, key)).Select(key => $"{key} è già il tasto di un suono.").FirstOrDefault();
        Show(FirstHint, firstWrong, $"{HotkeyBox.Help} Gli altri suoni seguono: {string.Join(", ", keys)}.".Replace("+", "\u2060+\u2060")); // a capo solo tra un tasto e l'altro
        Show(ReservedHint, reservedWrong, string.Join(" ", reserved.Prepend(first).Select(key => key.Note).Where(note => note != "").Distinct()));
        SaveButton.IsEnabled = firstWrong is null && reservedWrong is null;

        void Show(TextBlock hint, string? wrong, string help)
        {
            hint.Text = wrong ?? help;
            hint.Foreground = (Brush)FindResource(wrong is null ? "Quiet" : "Wrong");
        }
    }

    void Test_Click(object sender, RoutedEventArgs e)
    {
        var list = sender == TestHeadphones ? HeadphonesList : CableList;
        Play(melody, list.SelectedValue as string, 0.5f);
    }

    void Play(string path, string? outputId, float volume)
    {
        player.Stop();
        player.HeadphonesId = outputId;
        player.MyVolume = volume;
        player.Toggle(Guid.NewGuid(), path);
    }

    async void Calibrate_Click(object sender, RoutedEventArgs e)
    {
        CalibrateButton.IsEnabled = false;
        player.Stop();
        try
        {
            var (noise, voice) = await Record();
            if (!IsVisible) return; // chiusa nel frattempo
            if (!voice.Any(s => Math.Abs(s) > 0.0001f))
            {
                MicrophoneHint.Text = "Non sento niente: controlla il microfono, e che in Windows sia acceso «Ascolta il dispositivo».";
                return;
            }

            MicrophoneHint.Text = "Cerco la regolazione migliore…";
            var found = await Task.Run(() => Calibration.Find(noise, voice));
            if (!IsVisible) return;
            if (found is not { } result)
            {
                MicrophoneHint.Text = "Non ho riconosciuto la tua voce. Riprova: quando te lo chiedo, parla senza fermarti e senza scrivere.";
                return;
            }

            calibration = result.Best;
            CleanMicrophone.IsEnabled = true;
            CleanMicrophone.IsChecked = true;
            await Compare(noise, voice, result.Best);
            if (!IsVisible) return;
            MicrophoneHint.Text = "Fatto. Ascolta: prima com'era, poi ripulito. Se ti piace, premi Salva."
                + (result.Left > 0.05 ? $" Qualche rumore somiglia alla voce e passa ancora, per il {result.Left:P0} del tempo: allontana il microfono dalla tastiera e ricalibra." : "")
                + (result.Kept < 0.85 ? $" Della tua voce passa solo il {result.Kept:P0}: avvicina il microfono e ricalibra." : "");
        }
        catch (Exception error)
        {
            MicrophoneHint.Text = $"Non riesco a calibrare: {error.Message}";
        }
        finally
        {
            CalibrateButton.IsEnabled = true;
        }
    }

    /// Prima i rumori e poi la voce, dal microfono che Windows manda agli amici. Niente, se non ne manda nessuno.
    async Task<(float[] Noise, float[] Voice)> Record()
    {
        if (CableList.SelectedValue is not string cable || Devices.ListenedMicrophone(cable) is not { } microphone) return ([], []);

        var heard = new List<float>();
        int change;
        using (Devices.Capture(microphone, samples => heard.AddRange(samples)))
        {
            await Countdown(20, "Non parlare. Scrivi, clicca e muovi il mouse come in partita");
            change = heard.Count;
            await Countdown(11, "Adesso parla come in partita, senza scrivere");
        }
        // Il primo secondo dopo il cambio non vale: le mani sono ancora sulla tastiera.
        return ([.. heard.Take(change)], [.. heard.Skip(change + NoiseFilter.Rate)]);
    }

    async Task Countdown(int seconds, string text)
    {
        for (; seconds > 0 && IsVisible; seconds--)
        {
            MicrophoneHint.Text = $"{text}: ancora {seconds}…";
            await Task.Delay(1000);
        }
    }

    /// Fa risentire in cuffia la fine dei rumori e l'inizio della voce, com'erano e poi ripuliti.
    async Task Compare(float[] noise, float[] voice, Calibration calibration)
    {
        var part = Math.Max(0, noise.Length - 4 * NoiseFilter.Rate)..Math.Min(noise.Length + 5 * NoiseFilter.Rate, noise.Length + voice.Length);
        float[] dirty = [.. noise, .. voice];
        var cleanSpeech = CleanSpeech.IsChecked == true;
        var clean = await Task.Run(() => NoiseFilter.Clean(dirty, calibration, cleanSpeech)); // qualche secondo: la finestra non deve bloccarsi
        if (!IsVisible) return; // chiusa nel frattempo
        float[] both = [.. dirty[part], .. new float[NoiseFilter.Rate / 2], .. clean[part]];
        // Al volume a cui la voce si sente bene: i tasti più forti si fermano al massimo.
        for (var i = 0; i < both.Length; i++) both[i] = Math.Clamp(both[i] * calibration.Gain, -1, 1);
        using (var writer = new WaveFileWriter(recording, new WaveFormat(NoiseFilter.Rate, 16, 1)))
            writer.WriteSamples(both, 0, both.Length);
        Play(recording, HeadphonesList.SelectedValue as string, 1);
    }

    void Save_Click(object sender, RoutedEventArgs e)
    {
        // Solo ciò che è cambiato: finché non si sceglie, le uscite giuste continua a trovarle Devices.
        if (HeadphonesList.SelectedValue is string headphones && headphones != headphonesId) config.HeadphonesId = headphones;
        if (CableList.SelectedValue is string cable && cable != cableId) config.CableId = cable;
        Library.ChangeKeys(config, FirstField.Hotkey!.Value, (int)CountList.SelectedItem,
            PreviousField.Hotkey!.Value, NextField.Hotkey!.Value, StopField.Hotkey!.Value, OverlayField.Hotkey!.Value);
        (config.Overlap, config.Restart) = (Overlap.IsChecked == true, Restart.IsChecked == true);
        config.Calibration = calibration;
        config.CleanMicrophone = CleanMicrophone.IsChecked == true;
        config.CleanSpeech = CleanSpeech.IsChecked == true;
        config.PhoneBox = PhoneBox.IsChecked == true;
        DialogResult = true;
    }
}
