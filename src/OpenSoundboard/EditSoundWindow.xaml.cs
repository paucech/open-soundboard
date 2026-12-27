using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace OpenSoundboard;

/// Nome, colore, emoji e tasto di un suono. Il suono cambia solo con "Salva".
public partial class EditSoundWindow : Window
{
    readonly AppConfig config;
    readonly SoundGroup group;
    readonly SoundItem item;

    public EditSoundWindow(AppConfig config, SoundGroup group, SoundItem item)
    {
        (this.config, this.group, this.item) = (config, group, item);
        InitializeComponent();
        foreach (var (name, value) in Palette.Colors)
        {
            var swatch = new RadioButton { Background = Palette.Brush(value), Tag = value, IsChecked = value == item.Color, ToolTip = name };
            AutomationProperties.SetName(swatch, name);
            ColorsPanel.Children.Add(swatch);
        }
        NameBox.Text = item.Name;
        NameBox.SelectAll();
        EmojiBox.Text = item.Emoji;
        HotkeyField.Hotkey = item.Hotkey;
    }

    void Field_Changed(object sender, TextChangedEventArgs e)
    {
        var problem = HotkeyField.Hotkey is not { } key || Library.IsFree(config, group, key, except: item) ? null
            : config.Reserved.Contains(key) ? $"{key} serve già ad altro: guarda in Impostazioni, Tasti."
            : $"{key} è già di un altro suono di questo gruppo.";
        HotkeyHint.Text = problem ?? $"{HotkeyBox.Help} {HotkeyField.Hotkey?.Note}";
        HotkeyHint.Foreground = (Brush)FindResource(problem is null ? "Quiet" : "Wrong");
        SaveButton.IsEnabled = problem is null && !string.IsNullOrWhiteSpace(NameBox.Text);
    }

    void RemoveHotkey_Click(object sender, RoutedEventArgs e) => HotkeyField.Hotkey = null;

    void Save_Click(object sender, RoutedEventArgs e)
    {
        item.Name = NameBox.Text.Trim();
        item.Color = ColorsPanel.Children.OfType<RadioButton>().FirstOrDefault(s => s.IsChecked == true)?.Tag as string ?? item.Color;
        item.Emoji = string.IsNullOrWhiteSpace(EmojiBox.Text) ? null : EmojiBox.Text.Trim();
        item.Hotkey = HotkeyField.Hotkey;
        DialogResult = true;
    }
}
