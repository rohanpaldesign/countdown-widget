using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using CountdownWidget.Core;
using CountdownWidget.Services;
using Ui = Wpf.Ui.Controls;

namespace CountdownWidget.Views;

/// <summary>One countdown, shown as a small card pinned to the desktop.</summary>
public partial class CardWindow : Window
{
    private const double CardWidth = 264;

    public CardWindow(Countdown model, int index)
    {
        InitializeComponent();
        Model = model;
        Width = CardWidth;
        PlaceAt(index);
        BuildMenu();
        ApplyAccent();
        Refresh();

        model.PropertyChanged += OnModelChanged;
        SourceInitialized += (_, _) => DesktopPin.Pin(this);
        Loaded += (_, _) =>
        {
            // Never act as the app's main window (see App.ApplyTheme): keep the margin transparent.
            if (ReferenceEquals(Application.Current.MainWindow, this)) Application.Current.MainWindow = null;
        };
        Closed += (_, _) => model.PropertyChanged -= OnModelChanged;
    }

    public Countdown Model { get; }

    /// <summary>True when the app closed this card on purpose (deleted or exiting).</summary>
    public bool ClosingByApp { get; set; }

    public void Refresh()
    {
        var text = CountdownFormatter.Format(DateTime.Now, Model.Target, Model.Format, Model.CountUp);
        TitleText.Text = Model.DisplayTitle;
        ValueRun.Text = text.Value;
        UnitRun.Text = text.Unit.Length > 0 ? " " + text.Unit : "";
        FooterText.Text = CountdownFormatter.Footer(Model.Target, text.IsPast);
    }

    private void OnModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(Countdown.Left) or nameof(Countdown.Top)) return;
        if (e.PropertyName == nameof(Countdown.Accent)) ApplyAccent();
        Refresh();
    }

    private void ApplyAccent()
    {
        if (TryParseColor(Model.Accent) is Color color)
            ValueRun.Foreground = new SolidColorBrush(color);
        else
            ValueRun.SetResourceReference(TextElement.ForegroundProperty, "AccentTextFillColorPrimaryBrush");
    }

    internal static Color? TryParseColor(string? hex)
    {
        if (string.IsNullOrWhiteSpace(hex)) return null;
        try { return (Color)ColorConverter.ConvertFromString(hex); }
        catch (FormatException) { return null; }
    }

    private void PlaceAt(int index)
    {
        var screen = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
            SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);

        if (Model.Left is double left && Model.Top is double top && screen.Contains(new Point(left + 40, top + 30)))
        {
            Left = left;
            Top = top;
            return;
        }

        // New card, or its monitor is gone: stack down the right edge of the main screen.
        var work = SystemParameters.WorkArea;
        Left = work.Right - CardWidth - 8;
        Top = work.Top + 8 + (Math.Max(index, 0) % 6) * 140;
    }

    private void Card_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        double startLeft = Left, startTop = Top;
        try { DragMove(); }
        catch (InvalidOperationException) { return; }

        if (Math.Abs(Left - startLeft) > 1 || Math.Abs(Top - startTop) > 1)
        {
            Model.Left = Left;
            Model.Top = Top;
        }
        else
        {
            Model.Format = CountdownFormatter.Next(Model.Format);
        }
    }

    private void BuildMenu()
    {
        var menu = new ContextMenu();
        menu.Items.Add(App.CreateMenuItem("Edit", Ui.SymbolRegular.Edit24, () => App.Instance.OpenSettings(Model)));

        var formats = new MenuItem { Header = "Format", Icon = new Ui.SymbolIcon { Symbol = Ui.SymbolRegular.Clock24 } };
        foreach (var (format, label) in CountdownFormatter.Formats)
        {
            var item = new MenuItem { Header = label, IsCheckable = true, Tag = format };
            item.Click += (_, _) => Model.Format = format;
            formats.Items.Add(item);
        }
        menu.Items.Add(formats);
        menu.Items.Add(new Separator());
        menu.Items.Add(App.CreateMenuItem("Delete", Ui.SymbolRegular.Delete24, async () => await App.Instance.DeleteAsync(Model)));

        menu.Opened += (_, _) =>
        {
            foreach (MenuItem item in formats.Items) item.IsChecked = Equals(item.Tag, Model.Format);
        };
        Card.ContextMenu = menu;
    }
}
