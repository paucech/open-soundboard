using System.Globalization;

namespace OpenSoundboard;

/// I tempi come si leggono e si scrivono nel taglio: "0:12,40".
public static class TimeText
{
    public static string Format(double seconds)
    {
        var time = TimeSpan.FromMilliseconds(Math.Round(seconds * 100) * 10);
        return time.ToString(time.TotalHours >= 1 ? @"h\:mm\:ss\,ff" : @"m\:ss\,ff");
    }

    /// Accetta "90", "1:30,5" e "1:02:03,4", con la virgola o con il punto.
    public static bool TryParse(string text, out double seconds)
    {
        seconds = 0;
        var parts = text.Trim().Replace(',', '.').Split(':');
        if (parts.Length > 3) return false;
        for (var i = 0; i < parts.Length; i++)
        {
            var style = i == parts.Length - 1 ? NumberStyles.AllowDecimalPoint : NumberStyles.None;
            if (!decimal.TryParse(parts[i], style, CultureInfo.InvariantCulture, out var value) || (i > 0 && value >= 60)) return false;
            seconds = seconds * 60 + (double)value;
        }
        return true;
    }
}
