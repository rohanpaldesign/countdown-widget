# Countdown Widget: project context

Windows desktop countdown widgets. WPF on .NET 8 with WPF-UI 4.x for the Fluent look.

## Layout
- `src/CountdownWidget.Core`: plain net8.0 library. Holds the `Countdown` model (INotifyPropertyChanged, JSON-serialised) and `CountdownFormatter`, which does all the date math. Keep logic here so it stays unit-testable on any OS.
- `src/CountdownWidget`: the WPF app.
  - `App.xaml.cs`: single instance (mutex, plus an event that tells the running copy to open settings), tray icon (WinForms NotifyIcon with a WPF ContextMenu), card lifecycle, debounced saves, system theme.
  - `Views/CardWindow`: one borderless, transparent window per countdown. Click cycles the format, drag moves it, right-click opens the menu.
  - `Views/SettingsWindow`: a FluentWindow with Mica. Edits bind straight to the model, so cards update live.
  - `Services/DesktopPin.cs`: Win32 code that keeps cards at the bottom of the z-order (WM_WINDOWPOSCHANGING hook), sets the tool-window style, and makes Progman the owner so Win+D doesn't hide them.
  - `Services/Store.cs`: `%APPDATA%\CountdownWidget\countdowns.json`.
  - `Services/StartupRegistration.cs`: the HKCU Run key.
- `tests/CountdownWidget.Tests`: xUnit tests for the formatter.

## Rules
- Don't build or restore packages on the owner's laptop. CI (`windows-latest`) is the build and test gate. In a Codespace (Linux), only the Core and tests projects build.
- The app project has ImplicitUsings off on purpose: WinForms and WPF types clash. Alias `Forms = System.Windows.Forms` and `Ui = Wpf.Ui.Controls`, and don't import either namespace wholesale.
- Work on a branch and open a PR. Merge once CI is green. Tag `vX.Y.Z` to publish a release exe.
