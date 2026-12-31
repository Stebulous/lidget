# Lidget

[![CI](https://github.com/Stebulous/lidget/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Stebulous/lidget/actions/workflows/ci.yml)
[![Latest release](https://img.shields.io/github/v/release/Stebulous/lidget)](https://github.com/Stebulous/lidget/releases/latest)
[![Platform: Windows 11](https://img.shields.io/badge/platform-Windows%2011-0078D4)](docs/user-guide.md)
[![Platform: KDE Plasma 6](https://img.shields.io/badge/platform-KDE%20Plasma%206-1D99F3)](docs/linux.md)
[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)](https://dotnet.microsoft.com/download/dotnet/10.0)
[![License: MIT](https://img.shields.io/github/license/Stebulous/lidget)](LICENSE)

Lidget shows the usage limits of your AI subscription plans in the Windows 11 taskbar or in a KDE Plasma 6 panel.
It tracks Claude (Pro and Max plans, through Claude Code) and Codex (ChatGPT plans, through the Codex CLI).
The name joins "limits" and "widget".

| | Windows 11 | KDE Plasma 6 (Linux) |
| --- | --- | --- |
| Widget | ![The widget in the Windows taskbar, with a pace tick on each bar and a reset dot on each logo](docs/images/widget.png) | ![The widget in a Plasma panel, with a pace tick on each bar and a reset dot on the Claude logo](docs/images/linux-widget.png) |
| Popup | ![The Windows flyout with limits, pace, cost estimates, banked resets, and history](docs/images/flyout.png) | ![The Plasma popup with limits, pace, cost estimates, banked resets, and history](docs/images/linux-popup.png) |

## Start here

| Your task | Read |
| --- | --- |
| Install and use Lidget on Windows | [User guide](docs/user-guide.md) |
| Install and use Lidget on Linux | [Lidget for Linux](docs/linux.md) |
| See what Lidget reads and writes | [Data sources and files](docs/data-sources.md) |
| Build Lidget or propose a change | [CONTRIBUTING.md](CONTRIBUTING.md) and [Development](docs/development.md) |
| Find another document | [Documentation index](docs/README.md) |

## Current behavior

These functions are the same on Windows and Linux:

- The widget shows the tightest limit of each provider as a bar and a percentage.
  By default, the percentage is the share of the limit that is left. A setting changes it to the used share.
  A tick on each bar marks the even-pace level. A setting removes the tick.
  The Rings style shows each provider as two rings instead: the weekly limit outside, and the session limit inside.
- A dot on a provider logo shows that the provider has a banked reset.
- A click on the widget opens a popup. For each provider, the popup shows:
  - The session limit (5 hours) and the weekly limit, with reset countdowns.
  - The [pace](docs/user-guide.md#read-the-pace) of each limit: on pace, in reserve, or in deficit.
    If a limit runs out before its reset at the current rate, a colored text shows the time until it runs out.
  - The API-equivalent cost for today, the last 7 days, and the last 30 days, from local session logs.
    If Lidget does not know the price of a model, a note names the model, and the totals do not include it.
  - A history chart of the last 24 hours or 7 days.
  - The [banked resets](docs/user-guide.md#use-a-banked-reset), with their expiry times and history.
    You can use a reset from the popup, after a confirmation.
- A notification shows when the used share of a limit passes 80% and 95%.
  Another notification shows 24 hours and 2 hours before a banked reset expires.
  A click on a notification opens the popup.
- A right-click on the widget opens a menu with **Refresh** and the settings.
- Claude values update while you work, from the T3 Code logs.
  Lidget also reads the usage response that Claude Code saves.
  Lidget then sends fewer requests to the Claude usage endpoint, which Anthropic rate-limits.
- Lidget checks GitHub Releases for updates every 24 hours, and installs a downloaded update at the next start.
  If a check fails, Lidget tries again after 5 minutes, and then after longer delays.

These functions are different:

| | Windows | Linux |
| --- | --- | --- |
| Claude values from the Claude Code statusline | Yes, as an option | No |
| Position | In the taskbar. If there is no space, the widget moves to a small window in the screen corner. | At the position in the panel that you select |
| Colors | Fluent style, with the Windows light or dark mode | The Plasma style and color scheme |

## Install

### Windows 11

1. Download `Lidget-win-Setup.exe` from the [latest release](https://github.com/Stebulous/lidget/releases/latest).
2. Run the installer. It is not signed, so SmartScreen can show a warning. Select **More info**, and then **Run anyway**.

The taskbar must be at the bottom of the screen.
The [user guide](docs/user-guide.md) has the full steps.

### KDE Plasma 6

1. Download `Lidget.AppImage` from the [latest release](https://github.com/Stebulous/lidget/releases/latest) to a permanent folder.
2. Make it executable, and run it with `setup`:

   ```sh
   chmod +x Lidget.AppImage
   ./Lidget.AppImage setup
   ```

3. Right-click the panel, select **Add or Manage Widgets**, and drag **Lidget** to the panel.

[Lidget for Linux](docs/linux.md#install-lidget) has the full steps.

### Sign in to the providers

For Claude values, sign in to Claude Code with a Pro or Max plan.
For Codex values, install the Codex CLI and run `codex login`.
Lidget has no sign-in of its own.

## Build and test

You need the .NET 10 SDK. On Windows, build the full solution:

```powershell
dotnet build Lidget.sln
dotnet test Lidget.sln
```

On Linux, use the solution filter without the Windows app:

```sh
dotnet build Lidget.Linux.slnf
dotnet test Lidget.Linux.slnf
```

[Development](docs/development.md) describes the Windows Debug build, the environment variables, and packaging.
[Develop on Linux](docs/linux.md#develop-on-linux) describes the service, the Plasma widget, and the AppImage.

## License

Lidget uses the [MIT license](LICENSE).
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) lists the code, data, and packages from other projects.

Made by [Vision Softworks](https://vsn.gg).
