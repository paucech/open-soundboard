using System.Diagnostics;
using System.IO;
using System.Windows;

namespace Soundboard;

public partial class App : Application
{
    const string GuardArgument = "--ridai-la-voce";

    Mutex? onlyOne;

    /// Un secondo processo che aspetta la fine di questo, comunque finisca, e ridà agli amici la voce di Windows.
    /// Il muto infatti resta in Windows: se il programma crollasse, gli amici non mi sentirebbero più.
    public static void StartGuard(string cableId) =>
        Process.Start(Environment.ProcessPath!, [GuardArgument, $"{Environment.ProcessId}", cableId]).Dispose();

    async void Guard(int processId, string cableId)
    {
        try
        {
            using var program = Process.GetProcessById(processId);
            await program.WaitForExitAsync();
        }
        catch (ArgumentException)
        {
            // È già finito.
        }

        try
        {
            Devices.MuteListened(cableId, false);
        }
        catch (Exception)
        {
            // L'uscita non c'è più, e nemmeno la voce che ci arrivava.
        }
        Shutdown();
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args is [GuardArgument, var processId, var cableId])
        {
            Guard(int.Parse(processId), cableId);
            return;
        }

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
