using System.Globalization;
using System.Text.RegularExpressions;

namespace CarDealer.Core.Models;

/// <summary>One day in the opening hours editor.</summary>
public class DayHours
{
    public bool Open { get; set; }
    public TimeOnly? From { get; set; }
    public TimeOnly? To { get; set; }
}

/// <summary>
/// The opening hours editor (a row per day). Saved as the same text the website shows,
/// e.g. "Mon-Fri: 9am-6pm\nSat: 9am-5pm\nSun: Closed", so older text and configuration values still work.
/// </summary>
public partial class OpeningHoursForm
{
    public static readonly string[] DayNames = ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"];

    /// <summary>Off = no days are saved (nothing shown, or the server setting is used).</summary>
    public bool Show { get; set; }

    /// <summary>Monday to Sunday.</summary>
    public List<DayHours> Days { get; set; } = [];

    /// <summary>Anything that isn't a day, e.g. "Bank holidays: by appointment".</summary>
    public string? Note { get; set; }

    /// <summary>Reads saved text. Lines that aren't days and times are kept in the note, so nothing is lost.</summary>
    public static OpeningHoursForm Parse(string? text)
    {
        var form = new OpeningHoursForm { Days = DefaultDays() };
        var found = new DayHours?[7];
        var notes = new List<string>();
        foreach (var line in (text ?? "").Replace("\\n", "\n").Split(['\n', '\r', '|'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var m = DayLine().Match(line);
            var hours = m.Success ? ReadHours(m) : null;
            if (hours is null)
            {
                notes.Add(line);
                continue;
            }
            var first = DayIndex(m.Groups["first"].Value);
            var last = m.Groups["last"].Success ? DayIndex(m.Groups["last"].Value) : first;
            for (var d = first; ; d = (d + 1) % 7)
            {
                found[d] = hours;
                if (d == last) break;
            }
        }

        if (found.Any(d => d is not null))
        {
            form.Show = true;
            for (var d = 0; d < 7; d++)
            {
                // Closed days keep the usual times in the boxes, ready for when the day is switched on.
                if (found[d] is { Open: true } h)
                    form.Days[d] = new DayHours { Open = true, From = h.From, To = h.To };
                else
                    form.Days[d].Open = false;
            }
        }
        form.Note = notes.Count == 0 ? null : string.Join("\n", notes);
        return form;
    }

    /// <summary>What's wrong with the form, in words for the person filling it in.</summary>
    public IEnumerable<string> Errors()
    {
        if (!Show) yield break;
        for (var d = 0; d < Math.Min(Days.Count, 7); d++)
        {
            var day = Days[d];
            if (!day.Open) continue;
            if (day.From is null || day.To is null)
                yield return $"Opening hours: enter an opening and a closing time for {DayNames[d]}, or switch it to closed.";
            else if (day.To <= day.From)
                yield return $"Opening hours: {DayNames[d]}'s closing time must be after its opening time.";
        }
    }

    /// <summary>The text that's saved and shown. Days in a row with the same hours share a line.</summary>
    public string? ToText()
    {
        var lines = new List<string>();
        if (Show && Days.Count == 7)
        {
            var texts = Days.Select(d => d is { Open: true, From: TimeOnly f, To: TimeOnly t } ? Time(f) + "-" + Time(t) : "Closed").ToList();
            for (var start = 0; start < 7;)
            {
                var end = start;
                while (end < 6 && texts[end + 1] == texts[start]) end++;
                lines.Add((start == end ? Short(start) : Short(start) + "-" + Short(end)) + ": " + texts[start]);
                start = end + 1;
            }
        }
        lines.AddRange((Note ?? "").Split(['\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        return lines.Count == 0 ? null : string.Join("\n", lines);
    }

    private static List<DayHours> DefaultDays() =>
        Enumerable.Range(0, 7).Select(d => new DayHours { Open = d < 6, From = new TimeOnly(d == 6 ? 10 : 9, 0), To = new TimeOnly(d < 5 ? 18 : d == 5 ? 17 : 16, 0) }).ToList();

    private static string Short(int day) => DayNames[day][..3];

    private static int DayIndex(string name) => Array.FindIndex(DayNames, d => d.StartsWith(name[..3], StringComparison.OrdinalIgnoreCase));

    private static string Time(TimeOnly t) =>
        t.ToString(t.Minute == 0 ? "htt" : "h:mmtt", CultureInfo.InvariantCulture).ToLowerInvariant();

    private static DayHours? ReadHours(Match m)
    {
        if (m.Groups["closed"].Success)
            return new DayHours();
        var from = ReadTime(m.Groups["from"].Value);
        var to = ReadTime(m.Groups["to"].Value);
        if (from is null || to is null)
            return null;
        // "9-6" means 9am to 6pm.
        if (to <= from && to.Value.Hour < 12 && !m.Groups["to"].Value.Contains('m', StringComparison.OrdinalIgnoreCase))
            to = to.Value.AddHours(12);
        return to > from ? new DayHours { Open = true, From = from, To = to } : null;
    }

    private static TimeOnly? ReadTime(string value)
    {
        var m = TimeText().Match(value);
        var hour = int.Parse(m.Groups["h"].Value, CultureInfo.InvariantCulture);
        var minute = m.Groups["m"].Success ? int.Parse(m.Groups["m"].Value, CultureInfo.InvariantCulture) : 0;
        var half = m.Groups["half"].Value.ToLowerInvariant();
        if (hour > 23 || minute > 59 || (half.Length > 0 && hour is (0 or > 12)))
            return null;
        if (half == "pm" && hour < 12) hour += 12;
        if (half == "am" && hour == 12) hour = 0;
        return new TimeOnly(hour, minute);
    }

    private const string Day = "mon(?:day)?|tue(?:s|sday)?|wed(?:nesday)?|thu(?:r|rs|rsday)?|fri(?:day)?|sat(?:urday)?|sun(?:day)?";
    private const string ClockTime = @"\d{1,2}(?:[:.]\d{2})?\s*(?:am|pm)?";

    [GeneratedRegex($@"^(?<first>{Day})(?:\s*(?:-|–|—|to)\s*(?<last>{Day}))?(?:\s*:\s*|\s+)(?:(?<closed>closed)|(?<from>{ClockTime})\s*(?:-|–|—|to)\s*(?<to>{ClockTime}))$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DayLine();

    [GeneratedRegex(@"^(?<h>\d{1,2})(?:[:.](?<m>\d{2}))?\s*(?<half>am|pm)?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex TimeText();
}
