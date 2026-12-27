using System.Net.Http;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Threading.Channels;

namespace OpenSoundboard;

/// Racconta al pannello PhoneBox, su questo PC, quali suoni ci sono e quali stanno andando.
public sealed class PhonePanel : IDisposable
{
    // shortcut: la porta è quella di partenza di PhoneBox, diventa un'impostazione se qualcuno la cambia
    public const string Address = "http://127.0.0.1:8765/api/push/open-soundboard";

    static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    readonly HttpClient http = new(new SocketsHttpHandler { UseProxy = false }) { Timeout = TimeSpan.FromSeconds(3) };
    readonly Channel<string?> states = Channel.CreateBounded<string?>(new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropOldest });
    readonly string address;
    readonly TimeSpan again;
    readonly Task sending;

    /// Ogni again lo stato si ripete: arriva anche se PhoneBox parte dopo, e scade da solo se questo programma sparisce.
    public PhonePanel(string address, TimeSpan again)
    {
        (this.address, this.again) = (address, again);
        sending = Task.Run(Send);
    }

    /// Null toglie i suoni dal telefono.
    public void Show(string? state) => states.Writer.TryWrite(state);

    public static string State(AppConfig config, IReadOnlyCollection<Guid> playing) => JsonSerializer.Serialize(new
    {
        active = config.ActiveGroup,
        groups = config.Groups.Select((group, g) => new
        {
            name = group.Name,
            sounds = group.Sounds.Select((sound, s) => new
            {
                n = Remote.NumberOf(g, s), name = Library.Readable(sound.Name), color = sound.Color, emoji = sound.Emoji, playing = playing.Contains(sound.Id),
            }),
        }),
    }, Json);

    async Task Send()
    {
        string? last = null;
        while (true)
        {
            using var pause = new CancellationTokenSource(again);
            try
            {
                if (!await states.Reader.WaitToReadAsync(pause.Token)) return;
                var before = last;
                if (!states.Reader.TryRead(out last) || last == before) continue;
            }
            catch (OperationCanceledException)
            {
                if (last is null) continue;
            }

            try
            {
                using var answer = last is null
                    ? await http.DeleteAsync(address)
                    : await http.PostAsync($"{address}?ttl={(int)Math.Ceiling(again.TotalSeconds * 2.5)}", new StringContent(last, Encoding.UTF8, "application/json"));
            }
            catch (Exception e) when (e is HttpRequestException or OperationCanceledException)
            {
                // PhoneBox è chiuso: si riprova al prossimo giro.
            }
        }
    }

    public void Dispose()
    {
        Show(null);
        states.Writer.TryComplete();
        sending.Wait(TimeSpan.FromMilliseconds(500)); // se PhoneBox non risponde, lo stato scade da solo
        http.Dispose();
    }
}
