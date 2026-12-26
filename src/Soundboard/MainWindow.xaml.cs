using System.IO;
using System.Windows;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace Soundboard;

/// Finestra provvisoria per le prove su Discord e in Valorant: verrà sostituita da quella vera.
public partial class MainWindow : Window
{
    static readonly Guid TestSound = Guid.NewGuid();

    readonly Player player = new(Devices.Open);
    readonly string testWav = Path.Combine(Path.GetTempPath(), "soundboard-prova.wav");

    public MainWindow()
    {
        InitializeComponent();
        WaveFileWriter.CreateWaveFile16(testWav,
            new ConcatenatingSampleProvider([Note(523), Note(659), Note(784), Note(1047)]));

        var devices = Devices.List();
        player.HeadphonesId = Devices.GuessHeadphones(devices);
        player.CableId = Devices.GuessCable(devices);
        string NameOf(string? id) => devices.FirstOrDefault(d => d.Id == id)?.Name ?? "non trovato";
        DevicesText.Text = $"Tu senti da: {NameOf(player.HeadphonesId)}\nGli amici da: {NameOf(player.CableId)}";

        player.PlayingChanged += () => TestButton.Content = player.PlayingId is null ? "Prova" : "Ferma";
        player.OutputFailed += (output, message) => StatusText.Text = output == Output.Friends
            ? $"Gli amici non sentono i suoni ({message}). VB-Cable è installato?"
            : $"Non riesco a usare le cuffie ({message}).";
        Closed += (_, _) => player.Dispose();
    }

    static ISampleProvider Note(double frequency) =>
        new SignalGenerator(48000, 2) { Type = SignalGeneratorType.Triangle, Gain = 0.3, Frequency = frequency }
            .Take(TimeSpan.FromSeconds(0.3));

    void Test_Click(object sender, RoutedEventArgs e)
    {
        StatusText.Text = "";
        player.Toggle(TestSound, testWav);
    }
}
