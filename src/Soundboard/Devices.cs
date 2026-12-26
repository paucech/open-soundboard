using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace Soundboard;

public record AudioDevice(string Id, string Name);

public static class Devices
{
    /// Le uscite attive, con quella predefinita di Windows per prima.
    public static IReadOnlyList<AudioDevice> List()
    {
        using var enumerator = new MMDeviceEnumerator();
        var active = enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active)
            .Select(d => new AudioDevice(d.ID, d.FriendlyName)).ToList();
        if (active.Count == 0) return active;

        var defaultId = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia).ID;
        return [.. active.OrderByDescending(d => d.Id == defaultId)];
    }

    public static string? GuessHeadphones(IReadOnlyList<AudioDevice> devices) =>
        (devices.FirstOrDefault(d => d.Name.StartsWith("Cuffie", StringComparison.OrdinalIgnoreCase))
            ?? devices.FirstOrDefault(d => !IsCable(d)))?.Id;

    public static string? GuessCable(IReadOnlyList<AudioDevice> devices) => devices.FirstOrDefault(IsCable)?.Id;

    // Non basta "CABLE": VB-Cable crea anche altre uscite, per esempio "CABLE In 16 Ch".
    static bool IsCable(AudioDevice device) => device.Name.StartsWith("CABLE Input", StringComparison.OrdinalIgnoreCase);

    public static IWavePlayer Open(string id)
    {
        using var enumerator = new MMDeviceEnumerator();
        return new WasapiPlayerBuilder().WithDevice(enumerator.GetDevice(id)).WithLatency(50).Build();
    }
}
