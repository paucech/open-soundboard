using System.IO;
using System.Windows;
using System.Windows.Media;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace Soundboard;

public partial class DevicesWindow : Window
{
    readonly AppConfig config;
    readonly string? headphonesId;
    readonly string? cableId;
    readonly Player player = new(Devices.Open); // usa sempre e solo l'uscita da provare
    readonly string melody = Path.Combine(Path.GetTempPath(), "soundboard-prova.wav");
    readonly string recording = Path.Combine(Path.GetTempPath(), "soundboard-voce.wav");

    public DevicesWindow(AppConfig config, string? headphonesId, string? cableId)
    {
        (this.config, this.headphonesId, this.cableId) = (config, headphonesId, cableId);
        InitializeComponent();
        HeadphonesList.ItemsSource = CableList.ItemsSource = Devices.List();
        HeadphonesList.SelectedValue = headphonesId;
        CableList.SelectedValue = cableId;
        HotkeyField.TextChanged += Field_Changed; // da XAML servirebbe un metodo con il tipo esatto dell'evento
        HotkeyField.Hotkey = config.NextGroupHotkey;
        CleanMicrophone.IsChecked = config.CleanMicrophone;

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
        var taken = HotkeyField.Hotkey is { } key && !Library.IsFreeForNextGroup(config, key);
        HotkeyHint.Text = taken ? $"{HotkeyField.Hotkey} è già il tasto di un suono." : HotkeyBox.Help;
        HotkeyHint.Foreground = (Brush)FindResource(taken ? "Wrong" : "Quiet");
        SaveButton.IsEnabled = !taken;
        Problem.Text = HeadphonesList.SelectedItem is { } chosen && chosen.Equals(CableList.SelectedItem)
            ? "Hai scelto due volte la stessa uscita: o non senti tu, o non sentono gli amici."
            : "";
    }

    void Test_Click(object sender, RoutedEventArgs e)
    {
        var list = sender == TestHeadphones ? HeadphonesList : CableList;
        Play(melody, list.SelectedValue as string, 1);
    }

    void Play(string path, string? outputId, float gain)
    {
        player.Stop();
        player.HeadphonesId = outputId;
        player.MyVolume = 0.5f * gain;
        player.Toggle(Guid.NewGuid(), path);
    }

    async void TestMicrophone_Click(object sender, RoutedEventArgs e)
    {
        TestMicrophone.IsEnabled = false;
        player.Stop();
        try
        {
            var voice = await Record();
            if (!IsVisible) return; // chiusa nel frattempo
            if (voice.Any(s => Math.Abs(s) > 0.001f))
            {
                Compare(voice);
                MicrophoneHint.Text = "Ascolta: prima la tua voce com'è, poi ripulita.";
            }
            else MicrophoneHint.Text = "Non sento niente: controlla il microfono, e che in Windows sia acceso «Ascolta il dispositivo».";
        }
        catch (Exception error)
        {
            MicrophoneHint.Text = $"Non riesco a registrare: {error.Message}";
        }
        finally
        {
            TestMicrophone.IsEnabled = true;
        }
    }

    /// Cinque secondi dal microfono che Windows manda agli amici. Niente, se non ne manda nessuno.
    async Task<float[]> Record()
    {
        if (CableList.SelectedValue is not string cable || Devices.ListenedMicrophone(cable) is not { } microphone) return [];

        MicrophoneHint.Text = "Parla e scrivi sulla tastiera: registro per 5 secondi…";
        var voice = new List<float>();
        using (Devices.Capture(microphone, samples => voice.AddRange(samples))) await Task.Delay(5000);
        return [.. voice];
    }

    /// Fa risentire in cuffia la registrazione com'era e poi ripulita.
    void Compare(float[] voice)
    {
        float[] both = [.. voice, .. new float[NoiseFilter.Rate / 2], .. NoiseFilter.Clean(voice)];
        using (var writer = new WaveFileWriter(recording, new WaveFormat(NoiseFilter.Rate, 16, 1)))
            writer.WriteSamples(both, 0, both.Length);
        using var reader = new AudioFileReader(recording);
        Play(recording, HeadphonesList.SelectedValue as string, AudioImport.Gain(reader));
    }

    void Save_Click(object sender, RoutedEventArgs e)
    {
        // Solo ciò che è cambiato: finché non si sceglie, le uscite giuste continua a trovarle Devices.
        if (HeadphonesList.SelectedValue is string headphones && headphones != headphonesId) config.HeadphonesId = headphones;
        if (CableList.SelectedValue is string cable && cable != cableId) config.CableId = cable;
        config.NextGroupHotkey = HotkeyField.Hotkey ?? config.NextGroupHotkey;
        config.CleanMicrophone = CleanMicrophone.IsChecked == true;
        DialogResult = true;
    }
}
