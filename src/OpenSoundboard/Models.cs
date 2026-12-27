using System.Text.Json.Serialization;
using System.Windows.Input;
using System.Windows.Media;

namespace OpenSoundboard;

public static class Palette
{
    /// Colori chiari e vivaci, su cui le scritte scure si leggono bene.
    public static readonly (string Name, string Value)[] Colors =
    [
        ("Corallo", "#FF7A6B"), ("Giallo", "#FFD447"), ("Acqua", "#4FD1C5"), ("Viola", "#B79CFF"),
        ("Arancio", "#FFA24C"), ("Verde", "#7BD66F"), ("Azzurro", "#6DB3FF"), ("Rosa", "#FF8FC7"),
    ];

    public static Brush Brush(string color) => (Brush)new BrushConverter().ConvertFromString(color)!;

    /// Lo stesso colore in ombra, per il lato del tasto.
    public static Brush Side(string color) =>
        new SolidColorBrush(Color.Multiply((Color)ColorConverter.ConvertFromString(color), 0.62f) with { A = 255 });
}

public class SoundItem
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Color { get; set; } = Palette.Colors[0].Value;
    public string? Emoji { get; set; }
    public Hotkey? Hotkey { get; set; }
    /// Solo il nome del file, dentro la cartella dei suoni.
    public string OriginalFile { get; set; } = "";
    public double StartSeconds { get; set; }
    public double EndSeconds { get; set; }
}

public class SoundGroup
{
    public string Name { get; set; } = "";
    public List<SoundItem> Sounds { get; set; } = [];
}

/// L'aspetto dell'overlay. X e Y vanno da 0 a 1: a 1 tocca il bordo destro, o quello in basso, qualunque sia la sua grandezza.
public record OverlayLook
{
    public bool Sounds { get; init; } = true;
    public bool Keys { get; init; } = true;
    public bool Horizontal { get; init; }
    public double Zoom { get; init; } = 1;
    public double Backdrop { get; init; } = 0.8;
    public double X { get; init; }
    public double Y { get; init; } = 0.5;
}

public class AppConfig
{
    public List<SoundGroup> Groups { get; set; } = [];
    public int ActiveGroup { get; set; }
    /// Il tasto del primo suono di ogni gruppo: gli altri seguono sulla tastiera.
    public Hotkey FirstHotkey { get; set; } = new(ModifierKeys.Alt, Key.D1);
    public int SoundsPerGroup { get; set; } = 5;
    public Hotkey NextGroupHotkey { get; set; } = new(ModifierKeys.Alt, Key.D6);
    public Hotkey PreviousGroupHotkey { get; set; } = new(ModifierKeys.Alt, Key.Z); // lettere: i simboli cambiano posto con la lingua della tastiera
    public Hotkey StopHotkey { get; set; } = new(ModifierKeys.Alt, Key.C);
    public Hotkey OverlayHotkey { get; set; } = new(ModifierKeys.None, Key.F8);
    public float MyVolume { get; set; } = 0.5f;
    public float FriendsVolume { get; set; } = 0.5f;
    /// Un suono nuovo si aggiunge a quelli in corso, invece di prenderne il posto.
    public bool Overlap { get; set; }
    /// Il tasto di un suono in corso lo fa ripartire, invece di fermarlo.
    public bool Restart { get; set; }
    public bool OverlayOn { get; set; }
    public OverlayLook OverlayLook { get; set; } = new();
    /// Vuoti finché l'utente non sceglie: fino ad allora li indovina Devices.
    public string? HeadphonesId { get; set; }
    public string? CableId { get; set; }
    public bool CleanMicrophone { get; set; }
    /// Manda i suoni al telefono, attraverso PhoneBox.
    public bool PhoneBox { get; set; }
    /// Con la pulizia accesa, toglie i rumori anche mentre parlo.
    public bool CleanSpeech { get; set; } = true;
    /// Vuota finché l'utente non calibra: fino ad allora la pulizia resta spenta.
    public Calibration? Calibration { get; set; }

    [JsonIgnore] public SoundGroup Active => Groups[ActiveGroup];
    /// I tasti che valgono in ogni gruppo: nessun suono può averli.
    [JsonIgnore] public Hotkey[] Reserved => [PreviousGroupHotkey, NextGroupHotkey, StopHotkey, OverlayHotkey];
}
