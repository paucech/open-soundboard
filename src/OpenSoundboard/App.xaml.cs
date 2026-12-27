using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;

namespace OpenSoundboard;

public partial class App : Application
{
    const string GuardArgument = "--ridai-la-voce";

    Mutex? onlyOne;
    EventWaitHandle? openAgain; // lo fa scattare chi apre il programma quando è già in background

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

        await Microphone.GiveBack(cableId, Devices.MuteListened);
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

        // Il nome è quello di quando si chiamava Soundboard: così la vecchia e la nuova non si rubano i tasti.
        onlyOne = new Mutex(initiallyOwned: true, "Soundboard per Discord", out var first);
        openAgain = new EventWaitHandle(false, EventResetMode.AutoReset, "Open Soundboard, apri la finestra");
        if (!first)
        {
            AllowSetForegroundWindow(-1); // il primo piano ce l'ha questo processo: lo cede a quello già aperto
            openAgain.Set();
            Shutdown();
            return;
        }

        try
        {
            var window = new MainWindow(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyMusic), "Open Soundboard"));
            window.Show();
            ThreadPool.RegisterWaitForSingleObject(openAgain, (_, _) => Dispatcher.BeginInvoke(window.Open), null, Timeout.Infinite, executeOnlyOnce: false);
        }
        catch (Exception error)
        {
            MessageBox.Show($"Open Soundboard non riesce a partire: {error.Message}", "Open Soundboard");
            Shutdown();
        }
    }

    [DllImport("user32.dll")]
    static extern bool AllowSetForegroundWindow(int processId);
}
