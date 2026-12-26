using System.IO;
using System.Windows;

namespace Soundboard;

public partial class App : Application
{
    Mutex? onlyOne;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        onlyOne = new Mutex(initiallyOwned: true, "Soundboard per Discord", out var first);
        if (!first)
        {
            MessageBox.Show("Soundboard è già aperta.", "Soundboard");
            Shutdown();
            return;
        }

        try
        {
            new MainWindow(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyMusic), "Soundboard")).Show();
        }
        catch (Exception error)
        {
            MessageBox.Show($"Soundboard non riesce a partire: {error.Message}", "Soundboard");
            Shutdown();
        }
    }
}
