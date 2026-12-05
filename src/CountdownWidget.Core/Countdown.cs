using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace CountdownWidget.Core;

public enum CountdownFormat
{
    Days,
    WeeksDays,
    MonthsDays,
    YearsMonthsDays,
    Full,
    WorkingDays,
}

/// <summary>One countdown event. Changes raise PropertyChanged so cards and storage stay in sync.</summary>
public sealed class Countdown : INotifyPropertyChanged
{
    private string _id = Guid.NewGuid().ToString("N");
    private string _title = "New countdown";
    private string _emoji = "";
    private DateTime _target = DateTime.Today.AddDays(30);
    private CountdownFormat _format = CountdownFormat.Days;
    private string _accent = "";
    private bool _countUp = true;
    private double? _left;
    private double? _top;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Id { get => _id; set => Set(ref _id, value); }
    public string Title { get => _title; set => Set(ref _title, value); }
    public string Emoji { get => _emoji; set => Set(ref _emoji, value); }

    /// <summary>Local wall-clock date and time of the event.</summary>
    public DateTime Target
    {
        get => _target;
        set
        {
            if (!Set(ref _target, DateTime.SpecifyKind(value, DateTimeKind.Unspecified))) return;
            OnChanged(nameof(TargetDate));
            OnChanged(nameof(TargetHour));
            OnChanged(nameof(TargetMinute));
        }
    }

    public CountdownFormat Format { get => _format; set => Set(ref _format, value); }

    /// <summary>Hex colour like "#0F6CBD", or empty for the system accent.</summary>
    public string Accent { get => _accent; set => Set(ref _accent, value ?? ""); }

    /// <summary>When the date has passed: count up ("3 days ago") instead of showing "Done".</summary>
    public bool CountUp { get => _countUp; set => Set(ref _countUp, value); }

    public double? Left { get => _left; set => Set(ref _left, value); }
    public double? Top { get => _top; set => Set(ref _top, value); }

    [JsonIgnore]
    public DateTime TargetDate
    {
        get => Target.Date;
        set => Target = value.Date + Target.TimeOfDay;
    }

    [JsonIgnore]
    public int TargetHour
    {
        get => Target.Hour;
        set => Target = Target.Date.AddHours(Math.Clamp(value, 0, 23)).AddMinutes(Target.Minute);
    }

    [JsonIgnore]
    public int TargetMinute
    {
        get => Target.Minute;
        set => Target = Target.Date.AddHours(Target.Hour).AddMinutes(Math.Clamp(value, 0, 59));
    }

    [JsonIgnore]
    public string DisplayTitle => string.IsNullOrWhiteSpace(Emoji) ? Title : $"{Emoji}  {Title}";

    private bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnChanged(name);
        if (name is nameof(Title) or nameof(Emoji)) OnChanged(nameof(DisplayTitle));
        return true;
    }

    private void OnChanged(string? name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
