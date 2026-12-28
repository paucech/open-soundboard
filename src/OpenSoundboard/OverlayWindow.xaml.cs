using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace OpenSoundboard;

/// Il gruppo aperto e i suoi suoni, sopra il gioco. È una finestra come le altre, sempre davanti: dentro il gioco non entra.
public partial class OverlayWindow : Window
{
    readonly Action<double, double>? moved; // solo nell'anteprima, che si trascina
    OverlayLook look = new();

    public OverlayWindow(Action<double, double>? moved = null)
    {
        this.moved = moved;
        InitializeComponent();
        // shortcut: sempre sullo schermo principale; se si gioca su un altro bisognerà poterlo scegliere.
        (MaxWidth, MaxHeight) = (SystemParameters.PrimaryScreenWidth, SystemParameters.PrimaryScreenHeight);
        SizeChanged += (_, _) => Place();
        if (moved is not null) Cursor = Cursors.SizeAll;
    }

    public void Show(SoundGroup group, OverlayLook look)
    {
        this.look = look;
        Zoom.ScaleX = Zoom.ScaleY = look.Zoom;
        var prefix = look.Sounds && look.Keys ? Hotkey.SharedPrefix(group.Sounds.Select(item => item.Hotkey).OfType<Hotkey>()) : "";
        Plate.Child = look.Horizontal ? Across(group, prefix) : Down(group, prefix);
        Plate.Background = look.Horizontal ? new SolidColorBrush(Shade(look.Backdrop)) : new LinearGradientBrush
        {
            EndPoint = new(1, 0),
            GradientStops = { new(Shade(look.Backdrop * 1.5), 0), new(Shade(look.Backdrop * 1.1), 0.55), new(Shade(0), 1) },
        };
        // A destra si specchia: la striscia resta dalla parte del bordo.
        Plate.FlowDirection = !look.Horizontal && look.X > 0.5 ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        Place();
        Show();
    }

    /// I colori in colonna, i nomi accanto.
    Grid Down(SoundGroup group, string prefix)
    {
        var grid = new Grid { ColumnDefinitions = { new() { Width = GridLength.Auto }, new() { Width = GridLength.Auto } } };
        void Line(Border cell, TextBlock text, double height)
        {
            var row = grid.RowDefinitions.Count;
            grid.RowDefinitions.Add(new() { Height = new(height) });
            text.Margin = new(11, 0, 34, 0);
            Grid.SetRow(cell, row);
            Grid.SetRow(text, row);
            Grid.SetColumn(text, 1);
            grid.Children.Add(cell);
            grid.Children.Add(text);
        }
        Line(Cell(prefix, (Brush)FindResource(look.Sounds ? "Well" : "Alert"), (Brush)FindResource("Alert")), GroupName(group), 30);
        if (look.Sounds)
        {
            foreach (var item in group.Sounds) Line(Cell(item, prefix), Label(Named(item), 210), 25);
            if (group.Sounds.Count == 0) Line(new(), Label("Nessun suono", 210), 25);
        }
        return grid;
    }

    /// I colori in fila, i nomi sotto. Se non ci stanno vanno a capo.
    DockPanel Across(SoundGroup group, string prefix)
    {
        var title = GroupName(group);
        title.Margin = new(12, 2, 12, 2);
        var held = Label(prefix, 210);
        held.HorizontalAlignment = HorizontalAlignment.Center;
        var head = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { title } };
        if (prefix != "") head.Children.Add(held);
        var sounds = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
        if (look.Sounds)
        {
            foreach (var item in group.Sounds)
            {
                var name = Label(Named(item), 118);
                name.Margin = new(9, 0, 9, 0);
                name.HorizontalAlignment = HorizontalAlignment.Center;
                Grid.SetRow(name, 1);
                sounds.Children.Add(new Grid
                {
                    RowDefinitions = { new() { Height = new(look.Keys ? 24 : 8) }, new() { Height = new(24) } },
                    Children = { Cell(item, prefix), name },
                });
            }
            if (group.Sounds.Count == 0)
            {
                var none = Label("Nessun suono", 210);
                none.Margin = new(0, 0, 12, 0);
                sounds.Children.Add(none);
            }
        }
        return new DockPanel { Children = { head, sounds } };
    }

    Border Cell(SoundItem item, string prefix)
    {
        var key = look.Keys ? item.Hotkey?.ToString() ?? "" : "";
        if (prefix != "" && item.Hotkey?.Prefix == prefix) key = key[prefix.Length..];
        return Cell(key, Palette.Brush(item.Color), (Brush)FindResource("Ink"));
    }

    Border Cell(string text, Brush background, Brush ink) => new()
    {
        Background = background, MinWidth = look.Keys && look.Sounds ? 30 : 8, Padding = new(text == "" ? 0 : 6, 0, text == "" ? 0 : 6, 0),
        Child = new TextBlock
        {
            Text = text, Foreground = ink, FontWeight = FontWeights.Bold, FlowDirection = FlowDirection.LeftToRight,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
        },
    };

    TextBlock GroupName(SoundGroup group)
    {
        var title = Label(group.Name, 300);
        (title.FontFamily, title.FontSize, title.Foreground) = ((FontFamily)FindResource("Loud"), 20, (Brush)FindResource("Alert"));
        return title;
    }

    /// Con lo sfondo tolto, le scritte si devono leggere anche su un muro chiaro: per questo l'ombra.
    static TextBlock Label(string text, double width) => new()
    {
        Text = text, MaxWidth = width, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center,
        FlowDirection = FlowDirection.LeftToRight, Effect = new DropShadowEffect { ShadowDepth = 0, BlurRadius = 5, Opacity = 0.9 },
    };

    static string Named(SoundItem item) => $"{item.Emoji} {Library.Readable(item.Name)}".Trim();

    Color Shade(double opacity) => ((SolidColorBrush)FindResource("Well")).Color with { A = (byte)(255 * Math.Clamp(opacity, 0, 1)) };

    void Place()
    {
        Left = At(look.X, SystemParameters.PrimaryScreenWidth - ActualWidth);
        Top = At(look.Y, SystemParameters.PrimaryScreenHeight - ActualHeight);

        // A un soffio dal bordo ci si attacca.
        static double At(double part, double room)
        {
            var at = part * room;
            return Math.Abs(at) < 16 ? 0 : Math.Abs(room - at) < 16 ? room : at;
        }
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        DragMove();
        moved?.Invoke(Part(Left, SystemParameters.PrimaryScreenWidth - ActualWidth), Part(Top, SystemParameters.PrimaryScreenHeight - ActualHeight));

        static double Part(double at, double room) => room > 0 ? Math.Clamp(at / room, 0, 1) : 0;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        // 0x20 = i clic passano al gioco, 0x80 = non compare in Alt+Tab, 0x08000000 = non prende mai il primo piano.
        var handle = new WindowInteropHelper(this).Handle;
        SetWindowLong(handle, ExtendedStyle, GetWindowLong(handle, ExtendedStyle) | 0x80 | 0x08000000 | (moved is null ? 0x20 : 0));
    }

    const int ExtendedStyle = -20;

    [DllImport("user32.dll")]
    static extern int GetWindowLong(IntPtr window, int index);

    [DllImport("user32.dll")]
    static extern int SetWindowLong(IntPtr window, int index, int value);
}
