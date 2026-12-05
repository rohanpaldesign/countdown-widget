using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CountdownWidget.Core;
using Wpf.Ui.Appearance;
using Ui = Wpf.Ui.Controls;

namespace CountdownWidget.Views;

public sealed record Option(object Value, string Label, Brush? Brush = null);

/// <summary>Add, edit and delete countdowns. Edits apply to the desktop cards as you type.</summary>
public partial class SettingsWindow : Ui.FluentWindow
{
    private static readonly (string Label, string Hex)[] Colours =
    [
        ("Blue", "#2B88D8"),
        ("Teal", "#00A2AD"),
        ("Green", "#4CA64C"),
        ("Gold", "#D29200"),
        ("Orange", "#F7630C"),
        ("Red", "#E74856"),
        ("Pink", "#E3008C"),
        ("Purple", "#8E6CC8"),
    ];

    public SettingsWindow()
    {
        InitializeComponent();
        SystemThemeWatcher.Watch(this);

        HourBox.ItemsSource = Enumerable.Range(0, 24).Select(h => new Option(h, h.ToString("00"))).ToList();
        MinuteBox.ItemsSource = Enumerable.Range(0, 60).Select(m => new Option(m, m.ToString("00"))).ToList();
        FormatBox.ItemsSource = CountdownFormatter.Formats.Select(f => new Option(f.Format, f.Label)).ToList();

        var accents = new List<Option>
        {
            new("", "System accent", Application.Current.TryFindResource("SystemAccentColorPrimaryBrush") as Brush),
        };
        foreach (var (label, hex) in Colours)
            accents.Add(new(hex, label, new SolidColorBrush(CardWindow.TryParseColor(hex) ?? Colors.Gray)));
        AccentBox.ItemsSource = accents;

        CountdownList.ItemsSource = App.Instance.Countdowns;
        if (CountdownList.Items.Count > 0) CountdownList.SelectedIndex = 0;
        UpdateEditor();
    }

    public void Select(Countdown countdown)
    {
        CountdownList.SelectedItem = countdown;
        CountdownList.ScrollIntoView(countdown);
        TitleBox.Focus();
        TitleBox.SelectAll();
    }

    private void List_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateEditor();

    private void UpdateEditor()
    {
        Editor.DataContext = CountdownList.SelectedItem;
        bool has = CountdownList.SelectedItem != null;
        Editor.Visibility = has ? Visibility.Visible : Visibility.Collapsed;
        EmptyText.Visibility = has ? Visibility.Collapsed : Visibility.Visible;
    }

    private void Add_Click(object sender, RoutedEventArgs e) => Select(App.Instance.AddCountdown());

    private async void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (CountdownList.SelectedItem is not Countdown c) return;
        int index = CountdownList.SelectedIndex;
        if (!await App.Instance.DeleteAsync(c)) return;
        if (CountdownList.Items.Count > 0) CountdownList.SelectedIndex = Math.Min(index, CountdownList.Items.Count - 1);
        UpdateEditor();
    }
}
