using System.Globalization;

namespace CountdownWidget.Core;

/// <summary>What a card shows: a big value and a small unit after it.</summary>
public readonly record struct CountdownText(string Value, string Unit, bool IsPast);

public static class CountdownFormatter
{
    public static readonly IReadOnlyList<(CountdownFormat Format, string Label)> Formats =
    [
        (CountdownFormat.Days, "Days"),
        (CountdownFormat.WeeksDays, "Weeks and days"),
        (CountdownFormat.MonthsDays, "Months and days"),
        (CountdownFormat.YearsMonthsDays, "Years, months and days"),
        (CountdownFormat.Full, "Days, hours, minutes, seconds"),
        (CountdownFormat.WorkingDays, "Working days (Mon to Fri)"),
    ];

    public static CountdownFormat Next(CountdownFormat format) =>
        (CountdownFormat)(((int)format + 1) % Formats.Count);

    /// <param name="now">Current local time.</param>
    /// <param name="target">Event local time.</param>
    /// <param name="countUp">If the event has passed, count up instead of showing "Done".</param>
    /// <param name="zone">Time zone both times are in (for exact, DST-correct durations). Defaults to local.</param>
    public static CountdownText Format(DateTime now, DateTime target, CountdownFormat format,
        bool countUp = true, TimeZoneInfo? zone = null)
    {
        zone ??= TimeZoneInfo.Local;
        var exact = ToUtc(target, zone) - ToUtc(now, zone);
        bool past = exact < TimeSpan.Zero;
        if (past && !countUp) return new("Done", "", true);

        string suffix = past ? "ago" : "left";
        DateTime from = past ? target : now;
        DateTime to = past ? now : target;
        int days = (to.Date - from.Date).Days;

        if (format == CountdownFormat.Full)
        {
            var s = exact.Duration();
            string clock = $"{s.Hours:00}:{s.Minutes:00}:{s.Seconds:00}";
            return new(s.Days > 0 ? $"{s.Days}d {clock}" : clock, suffix, past);
        }

        if (days == 0) return new("Today", "", past);

        switch (format)
        {
            case CountdownFormat.WeeksDays:
                return new(Join((days / 7, "w"), (days % 7, "d")), suffix, past);

            case CountdownFormat.MonthsDays:
            {
                var (months, rest) = MonthsAndDays(from.Date, to.Date);
                return new(Join((months, "mo"), (rest, "d")), suffix, past);
            }

            case CountdownFormat.YearsMonthsDays:
            {
                var (months, rest) = MonthsAndDays(from.Date, to.Date);
                return new(Join((months / 12, "y"), (months % 12, "mo"), (rest, "d")), suffix, past);
            }

            case CountdownFormat.WorkingDays:
            {
                int work = WorkingDays(from.Date, to.Date);
                return new(N(work), $"{Plural(work, "working day")} {suffix}", past);
            }

            default:
                return new(N(days), $"{Plural(days, "day")} {suffix}", past);
        }
    }

    /// <summary>Footer line, e.g. "until Fri, Jan 1, 2027" or "since Mon, Mar 3, 2025 · 9:30 AM".</summary>
    public static string Footer(DateTime target, bool past)
    {
        var c = CultureInfo.CurrentCulture;
        string text = (past ? "since " : "until ") + target.ToString("ddd, MMM d, yyyy", c);
        if (target.TimeOfDay != TimeSpan.Zero) text += " · " + target.ToString("t", c);
        return text;
    }

    /// <summary>Whole calendar months from <paramref name="from"/> to <paramref name="to"/>, then leftover days.</summary>
    public static (int Months, int Days) MonthsAndDays(DateTime from, DateTime to)
    {
        int months = (to.Year - from.Year) * 12 + to.Month - from.Month;
        if (from.AddMonths(months) > to) months--;
        return (months, (to - from.AddMonths(months)).Days);
    }

    /// <summary>Mon to Fri days after <paramref name="from"/>, up to and including <paramref name="to"/>.</summary>
    public static int WorkingDays(DateTime from, DateTime to)
    {
        int total = (to - from).Days;
        int weeks = total / 7;
        int count = weeks * 5;
        for (int i = weeks * 7 + 1; i <= total; i++)
        {
            var d = from.AddDays(i).DayOfWeek;
            if (d is not (DayOfWeek.Saturday or DayOfWeek.Sunday)) count++;
        }
        return count;
    }

    private static DateTime ToUtc(DateTime t, TimeZoneInfo zone)
    {
        if (t.Kind == DateTimeKind.Utc) return t;
        var local = DateTime.SpecifyKind(t, DateTimeKind.Unspecified);
        if (zone.IsInvalidTime(local)) local = local.AddHours(1); // inside a spring-forward gap
        return TimeZoneInfo.ConvertTimeToUtc(local, zone);
    }

    private static string Join(params (int Amount, string Unit)[] parts)
    {
        var shown = parts.Where(p => p.Amount > 0).Select(p => $"{N(p.Amount)}{p.Unit}").ToList();
        return shown.Count > 0 ? string.Join(" ", shown) : "0d";
    }

    private static string N(int n) => n.ToString("N0", CultureInfo.CurrentCulture);
    private static string Plural(int n, string word) => n == 1 ? word : word + "s";
}
