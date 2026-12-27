using System.Runtime.CompilerServices;

namespace OpenSoundboard;

static class Program
{
    /// Un tocco sul telefono apre un secondo processo: porta il numero a quello già aperto e finisce, senza caricare WPF.
    [STAThread]
    static void Main(string[] args)
    {
        if (args is [Remote.Argument, var number]) Remote.Send(Remote.PipeName, number);
        else OpenWindow();
    }

    [MethodImpl(MethodImplOptions.NoInlining)] // dentro Main, WPF si caricherebbe anche per un tocco
    static void OpenWindow() => App.Main();
}
