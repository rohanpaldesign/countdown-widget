using System.Globalization;
using CountdownWidget.Core;
using Xunit;

namespace CountdownWidget.Tests;

public class CountdownFormatterTests
{
    private static readonly TimeZoneInfo Utc = TimeZoneInfo.Utc;

    public CountdownFormatterTests() => CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");

    private static CountdownText F(string now, string target, CountdownFormat f, bool countUp = true, TimeZoneInfo? z = null) =>
        CountdownFormatter.Format(DateTime.Parse(now, CultureInfo.InvariantCulture),
            DateTime.Parse(target, CultureInfo.InvariantCulture), f, countUp, z ?? Utc);

    [Fact]
    public void Days_counts_calendar_days()
    {
        var r = F("2027-01-01 10:00", "2027-01-11", CountdownFormat.Days);
        Assert.Equal(("10", "days left", false), (r.Value, r.Unit, r.IsPast));
    }

    [Fact]
    public void Days_singular_for_tomorrow() =>
        Assert.Equal("day left", F("2027-01-01 23:00", "2027-01-02", CountdownFormat.Days).Unit);

    [Fact]
    public void Same_day_shows_today() =>
        Assert.Equal("Today", F("2027-01-01 08:00", "2027-01-01 18:00", CountdownFormat.Days).Value);

    [Fact]
    public void Weeks_and_days() =>
        Assert.Equal("2w 3d", F("2027-01-01", "2027-01-18", CountdownFormat.WeeksDays).Value);

    [Fact]
    public void Months_from_month_end_clamp() =>
        Assert.Equal("1mo 1d", F("2027-01-31", "2027-03-01", CountdownFormat.MonthsDays).Value);

    [Fact]
    public void Months_leap_day() =>
        Assert.Equal("1mo", F("2028-01-31", "2028-02-29", CountdownFormat.MonthsDays).Value);

    [Fact]
    public void Years_months_days() =>
        Assert.Equal("1y 2mo 14d", F("2027-01-01", "2028-03-15", CountdownFormat.YearsMonthsDays).Value);

    [Fact]
    public void Working_days_skip_weekend()
    {
        // Thu 7 Jan 2027 -> Mon 11 Jan 2027: Fri + Mon
        var r = F("2027-01-07", "2027-01-11", CountdownFormat.WorkingDays);
        Assert.Equal(("2", "working days left"), (r.Value, r.Unit));
    }

    [Fact]
    public void Working_days_full_weeks() =>
        Assert.Equal(10, CountdownFormatter.WorkingDays(new DateTime(2027, 1, 4), new DateTime(2027, 1, 18)));

    [Fact]
    public void Past_counts_up()
    {
        var r = F("2027-01-11", "2027-01-01", CountdownFormat.Days);
        Assert.Equal(("10", "days ago", true), (r.Value, r.Unit, r.IsPast));
    }

    [Fact]
    public void Past_without_count_up_is_done() =>
        Assert.Equal("Done", F("2027-01-11", "2027-01-01", CountdownFormat.Days, countUp: false).Value);

    [Fact]
    public void Full_shows_clock() =>
        Assert.Equal("1d 02:03:04", F("2027-01-01 00:00:00", "2027-01-02 02:03:04", CountdownFormat.Full).Value);

    [Fact]
    public void Full_is_dst_correct()
    {
        // US clocks spring forward on Sun 14 Mar 2027, so noon to noon is 23 real hours.
        var la = TimeZoneInfo.FindSystemTimeZoneById("America/Los_Angeles");
        Assert.Equal("23:00:00", F("2027-03-13 12:00", "2027-03-14 12:00", CountdownFormat.Full, z: la).Value);
    }

    [Fact]
    public void Next_cycles_back_to_days() =>
        Assert.Equal(CountdownFormat.Days, CountdownFormatter.Next(CountdownFormat.WorkingDays));

    [Fact]
    public void Footer_shows_time_when_set()
    {
        Assert.Equal("until Fri, Jan 1, 2027", CountdownFormatter.Footer(new DateTime(2027, 1, 1), false));
        // ICU may put a narrow no-break space before AM, so only check the start.
        Assert.StartsWith("since Fri, Jan 1, 2027 · 9:30", CountdownFormatter.Footer(new DateTime(2027, 1, 1, 9, 30, 0), true));
    }
}
