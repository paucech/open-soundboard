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

    public DevicesWindow(AppConfig config, string? headphonesId, string? cableId)
    {
        (this.config, this.headphonesId, this.cableId) = (config, headphonesId, cableId);
        InitializeComponent();
        HeadphonesList.ItemsSource = CableList.ItemsSource = Devices.List();
        HeadphonesList.SelectedValue = headphonesId;
        CableList.SelectedValue = cableId;
        HotkeyField.TextChanged += Field_Changed; // da XAML servirebbe un metodo con il tipo esatto dell'evento
        HotkeyField.Hotkey = config.NextGroupHotkey;

        WaveFileWriter.CreateWaveFile16(melody, new ConcatenatingSampleProvider([Note(523), Note(659), Note(784), Note(1047)]));
        player.OutputFailed += (output, message) =>
        {
            if (output == Output.Headphones) Problem.Text = $"Non riesco a usare questa uscita: {message}";
        };
        Closed += (_, _) => player.Dispose();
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
        player.HeadphonesId = list.SelectedValue as string;
        player.Toggle(Guid.NewGuid(), melody);
    }

    void Save_Click(object sender, RoutedEventArgs e)
    {
        // Solo ciò che è cambiato: finché non si sceglie, le uscite giuste continua a trovarle Devices.
        if (HeadphonesList.SelectedValue is string headphones && headphones != headphonesId) config.HeadphonesId = headphones;
        if (CableList.SelectedValue is string cable && cable != cableId) config.CableId = cable;
        config.NextGroupHotkey = HotkeyField.Hotkey ?? config.NextGroupHotkey;
        DialogResult = true;
    }
}
