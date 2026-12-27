using System.Windows;
using System.Windows.Controls;

namespace OpenSoundboard;

/// L'aspetto dell'overlay, con l'anteprima al suo posto sullo schermo. Cambia solo con "Salva".
public partial class OverlaySettingsWindow : Window
{
    readonly AppConfig config;
    OverlayWindow? preview;

    public OverlaySettingsWindow(AppConfig config)
    {
        this.config = config;
        InitializeComponent();
        KeyHint.Text = $"{config.OverlayHotkey} lo mostra e lo nasconde, anche in gioco.";
        var look = config.OverlayLook;
        On.IsChecked = config.OverlayOn;
        (Sounds.IsChecked, Keys.IsChecked, Horizontal.IsChecked) = (look.Sounds, look.Keys, look.Horizontal);
        (Size.Value, Backdrop.Value, Across.Value, Down.Value) = (look.Zoom, look.Backdrop, look.X, look.Y);
        foreach (var box in new[] { Sounds, Keys, Horizontal }) box.Click += (_, _) => ShowPreview();
        foreach (var slider in new[] { Size, Backdrop, Across, Down }) slider.ValueChanged += (_, _) => ShowPreview();
        Loaded += (_, _) =>
        {
            // Nasce solo adesso: le finestre già aperte restano bloccate finché c'è questa, e non si potrebbe trascinare.
            preview = new OverlayWindow(moved: (x, y) => (Across.Value, Down.Value) = (x, y));
            ShowPreview();
        };
        Closed += (_, _) => preview?.Close();
    }

    OverlayLook Look => new()
    {
        Sounds = Sounds.IsChecked == true, Keys = Keys.IsChecked == true, Horizontal = Horizontal.IsChecked == true,
        Zoom = Size.Value, Backdrop = Backdrop.Value, X = Across.Value, Y = Down.Value,
    };

    void ShowPreview() => preview?.Show(config.Active, Look);

    void Save_Click(object sender, RoutedEventArgs e)
    {
        (config.OverlayOn, config.OverlayLook) = (On.IsChecked == true, Look);
        DialogResult = true;
    }
}
