using System.IO;
using System.IO.Pipes;
using System.Text;

namespace OpenSoundboard;

/// I tocchi dal telefono. PhoneBox avvia OpenSoundboard.exe --suona 1002: un canale di Windows lo porta al programma aperto.
/// Nessun tasto simulato, e il canale accetta solo programmi dello stesso utente.
public static class Remote
{
    public const string Argument = "--suona";
    public const string PipeName = "Open Soundboard, suoni dal telefono";
    /// Il numero che ferma tutto.
    public const int StopAll = 0;
    const int PerGroup = 1000;

    /// Gruppo e posto del suono: 1002 è il secondo suono del primo gruppo.
    public static int NumberOf(int group, int sound) => (group + 1) * PerGroup + sound + 1;

    public static SoundItem? Find(AppConfig config, int number) =>
        config.Groups.ElementAtOrDefault(number / PerGroup - 1)?.Sounds.ElementAtOrDefault(number % PerGroup - 1);

    /// Falso se il programma non è aperto.
    public static bool Send(string pipeName, string number)
    {
        try
        {
            using var pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.Out, PipeOptions.CurrentUserOnly);
            pipe.Connect(1000);
            pipe.Write(Encoding.UTF8.GetBytes(number));
            return true;
        }
        catch (Exception e) when (e is TimeoutException or IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// Ascolta finché il programma è aperto. Quello che arriva e non è un numero si ignora.
    public static async Task Listen(string pipeName, Action<int> run, CancellationToken stop)
    {
        while (!stop.IsCancellationRequested)
        {
            try
            {
                using var pipe = new NamedPipeServerStream(pipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                while (true) // sempre lo stesso canale: rifacendolo, un tocco arrivato in quel momento si perderebbe
                {
                    await pipe.WaitForConnectionAsync(stop).ConfigureAwait(false);
                    if (await ReadNumber(pipe, stop).ConfigureAwait(false) is { } number) run(number);
                    pipe.Disconnect();
                }
            }
            catch (OperationCanceledException)
            {
                // Il programma si chiude.
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                await Task.Delay(1000, CancellationToken.None).ConfigureAwait(false); // senza pausa, un canale occupato terrebbe impegnato il processore
            }
        }
    }

    static async Task<int?> ReadNumber(Stream pipe, CancellationToken stop)
    {
        using var tooLong = CancellationTokenSource.CreateLinkedTokenSource(stop);
        tooLong.CancelAfter(1000); // chi si collega e tace non deve bloccare i tocchi dopo
        var text = new byte[16]; // un numero ci sta, un messaggio più lungo no
        var length = 0;
        try
        {
            while (length < text.Length && await pipe.ReadAsync(text.AsMemory(length), tooLong.Token).ConfigureAwait(false) is > 0 and var read) length += read;
        }
        catch (OperationCanceledException) when (!stop.IsCancellationRequested)
        {
            return null;
        }
        return int.TryParse(text.AsSpan(0, length), out var number) ? number : null;
    }
}
