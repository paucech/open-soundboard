using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Text.Json;

namespace OpenSoundboard.Tests;

public class PhoneTests
{
    static AppConfig Config() => new()
    {
        Groups =
        [
            new() { Name = "a", Sounds = [new() { Name = "vine-boom", Color = "#ED4245", Emoji = "💥" }, new() { Name = "due" }] },
            new() { Name = "b", Sounds = [new() { Name = "tre" }] },
        ],
    };

    [Fact]
    public void Ogni_numero_torna_al_suo_suono_e_gli_altri_a_niente()
    {
        var config = Config();
        for (var g = 0; g < config.Groups.Count; g++)
            for (var s = 0; s < config.Groups[g].Sounds.Count; s++)
                Assert.Same(config.Groups[g].Sounds[s], Remote.Find(config, Remote.NumberOf(g, s)));
        foreach (var wrong in new[] { Remote.StopAll, -1, 1, 999, 1000, 1003, 2002, 3001, int.MinValue, int.MaxValue })
            Assert.Null(Remote.Find(config, wrong));
    }

    [Fact]
    public void Il_telefono_riceve_nomi_colori_e_suono_in_corso()
    {
        var config = Config();
        var state = JsonDocument.Parse(PhonePanel.State(config, [config.Groups[0].Sounds[0].Id])).RootElement;
        var sounds = state.GetProperty("groups")[0].GetProperty("sounds");
        Assert.Equal((1001, "vine boom", "#ED4245", "💥", true), (sounds[0].GetProperty("n").GetInt32(), sounds[0].GetProperty("name").GetString(),
            sounds[0].GetProperty("color").GetString(), sounds[0].GetProperty("emoji").GetString(), sounds[0].GetProperty("playing").GetBoolean()));
        Assert.False(sounds[1].GetProperty("playing").GetBoolean());
    }

    [Fact]
    public async Task I_tocchi_arrivano_al_programma_aperto_anche_dopo_uno_sbagliato()
    {
        var name = $"prova-{Guid.NewGuid()}";
        var arrived = new BlockingCollection<int>();
        using var stop = new CancellationTokenSource();
        var listening = Remote.Listen(name, arrived.Add, stop.Token);

        Assert.True(Remote.Send(name, "1002"));
        Assert.True(Remote.Send(name, "ciao"));
        Assert.True(Remote.Send(name, "0"));
        Assert.True(arrived.TryTake(out var first, 5000));
        Assert.True(arrived.TryTake(out var second, 5000));
        Assert.Equal((1002, 0), (first, second));

        stop.Cancel();
        await listening.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void Se_il_programma_e_chiuso_il_tocco_finisce_e_basta() => Assert.False(Remote.Send($"prova-{Guid.NewGuid()}", "1001"));

    [Fact]
    public async Task Lo_stato_si_ripete_e_chiudendo_si_toglie()
    {
        using var server = new HttpListener();
        var address = $"http://127.0.0.1:{Random.Shared.Next(20000, 60000)}/";
        server.Prefixes.Add(address);
        server.Start();
        async Task<string> Next()
        {
            var context = await server.GetContextAsync().WaitAsync(TimeSpan.FromSeconds(10));
            var body = await new StreamReader(context.Request.InputStream).ReadToEndAsync();
            context.Response.Close();
            return $"{context.Request.HttpMethod} {context.Request.Url!.Query} {body}";
        }

        var panel = new PhonePanel(address, TimeSpan.FromSeconds(1));
        panel.Show("{}");
        Assert.Equal("POST ?ttl=3 {}", await Next());
        Assert.Equal("POST ?ttl=3 {}", await Next());
        var closing = Task.Run(panel.Dispose);
        Assert.Equal("DELETE  ", await Next());
        await closing;
    }
}
