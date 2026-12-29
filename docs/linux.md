# Lidget for Linux

This guide describes the Linux version of Lidget.
The Linux version is a service and a Plasma widget for KDE Plasma 6.
[The Linux plan](plans/linux-plan.md) records its decisions and the dated evidence.

## How it works

| Part | Contents |
| --- | --- |
| Service | `lidget serve`, a systemd user service (`lidget.service`). It runs the Claude and Codex providers, the history, the cost estimates, and the notifications. |
| Plasma widget | `io.github.stebulous.lidget`, a panel widget. It shows the data of the service and opens a popup. |
| D-Bus link | The service owns `io.github.Stebulous.Lidget` on the session bus. The widget reads its properties and calls its methods. |

The service sends a change to the widget when the data changes. The widget does not poll.
The service makes all display text, so the widget and the Windows app show the same words.

## Requirements

- An x64 computer with KDE Plasma 6 on Wayland or X11, with `kpackagetool6` and `systemctl`.
- A signed-in Claude Code (`~/.claude/.credentials.json`) for the Claude limits.
- The Codex CLI on `PATH` for the Codex limits.

## Install Lidget

1. Download `Lidget.AppImage` from the [latest release](https://github.com/Stebulous/lidget/releases/latest).
   Put it in a permanent folder, for example `~/Applications`.
2. Make it executable: `chmod +x ~/Applications/Lidget.AppImage`.
3. Run `~/Applications/Lidget.AppImage setup`.
4. Right-click the panel, and select **Add or Manage Widgets**.
5. Drag **Lidget** to the panel, for example left of the system tray.

Expected result: the widget shows each enabled provider within 10 seconds.

`lidget setup` does these steps:

1. It installs or upgrades the Plasma widget from the AppImage.
2. It writes the icon, the systemd unit, the D-Bus activation file, and a hidden desktop entry.
3. It enables `lidget.service`, and starts it.

A second `lidget setup` changes only the files that are different.
If you move the AppImage, run `setup` again from the new location. It corrects the path in the unit and restarts the service.

## Read the widget

The panel item has one of two styles. **Style** in the settings selects it.

| Style | Each provider shows |
| --- | --- |
| Bars | The logo, a bar, and a percentage. The bar shows the limit that **Bars show** selects. A thin mark shows the even-pace point. |
| Rings | The logo in two rings. The outer ring is the weekly limit, and the inner ring is the session limit. |

A bar or ring has the highlight color of the Plasma theme.
It changes to the warning color at 75% used, and to the error color at 90% used.
A dot on a logo shows that the provider has a banked reset. The dot has the warning color if a reset expires within 24 hours.
Hover over the widget to see each limit, its reset time, and its pace.
Right-click the widget for **Refresh** and **Configure Lidget**.

Click the widget to open the popup.
The popup shows each limit with its share, its reset time, and its pace.
A red pace text means that the limit runs out before it resets, at the average rate so far.
The refresh button reads the limits again, and shows a spinner while the refresh runs.
The settings button opens the settings.
If the content is higher than 85% of the screen, the popup scrolls.

Under the limits, the popup shows the API-equivalent cost for today, the last 7 days, and the last 30 days.
Lidget calculates these estimates from the local session logs. They are not your bill.
If a model has no known price, the note under the costs names the model, and the totals do not include it.

The **History** chart at the bottom shows each limit for the last 24 hours (**24 h**) or 7 days (**7 d**).

If a provider gave you banked resets, a **Resets** row shows the number of available resets and each expiry time.
A reset in its last 24 hours has the warning color.
**Show the reset history** shows the last 8 events, for example when a reset was used or expired.

To use a reset:

1. Click **Use reset** next to the reset. The popup shows the reset, its expiry time, and the current limits.
2. Click **Use reset** in the confirmation, or click **Cancel**.

Expected result: the popup shows "The limits were reset.", and the limits update in a few seconds.
Lidget sends no request before you confirm. If you close the popup, the confirmation closes too.
You cannot undo the use of a reset. For Claude, only the reset that Claude marks as next shows **Use reset**.

When the popup opens, the service reads each provider whose data is older than 60 seconds.

## Change the settings

Right-click the widget, and select **Configure Lidget**.
The service checks each value. If a value is not valid, the dialog shows the error and the service keeps the old value.

| Setting | Key in `settings.json` | Default |
| --- | --- | --- |
| **Providers** | `claudeEnabled`, `codexEnabled` | Both on |
| **Refresh every (minutes)** | `refreshIntervalMinutes`, from 1 to 30 | 5 |
| **Style** | `widgetStyle` | Bars |
| **Bars show** | `widgetMetric` | The tightest limit |
| **Show the even-pace marker on the bars** | `showPaceInTaskbar` | On |
| **Show a dot on the logo when a banked reset is available** | `showResetsInTaskbar` | On |
| **Show limits as** | `usageDisplay` | Remaining |
| **Notify at (% used)** | `notificationThresholds`, up to 10 numbers from 1 to 100 | 80, 95 |
| **Notify when a limit resets after a notification** | `notifyOnReset` | Off |
| **Warn 24 hours and 2 hours before a banked reset expires** | `warnBeforeResetExpires` | On |
| **Read the Claude limits from the T3 Code logs** | `claudeT3CodeFeed` | On |
| **Keep history (days)** | `historyRetentionDays`, from 1 to 3650 | 90 |

**Open data folder** opens the folder with the settings, the history, and the logs.

The Linux version does not have the Windows settings for startup, the statusline feed, or the taskbar position.
`SettingsPatch` rejects these keys.

## Match the theme

The panel item and the popup use the Plasma style and the color scheme.
The bars use the bar of the Plasma style. A warning or a critical limit changes only the color of the bar.
The settings dialog uses the application style of the Qt apps.
Plasma does not use the GTK theme.

To match a GTK theme, use a Plasma style, a color scheme, and an application style from the same theme family.
For example, WhiteSur has a Plasma style, a color scheme, and a Kvantum theme for the application style.

## Notifications

The notification rules are the same as on Windows. [The user guide](user-guide.md#notifications) describes them.
**Notify at (% used)** uses the used share, also when the widget shows the share that is left.
For example, 80 gives a notification when 20% is left.
If a new threshold is below the current used share, the notification shows at once.

Plasma shows the notifications under the name Lidget.
A new notification for a limit replaces the old notification for that limit.
Click a notification to open the popup.

## Updates

The service checks for a new release at start and every 24 hours, on the `linux` channel.
If a check fails, for example because the network is not ready at sign-in, the service tries again after 5 minutes.
Each more failure doubles the delay, up to 24 hours.
It downloads an update in the background, to a cache folder that only you can open.
At the next start of the service, it installs the update, and systemd starts the new version.

The Plasma widget gets the new version at the same time, but Plasma shows it only after you sign in again.
Until then, the popup tells you that the widget and the service have different versions.

## Remove Lidget

Run `~/Applications/Lidget.AppImage remove`.
It stops and disables the service, and removes the unit, the activation file, the desktop entry, the icon, and the widget.
It keeps the data folder `~/.local/share/LidgetData`. Delete the folder to remove the history and the settings.
You can also delete the AppImage and `~/.cache/Lidget`, which has the last downloaded update.

## Files

| File | Owner | Contents |
| --- | --- | --- |
| `~/.config/systemd/user/lidget.service` | `lidget setup` | The systemd user unit |
| `~/.local/share/dbus-1/services/io.github.Stebulous.Lidget.service` | `lidget setup` | The D-Bus activation file. A call to the bus name starts the unit. |
| `~/.local/share/applications/io.github.Stebulous.Lidget.desktop` | `lidget setup` | A hidden desktop entry for the notification settings |
| `~/.local/share/icons/hicolor/scalable/apps/io.github.stebulous.lidget.svg` | `lidget setup`, and the service after an update | The Lidget icon |
| `~/.local/share/plasma/plasmoids/io.github.stebulous.lidget/` | `kpackagetool6` | The Plasma widget |
| `~/.cache/Lidget/packages/` | The service | The downloaded updates |
| `~/.local/share/LidgetData/` | The service | The data folder. [Data sources and files](data-sources.md) describes its files. |

`LIDGET_DATA_DIR` changes the data folder, as on Windows.

## Correct a problem

| Symptom | Action |
| --- | --- |
| The widget shows a dim logo, and the popup says **The Lidget service is not running**. | Run `systemctl --user start lidget`. If it stops again, read the log. |
| The popup says that the widget and the service have different versions. | Sign out and sign in again, or run `systemctl --user restart plasma-plasmashell`. |
| A provider shows **Install the Codex CLI to show Codex limits.** | Put `codex` on the `PATH` of the systemd user manager, then restart the service. |
| The log says **The stop did not finish in 5 seconds**. | Lidget stopped itself, and no data is lost. Report the step that the log names. |
| The widget is not in **Add or Manage Widgets**. | Close the list and open it again. If the widget is still not there, run `lidget setup` again, then restart Plasma. |

Read the service log with `journalctl --user -u lidget`.
The service also writes `~/.local/share/LidgetData/logs/lidget-<date>.log`.

## Develop on Linux

`Lidget.sln` contains the WPF app, which does not build on Linux.
Use `Lidget.Linux.slnf` on Linux:

```sh
dotnet build Lidget.Linux.slnf
dotnet test Lidget.Linux.slnf
```

Tests that use Windows paths have `WindowsFact`, and Linux skips them.

To run the service from source with a separate data folder:

```sh
LIDGET_DATA_DIR=/tmp/lidget-data dotnet run --project src/Lidget.Daemon -- serve
```

Only one copy can own the bus name. Stop `lidget.service` first, if it runs.
To install the widget from source, run `kpackagetool6 -t Plasma/Applet -i linux/plasmoid`.
Use `-u` instead of `-i` for an upgrade. Plasma loads a changed widget only after a restart of `plasmashell`.

To make an AppImage, run `scripts/pack-linux.sh <version>`.
The script needs `mksquashfs` from `squashfs-tools`. It writes to `artifacts/linux/releases`.
To test an update from a local folder, set `LIDGET_UPDATE_FEED` in the systemd user manager:

```sh
systemctl --user set-environment LIDGET_UPDATE_FEED=/path/to/artifacts/linux/releases
systemctl --user unset-environment LIDGET_UPDATE_FEED
```

Run the second command when the test is complete.
