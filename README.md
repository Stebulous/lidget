# Lidget

[![CI](https://github.com/Stebulous/lidget/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Stebulous/lidget/actions/workflows/ci.yml)
[![Latest release](https://img.shields.io/github/v/release/Stebulous/lidget)](https://github.com/Stebulous/lidget/releases/latest)
[![Platform: Windows 11](https://img.shields.io/badge/platform-Windows%2011-0078D4)](docs/user-guide.md)
[![Platform: KDE Plasma 6](https://img.shields.io/badge/platform-KDE%20Plasma%206-1D99F3)](docs/linux.md)
[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)](https://dotnet.microsoft.com/download/dotnet/10.0)
[![License: MIT](https://img.shields.io/github/license/Stebulous/lidget)](LICENSE)

Lidget is a Windows 11 taskbar widget that shows the usage limits of AI subscription plans.
A version for KDE Plasma 6 on Linux shows the limits in a panel.
It tracks Claude (Pro and Max plans, through Claude Code) and Codex (ChatGPT plans, through the Codex CLI).
The name joins "limits" and "widget".

![The widget, with a pace tick on each bar and a reset dot on each logo](docs/images/widget.png)
![The Rings style of the widget](docs/images/widget-rings.png)

![The Lidget flyout with limits, pace, cost estimates, banked resets, and history](docs/images/flyout.png)

## Start here

| Your task | Read |
| --- | --- |
| Install and use Lidget on Windows | [User guide](docs/user-guide.md) |
| Install and use Lidget on Linux | [Lidget for Linux](docs/linux.md) |
| See what Lidget reads and writes | [Data sources and files](docs/data-sources.md) |
| Build Lidget or propose a change | [CONTRIBUTING.md](CONTRIBUTING.md) and [Development](docs/development.md) |
| Find another document | [Documentation index](docs/README.md) |

## Current behavior

This list describes the Windows version.
The Linux version has the limits, the pace, the two widget styles, the notifications, and the updates.
It shows banked resets, and you can use one after a confirmation. It has no cost estimates, history chart, or statusline feed.

- The widget shows the tightest limit of each provider as a bar and a percentage.
  By default, the percentage is the share of the limit that is left. A setting changes it to the used share.
  A tick on each bar marks the even-pace level. A setting removes the tick.
  The Rings style shows each provider as two rings instead: the weekly limit outside, and the session limit inside.
- A dot on a provider logo shows that the provider has a banked reset.
- A click on the widget opens a flyout. For each provider, the flyout shows:
  - The session limit (5 hours) and the weekly limit, with reset countdowns.
  - The [pace](docs/user-guide.md#read-the-pace) of each limit: on pace, in reserve, or in deficit.
    If a limit runs out before its reset at the current rate, an amber text shows the time until it runs out.
  - The API-equivalent cost for today, the last 7 days, and the last 30 days, from local session logs.
  - A history chart of the last 24 hours or 7 days.
  - The [banked resets](docs/user-guide.md#use-a-banked-reset), with their expiry times and history.
    You can use a reset from the flyout, after a confirmation.
- A notification shows when the used share of a limit passes 80% and 95%.
  Another notification shows 24 hours and 2 hours before a banked reset expires.
- Claude values update while you work, from the T3 Code logs or from the Claude Code statusline.
  Lidget also reads the usage response that Claude Code saves.
  Lidget then sends fewer requests to the Claude usage endpoint, which Anthropic rate-limits.
- If Lidget cannot join the taskbar, or the widget would cover taskbar buttons, the widget moves to a small window in the screen corner.
- Lidget checks GitHub Releases for updates every 24 hours, and installs a downloaded update at the next start.

## Install

On Linux, follow [Lidget for Linux](docs/linux.md#install-lidget). On Windows:

1. Download `Lidget-win-Setup.exe` from the [latest release](https://github.com/Stebulous/lidget/releases/latest).
2. Run the installer. It is not signed, so SmartScreen can show a warning. Select **More info**, and then **Run anyway**.

Lidget needs Windows 11 with the taskbar at the bottom of the screen.
For Claude values, sign in to Claude Code with a Pro or Max plan.
For Codex values, install the Codex CLI and run `codex login`.
The [user guide](docs/user-guide.md) has the full steps.

## Build and test

Prerequisites: Windows 11 and the .NET 10 SDK. On Linux, use `Lidget.Linux.slnf` instead of `Lidget.sln`.

```powershell
dotnet build Lidget.sln
dotnet test Lidget.sln
```

[Development](docs/development.md) describes the Debug build, the environment variables, and packaging.

## License

Lidget uses the [MIT license](LICENSE).
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) lists the code, data, and packages from other projects.
