# Countdown Widget

Small Fluent-style countdown cards that sit on your Windows desktop.

- One card per event. Add as many as you like.
- Pick how each card shows time left: **days**, **weeks + days**, **months + days**, **years, months, days**, a live **d h m s** clock, or **working days**.
- Click a card to cycle formats. Drag it to move it (the position is remembered). Right-click it to edit, change the format or delete it.
- Cards stay behind your windows and stay visible when you press Win+D.
- Follows the Windows light/dark theme and accent colour.

## Install

1. Download `CountdownWidget.exe` from the [latest release](https://github.com/rohanpaldesign/countdown-widget/releases/latest).
2. Run it. It's unsigned, so Windows SmartScreen may ask first: **More info → Run anyway**.
3. Use the tray icon (near the clock):
   - **Left-click**: manage countdowns.
   - **Right-click**: add a countdown, start with Windows, exit.

Settings are saved in `%APPDATA%\CountdownWidget\countdowns.json`.

## Build

The app is built by GitHub Actions on `windows-latest` (see `.github/workflows/build.yml`). Each push uploads the exe as a build artifact, and each `v*` tag publishes a release.

```
dotnet test tests/CountdownWidget.Tests
dotnet publish src/CountdownWidget/CountdownWidget.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o out
```

Built with WPF on .NET 8 and [WPF-UI](https://github.com/lepoco/wpfui).
