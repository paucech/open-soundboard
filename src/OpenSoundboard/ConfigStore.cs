using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace OpenSoundboard;

/// Le impostazioni in config.json, dentro la cartella dei suoni.
public class ConfigStore(string folder)
{
    static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        RespectNullableAnnotations = true, // un null fuori posto è un file rovinato, non un errore più avanti
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() },
    };

    readonly string path = Path.Combine(folder, "config.json");

    /// SetAside: dove è finito il file rovinato, se lo era.
    public (AppConfig Config, string? SetAside) Load()
    {
        var config = new AppConfig();
        string? setAside = null;
        if (File.Exists(path))
        {
            try
            {
                config = JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(path), Json) ?? throw new JsonException();
            }
            catch (JsonException)
            {
                setAside = Path.Combine(folder, $"config-rovinato-{DateTime.Now:yyyyMMdd-HHmmss}.json");
                File.Move(path, setAside);
            }
        }

        if (config.Groups.Count == 0) config.Groups.Add(new SoundGroup { Name = "Meme" });
        if (config.ActiveGroup < 0 || config.ActiveGroup >= config.Groups.Count) config.ActiveGroup = 0;
        config.MyVolume = Math.Clamp(config.MyVolume, 0, 1);
        config.FriendsVolume = Math.Clamp(config.FriendsVolume, 0, 1);
        var look = config.OverlayLook;
        config.OverlayLook = look with
        {
            X = Math.Clamp(look.X, 0, 1), Y = Math.Clamp(look.Y, 0, 1), Backdrop = Math.Clamp(look.Backdrop, 0, 1), Zoom = Math.Clamp(look.Zoom, 0.6, 2),
        };
        return (config, setAside);
    }

    public void Save(AppConfig config)
    {
        Directory.CreateDirectory(folder);
        var temp = path + ".tmp";
        using (var file = File.Create(temp))
        {
            JsonSerializer.Serialize(file, config, Json);
            file.Flush(flushToDisk: true); // prima sul disco, poi la sostituzione: regge anche se il PC si spegne
        }
        File.Move(temp, path, overwrite: true);
    }
}
