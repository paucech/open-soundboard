using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;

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
        Plate.Background = new SolidColorBrush(((SolidColorBrush)FindResource("Well")).Color) { Opacity = look.Backdrop };
        GroupText.Text = group.Name;
        DockPanel.SetDock(GroupText, look.Horizontal ? Dock.Left : Dock.Top);
        SoundsPanel.Orientation = look.Horizontal ? Orientation.Horizontal : Orientation.Vertical;
        Grid.SetIsSharedSizeScope(SoundsPanel, !look.Horizontal); // in verticale i nomi restano incolonnati
        SoundsPanel.Children.Clear();
        if (look.Sounds)
        {
            foreach (var item in group.Sounds) SoundsPanel.Children.Add(Row(item));
            if (group.Sounds.Count == 0) SoundsPanel.Children.Add(new TextBlock { Text = "Nessun suono", Margin = RowMargin });
        }
        Place();
        Show();
    }

    Thickness RowMargin => look.Horizontal ? new(16, 3, 0, 3) : new(0, 7, 16, 0);

    Grid Row(SoundItem item)
    {
        var color = Palette.Brush(item.Color);
        FrameworkElement mark = look.Keys && item.Hotkey is { } key
            ? new Border
            {
                Background = color, CornerRadius = new(6), Padding = new(7, 1, 7, 2),
                Child = new TextBlock { Text = key.ToString(), Foreground = (Brush)FindResource("Ink"), FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center },
            }
            : new Ellipse { Fill = color, Width = 10, Height = 10 };
        var name = new TextBlock
        {
            Text = $"{item.Emoji} {MainWindow.Readable(item.Name)}".Trim(), Margin = new(9, 0, 0, 0), MaxWidth = 230,
            TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center,
        };
        Grid.SetColumn(name, 1);
        return new Grid
        {
            Margin = RowMargin,
            ColumnDefinitions = { new() { Width = GridLength.Auto, SharedSizeGroup = "Mark" }, new() { Width = GridLength.Auto } },
            Children = { mark, name },
        };
    }

    void Place()
    {
        Left = look.X * (SystemParameters.PrimaryScreenWidth - ActualWidth);
        Top = look.Y * (SystemParameters.PrimaryScreenHeight - ActualHeight);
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
