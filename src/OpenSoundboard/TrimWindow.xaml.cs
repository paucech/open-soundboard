using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace OpenSoundboard;

/// Sceglie quale pezzo del file usare. Il suono cambia solo con "Salva".
public partial class TrimWindow : Window
{
    const int Bars = 240;

    readonly AudioImport import;
    readonly SoundItem item;
    readonly string source;
    readonly double duration;
    readonly Selection piece;
    readonly Player player = new(Devices.Open); // CableId resta vuoto: gli amici non sentono le prove
    readonly string preview = Path.Combine(Path.GetTempPath(), "open-soundboard-ascolta.wav");
    readonly CancellationTokenSource closed = new();
    readonly Task<float[]> peaks;

    public TrimWindow(AudioImport import, SoundItem item, string? headphonesId, float volume)
    {
        (this.import, this.item) = (import, item);
        source = import.OriginalPath(item);
        duration = AudioImport.Duration(source).TotalSeconds;
        piece = new Selection(duration) { End = item.EndSeconds, Start = item.StartSeconds };
        InitializeComponent();
        Title = $"Taglia «{item.Name}»";
        Chosen.Stroke = Palette.Brush(item.Color);

        player.HeadphonesId = headphonesId;
        player.MyVolume = volume;
        player.PlayingChanged += () => ListenButton.Content = player.Playing.Count == 0 ? "Ascolta" : "Ferma";
        player.OutputFailed += (output, message) =>
        {
            if (output == Output.Headphones) Problem.Text = $"Non riesco a usare le cuffie: {message}";
        };

        peaks = Task.Run(() => AudioImport.Peaks(source, Bars, closed.Token));
        Loaded += (_, _) => ShowWave();
        Closing += (_, e) => e.Cancel = !Buttons.IsEnabled; // sta scrivendo il file
        Closed += (_, _) =>
        {
            player.Dispose();
            File.Delete(preview);
            // Chi annulla un file nuovo lo elimina subito dopo: non deve essere ancora in lettura.
            closed.Cancel();
            Task.WaitAny(peaks);
        };
        Refresh();
    }

    async void ShowWave()
    {
        float[] heights;
        try
        {
            heights = await peaks;
        }
        catch (Exception)
        {
            WaveText.Text = "Forma d'onda non disponibile: puoi scrivere i tempi qui sotto.";
            return;
        }

        var tallest = Math.Max(heights.Max(), 0.001f);
        var wave = new StreamGeometry();
        using (var pen = wave.Open())
        {
            for (var i = 0; i < Bars; i++)
            {
                var x = (i + 0.5) * Track.Width / Bars;
                var half = Math.Max(1, heights[i] / tallest * Track.Height / 2);
                pen.BeginFigure(new Point(x, Track.Height / 2 - half), isFilled: false, isClosed: false);
                pen.LineTo(new Point(x, Track.Height / 2 + half), isStroked: true, isSmoothJoin: false);
            }
        }
        Wave.Data = Chosen.Data = wave;
        WaveText.Visibility = Visibility.Collapsed;
    }

    void Refresh()
    {
        var (left, right) = (piece.Start / duration * Track.Width, piece.End / duration * Track.Width);
        Canvas.SetLeft(StartHandle, left - StartHandle.Width);
        Canvas.SetLeft(EndHandle, right);
        ChosenArea.Rect = new Rect(left, 0, right - left, Track.Height);
        StartBox.Text = TimeText.Format(piece.Start);
        EndBox.Text = TimeText.Format(piece.End);
        LengthText.Text = $"Dura {TimeText.Format(piece.End - piece.Start)}";
    }

    void Handle_DragDelta(object sender, DragDeltaEventArgs e) => Move(sender, e.HorizontalChange / Track.Width * duration);

    void Handle_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is not (Key.Left or Key.Right)) return;
        Move(sender, e.Key == Key.Left ? -0.1 : 0.1);
        e.Handled = true;
    }

    void Move(object handle, double seconds)
    {
        if (handle == StartHandle) piece.Start += seconds;
        else piece.End += seconds;
        Refresh();
    }

    void Field_LostFocus(object sender, RoutedEventArgs e) => Apply((TextBox)sender);

    void Field_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        Apply((TextBox)sender);
        e.Handled = true; // qui Invio conferma il tempo, non tutta la finestra
    }

    /// Un tempo scritto male torna com'era.
    void Apply(TextBox box)
    {
        var shown = TimeText.Format(box == StartBox ? piece.Start : piece.End);
        if (box.Text != shown && TimeText.TryParse(box.Text, out var seconds))
        {
            if (box == StartBox) piece.TypeStart(seconds);
            else piece.TypeEnd(seconds);
        }
        Refresh();
    }

    async void Listen_Click(object sender, RoutedEventArgs e)
    {
        if (player.Playing.Count > 0)
        {
            player.Stop();
            return;
        }
        var (start, end) = (piece.Start, piece.End);
        if (await Prepare(() => AudioImport.RenderTo(source, start, end, preview))) player.Toggle(item.Id, preview);
        ListenButton.Focus(); // disattivandosi l'aveva perso
    }

    async void Save_Click(object sender, RoutedEventArgs e)
    {
        player.Stop();
        var before = (item.StartSeconds, item.EndSeconds);
        (item.StartSeconds, item.EndSeconds) = (piece.Start, piece.End);
        if (await Prepare(() => import.Render(item))) DialogResult = true;
        else (item.StartSeconds, item.EndSeconds) = before;
    }

    /// Lavora fuori dall'interfaccia; intanto i pulsanti aspettano.
    async Task<bool> Prepare(Action render)
    {
        Buttons.IsEnabled = false;
        Problem.Text = "";
        try
        {
            await Task.Run(render);
            return true;
        }
        catch (Exception e)
        {
            Problem.Text = $"Non riesco a preparare il suono: {e.Message}";
            return false;
        }
        finally
        {
            Buttons.IsEnabled = true;
        }
    }
}
