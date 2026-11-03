using System.Globalization;

namespace Launcher.Core;

/// <summary>
/// Formats an estimated time left as a short, calm label: "40 s", "3 min",
/// "1 h 05 min". Unit symbols (s, min, h) read the same in most languages, so the
/// surrounding words stay in the translatable branding string.
/// </summary>
public static class TimeLeftFormatter
{
    /// <summary>
    /// Rounds up so the estimate never promises less than it takes: seconds to the
    /// next 5 s under a minute, then whole minutes.
    /// </summary>
    public static string Format(TimeSpan timeLeft)
    {
        var seconds = Math.Max(0, Math.Ceiling(timeLeft.TotalSeconds));
        if (seconds < 60)
        {
            var rounded = Math.Max(5, Math.Ceiling(seconds / 5) * 5);
            return rounded >= 60 ? "1 min" : string.Create(CultureInfo.InvariantCulture, $"{rounded:0} s");
        }

        var minutes = (long)Math.Ceiling(seconds / 60);
        return minutes < 60
            ? string.Create(CultureInfo.InvariantCulture, $"{minutes} min")
            : string.Create(CultureInfo.InvariantCulture, $"{minutes / 60} h {minutes % 60:00} min");
    }
}
