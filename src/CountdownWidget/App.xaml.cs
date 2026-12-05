using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using CountdownWidget.Core;
using CountdownWidget.Services;
using CountdownWidget.Views;
using Microsoft.Win32;
using Wpf.Ui.Appearance;
using Forms = System.Windows.Forms;
using Ui = Wpf.Ui.Controls;

namespace CountdownWidget;

public partial class App : Application
{
    private const string MutexName = "CountdownWidget.SingleInstance";
    private const string SignalName = "CountdownWidget.ShowSettings";

    private readonly Dictionary<Countdown, CardWindow> _cards = new();
    private Mutex? _mutex;
    private EventWaitHandle? _signal;
    private Forms.NotifyIcon? _tray;
    private SettingsWindow? _settings;
    private DispatcherTimer? _saveTimer;
    private DispatcherTimer? _tick;
    private bool _exiting;

    public static App Instance => (App)Current;

    public ObservableCollection<Countdown> Countdowns { get; } = new();

    protected override void OnStartup(StartupEventArgs e)
    {
        _mutex = new Mutex(true, MutexName, out bool firstInstance);
        if (!firstInstance)
        {
            // Already running: ask that copy to open its settings, then quit.
            try { EventWaitHandle.OpenExisting(SignalName).Set(); } catch (WaitHandleCannotBeOpenedException) { }
            _mutex.Dispose();
            _mutex = null;
            Shutdown();
            return;
        }

        base.OnStartup(e);
        ListenForSecondInstance();

        ApplyTheme();
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;

        var saved = Store.Load();
        foreach (var c in saved ?? new List<Countdown> { Sample() }) Countdowns.Add(c);
        Countdowns.CollectionChanged += OnCountdownsChanged;
        for (int i = 0; i < Countdowns.Count; i++) Track(Countdowns[i], i);

        _saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _saveTimer.Tick += (_, _) => { _saveTimer.Stop(); SaveNow(); };

        _tick = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _tick.Tick += (_, _) => { foreach (var card in _cards.Values) card.Refresh(); };
        _tick.Start();

        StartupRegistration.Refresh();
        CreateTray();

        if (saved is null)
        {
            SaveNow();
            OpenSettings();
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        _mutex?.ReleaseMutex();
        _mutex?.Dispose();
        base.OnExit(e);
    }

    // ---- countdowns -------------------------------------------------------

    public Countdown AddCountdown()
    {
        var c = new Countdown { Title = "New countdown", Target = DateTime.Today.AddDays(30) };
        Countdowns.Add(c);
        return c;
    }

    public async Task<bool> DeleteAsync(Countdown c)
    {
        var box = new Ui.MessageBox
        {
            Title = "Delete countdown",
            Content = $"Delete \"{c.Title}\"? This can't be undone.",
            PrimaryButtonText = "Delete",
            PrimaryButtonAppearance = Ui.ControlAppearance.Danger,
            SecondaryButtonText = "",
            IsSecondaryButtonEnabled = false,
            CloseButtonText = "Cancel",
        };
        if (await box.ShowDialogAsync() != Ui.MessageBoxResult.Primary) return false;
        Countdowns.Remove(c);
        return true;
    }

    private static Countdown Sample() => new()
    {
        Title = "New Year",
        Emoji = "🎆",
        Target = new DateTime(DateTime.Today.Year + 1, 1, 1),
        Format = CountdownFormat.Days,
    };

    private void Track(Countdown c, int index)
    {
        c.PropertyChanged += OnCountdownChanged;
        ShowCard(c, index);
    }

    private void ShowCard(Countdown c, int index)
    {
        var card = new CardWindow(c, index);
        card.Closed += (_, _) =>
        {
            _cards.Remove(c);
            // The system can destroy the card (e.g. when Explorer restarts); bring it back.
            if (!card.ClosingByApp && !_exiting && Countdowns.Contains(c))
                Dispatcher.BeginInvoke(() => ShowCard(c, Countdowns.IndexOf(c)), DispatcherPriority.Background);
        };
        _cards[c] = card;
        card.Show();
    }

    private void CloseCard(Countdown c)
    {
        c.PropertyChanged -= OnCountdownChanged;
        if (_cards.TryGetValue(c, out var card))
        {
            card.ClosingByApp = true;
            card.Close();
        }
    }

    private void OnCountdownsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems != null) foreach (Countdown c in e.OldItems) CloseCard(c);
        if (e.NewItems != null) foreach (Countdown c in e.NewItems) Track(c, Countdowns.IndexOf(c));
        ScheduleSave();
    }

    private void OnCountdownChanged(object? sender, PropertyChangedEventArgs e) => ScheduleSave();

    private void ScheduleSave()
    {
        if (_saveTimer is null) return;
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    private void SaveNow()
    {
        try { Store.Save(Countdowns); }
        catch (Exception ex) { _tray?.ShowBalloonTip(5000, "Countdown Widget", "Couldn't save: " + ex.Message, Forms.ToolTipIcon.Warning); }
    }

    // ---- theme ------------------------------------------------------------

    private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category is UserPreferenceCategory.General or UserPreferenceCategory.Color or UserPreferenceCategory.VisualStyle)
            Dispatcher.BeginInvoke(ApplyTheme);
    }

    private void ApplyTheme()
    {
        // WPF-UI paints a Mica backdrop onto Application.MainWindow when it applies a theme.
        // WPF makes the first window created the MainWindow, which is a card; the backdrop would
        // fill the card's transparent margin with a grey box. Only the settings window may be main.
        MainWindow = _settings;
        ApplicationThemeManager.ApplySystemTheme(true);
        var bg = TryFindResource("ApplicationBackgroundColor") is Color c ? c : Color.FromRgb(0x20, 0x20, 0x20);
        var brush = new SolidColorBrush(Color.FromArgb(0xF0, bg.R, bg.G, bg.B));
        brush.Freeze();
        Resources["WidgetBackgroundBrush"] = brush;
    }

    // ---- tray & settings --------------------------------------------------

    private void CreateTray()
    {
        _tray = new Forms.NotifyIcon
        {
            Icon = LoadTrayIcon(),
            Text = "Countdown Widget",
            Visible = true,
        };
        _tray.MouseClick += (_, a) =>
        {
            if (a.Button == Forms.MouseButtons.Left) OpenSettings();
            else if (a.Button == Forms.MouseButtons.Right) ShowTrayMenu();
        };
    }

    private static System.Drawing.Icon LoadTrayIcon()
    {
        var info = GetResourceStream(new Uri("pack://application:,,,/Assets/app.ico"));
        if (info is null) return System.Drawing.SystemIcons.Application;
        using var stream = info.Stream;
        return new System.Drawing.Icon(stream, Forms.SystemInformation.SmallIconSize);
    }

    private void ShowTrayMenu()
    {
        var menu = new ContextMenu { Placement = PlacementMode.MousePoint };
        menu.Items.Add(CreateMenuItem("Add countdown", Ui.SymbolRegular.Add24, () => OpenSettings(AddCountdown())));
        menu.Items.Add(CreateMenuItem("Manage countdowns", Ui.SymbolRegular.Settings24, () => OpenSettings()));
        menu.Items.Add(new Separator());

        var startup = new MenuItem { Header = "Start with Windows", IsCheckable = true, IsChecked = StartupRegistration.IsEnabled };
        startup.Click += (_, _) => StartupRegistration.SetEnabled(startup.IsChecked);
        menu.Items.Add(startup);

        menu.Items.Add(new Separator());
        menu.Items.Add(CreateMenuItem("Exit", Ui.SymbolRegular.Power24, ExitApp));

        // A tray menu only closes on click-away if its popup owns the foreground.
        menu.Opened += (_, _) =>
        {
            if (PresentationSource.FromVisual(menu) is HwndSource source) DesktopPin.SetForegroundWindow(source.Handle);
        };
        menu.IsOpen = true;
    }

    internal static MenuItem CreateMenuItem(string header, Ui.SymbolRegular symbol, Action onClick)
    {
        var item = new MenuItem { Header = header, Icon = new Ui.SymbolIcon { Symbol = symbol } };
        item.Click += (_, _) => onClick();
        return item;
    }

    public void OpenSettings(Countdown? select = null)
    {
        if (_settings is null)
        {
            _settings = new SettingsWindow();
            MainWindow = _settings;
            _settings.Closed += (_, _) => { _settings = null; SaveNow(); };
            _settings.Show();
        }
        if (_settings.WindowState == WindowState.Minimized) _settings.WindowState = WindowState.Normal;
        _settings.Activate();
        if (select != null) _settings.Select(select);
    }

    private void ExitApp()
    {
        _exiting = true;
        _saveTimer?.Stop();
        SaveNow();
        foreach (var c in _cards.Keys.ToList()) CloseCard(c);
        _settings?.Close();
        Shutdown();
    }

    private void ListenForSecondInstance()
    {
        _signal = new EventWaitHandle(false, EventResetMode.AutoReset, SignalName);
        var thread = new Thread(() =>
        {
            while (_signal.WaitOne()) Dispatcher.BeginInvoke(() => OpenSettings());
        })
        { IsBackground = true, Name = "SecondInstanceListener" };
        thread.Start();
    }
}
