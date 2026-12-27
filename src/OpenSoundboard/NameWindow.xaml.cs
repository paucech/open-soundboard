using System.Windows;
using System.Windows.Controls;

namespace OpenSoundboard;

public partial class NameWindow : Window
{
    NameWindow() => InitializeComponent();

    /// Il nome scritto, o null se si annulla.
    public static string? Ask(Window owner, string title, string name = "")
    {
        var window = new NameWindow { Owner = owner, Title = title };
        window.NameBox.Text = name;
        window.NameBox.SelectAll();
        return window.ShowDialog() == true ? window.NameBox.Text.Trim() : null;
    }

    void Name_Changed(object sender, TextChangedEventArgs e) =>
        SaveButton.IsEnabled = !string.IsNullOrWhiteSpace(NameBox.Text);

    void Save_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}
