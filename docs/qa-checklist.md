# QA checklist

Use this checklist to test a release candidate of Lidget on Windows 11.
For the Linux version, use [Linux](#linux).
The checks cover the shell integration and other behavior that unit tests cannot prove.
Record each result, with the date, the version, and the revision, in the evidence log of [the development plan](plans/lidget-plan.md#evidence-log).

Some checks change the Claude Code settings and the start-with-Windows registry value of the test user.
Run them only on a computer where you can accept these changes.

## Prerequisites

- An installer from `./scripts/pack.ps1`, or from a draft GitHub release.
- Claude Code, signed in with a Pro or Max plan.
- The Codex CLI, signed in with `codex login`.
- No other copy of Lidget runs. Quit the Debug build first.

## Install and first start

1. Run `Lidget-win-Setup.exe`.
2. Start Lidget from the Start menu.

Expected result:

- Within 10 seconds, the widget shows a logo, a bar, and a percentage for each provider.
  If a provider has a banked reset, its logo has a dot.
- The Start menu has a Lidget shortcut. The desktop has no Lidget shortcut.
- `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` has the value `Lidget`, with the path `%LOCALAPPDATA%\Lidget\current\Lidget.exe`.

## Widget

| Check | Expected result |
| --- | --- |
| Read the widget with the default settings | Each percentage is the share that is left of the tightest limit. A limit with little use has a full bar. |
| Hover over the widget | The tooltip shows the plan, each limit, each reset countdown, and each pace. |
| Wait 5 minutes | The values change when the provider values change. The countdowns match the provider to the minute. |
| Right-click the widget | The menu shows **Refresh**, **Settings**, and **Quit Lidget**. |
| Restart Explorer (`taskkill /f /im explorer.exe`, then `start explorer.exe`) | The widget comes back in the taskbar within 30 seconds. |
| Change the display scale to 100%, 150%, and 200% | At each scale, the widget stays in the taskbar, next to the system tray. If the widget would cover taskbar buttons, it moves to the bottom-right corner of the screen. It goes back into the taskbar when there is space again. |
| Set the taskbar alignment to left | The widget stays at the right side of the taskbar, left of the Widgets button. |
| Turn on **Automatically hide the taskbar** | The widget hides and shows with the taskbar. |
| Change the Windows mode from dark to light | The widget text, bars, pace markers, rings, and reset dots stay readable on the light taskbar. |
| Set **Widget style** to Rings | Each provider shows its logo in two rings: weekly outside, session inside. The widget gets narrower at once. |
| Read the widget while a provider has a banked reset | A blue dot shows on the logo, in both styles. It is amber if a reset expires within 24 hours. |
| Start Lidget with `LIDGET_FORCE_FALLBACK=1` | A toast says "Lidget could not join the taskbar". The widget shows in the bottom-right corner. |

## Flyout

| Check | Expected result |
| --- | --- |
| Click the widget | The flyout opens above the widget. |
| Click the widget again, or press Esc | The flyout closes. |
| Click the refresh button | A progress ring shows, and the **Updated** time changes to "just now". |
| Close the flyout, wait 1 minute, and run `$a = (Get-Process Lidget).TotalProcessorTime; Start-Sleep 60; ((Get-Process Lidget).TotalProcessorTime - $a).TotalSeconds` | The result is less than 1. |
| Read the limit rows | Each bar with a reset time has a pace marker. The text under the bar shows the pace, for example "On pace". |
| Read the cost tiles | Each provider shows Today, 7 days, and 30 days, and the label "API-equivalent estimate". |
| Select **24 h** and **7 d** in the history chart | The chart shows each limit for the selected range. |
| Select the **Resets** row of a provider with banked resets | The list shows each reset with its expiry time and **Use reset**. The **History** list shows the reset events. |
| Select **Use reset**, and then **Cancel** | The confirmation shows the reset, its expiry time, and the current usage, and then closes. The log has no "Redemption of" message. |
| Select **Use reset**, and then **Use reset** in the confirmation. Do this only with a reset that you want to spend. | The flyout shows "The limits were reset.". The limits and the count update. The history shows "Used in Lidget". |
| Open the flyout with a **Resets** row open on a small screen | The flyout stays below the top of the screen, and the provider cards scroll. |

## Settings

| Check | Expected result |
| --- | --- |
| Turn a provider off | The provider goes away from the widget and the flyout at once. |
| Change **Show limits as** to Used, and then back to Remaining | The widget, the flyout, and the chart change at once. The flyout labels end in "used" or "left". |
| Turn off **Show pace in the taskbar** | The pace markers go away from the widget at once. The flyout still shows the pace. |
| Change **Start with Windows** | The `Run` value goes away or comes back. |
| Turn on **Read limits from the Claude Code statusline** | `~/.claude/settings.json` has a `statusLine` command for `lidget-statusline.exe`. Your original statusline still shows in Claude Code. |
| Send a message in Claude Code with the feed on | The Claude values in Lidget change within 10 seconds. |
| Turn off **Read limits from the Claude Code statusline** | `~/.claude/settings.json` has your original `statusLine` setting again. |
| Send a message to Claude in T3 Code, with **Read limits from T3 Code** on | Within 10 seconds, the Claude values in Lidget change. The flyout shows "Updated just now". |
| Turn off **Read limits from T3 Code**, and send a message in T3 Code | The Claude values change only at the next endpoint request. |
| Start Lidget with `LIDGET_DEBUG_LOG=1` while `cachedUsageUtilization.fetchedAtMs` in `~/.claude.json` is less than 30 minutes old | The flyout shows the values of that copy, and its update time is the `fetchedAtMs` time. The log has no "Requesting Claude usage from the endpoint" message. |
| Read the Claude card while the log has a recent "Anthropic rate-limited the usage request" message and no T3 Code session runs | The card keeps its last session and weekly values. After 1 hour, it also shows the rate-limit warning, and **Updated** shows the real age. |
| Select **Open data folder** | File Explorer opens `%LOCALAPPDATA%\LidgetData`. |

## Notifications

| Check | Expected result |
| --- | --- |
| A limit passes 80%, and then 95% | One toast shows for each threshold. |
| Restart Lidget while a limit is above a threshold | No toast shows again for that threshold. |
| Turn on **Notify when a limit resets**, and wait for a limit window that passed a threshold to reset | One toast says that the limit reset. |
| Click a toast | The flyout opens. |
| A banked reset is 24 hours, and then 2 hours, from its expiry time | One toast shows at each time. A restart does not show it again. |

## Update

1. Make a second package with a higher version, for example `./scripts/pack.ps1 -Version 0.1.1`.
2. Start the installed Lidget with `LIDGET_UPDATE_FEED` set to the full path of `artifacts\releases`.
3. Wait until the log in `%LOCALAPPDATA%\LidgetData\logs` says "is ready for the next start".
4. Quit Lidget, and start it from the Start menu.

Expected result: the log says "Starting Lidget" with the new version.

## Uninstall

1. In Settings, turn on **Read limits from the Claude Code statusline**.
2. Uninstall Lidget in **Settings** > **Apps** > **Installed apps**.

Expected result:

- `%LOCALAPPDATA%\Lidget` and the Start menu shortcut are gone.
- The `Run` value `Lidget` is gone.
- `~/.claude/settings.json` has your original `statusLine` setting.
- `%LOCALAPPDATA%\LidgetData` still exists.

## Linux

Use an AppImage from `scripts/pack-linux.sh` or from a draft GitHub release, on KDE Plasma 6.

| Check | Expected result |
| --- | --- |
| Run `lidget setup` on an account without Lidget, and add the widget to a panel | The widget list shows Lidget with its icon. Within 10 seconds, the widget shows each enabled provider. |
| Run `lidget setup` again | It writes no file, and the service does not restart. |
| Open the popup | It shows the limits, the pace, the costs, the banked resets, if the account has them, and the history chart. No text is cut, and it scrolls only on a small screen. |
| Select **24 h** and **7 d** in the history chart | The chart shows each limit for the selected range. |
| Click **Show the reset history** | The list shows the last reset events, and the popup gets higher. |
| Read the panel item while a provider has a banked reset | A dot shows on the logo, in both styles. |
| Click the refresh button, and then select **Refresh** in the right-click menu | A spinner shows during each refresh, and the **Updated** time changes to "just now". |
| Click **Open data folder** in the settings dialog | The file manager shows the data folder. |
| Click **Use reset** in the popup, and then **Cancel** | The confirmation shows the reset, its expiry time, and the current limits, and then closes. The journal has no "Redemption of" message. |
| Click **Use reset**, and then **Use reset** in the confirmation. Do this only with a reset that you want to spend. | The popup shows "The limits were reset.". The limits and the count update. |
| Change **Style** in the settings dialog, and click **Apply** | The panel item changes at once. **Apply** becomes disabled, and `settings.json` has the new value. |
| Type `200` in **Notify at (% used)** | The dialog shows an error text. |
| Set a threshold below the current used share, and click **Apply** | One Plasma notification shows at once, with the Lidget name and icon. A click on it opens the popup. |
| Run `systemctl --user stop lidget`, and then `start` | The stop takes less than 2 seconds. The panel shows a dim logo, and then the values. |
| Sign out and sign in | The service starts, and the journal has no stop timeout for `lidget.service`. |
| Update from the previous version with `LIDGET_UPDATE_FEED`. [Lidget for Linux](linux.md#develop-on-linux) gives the commands. | After a restart of the service, `Version` on D-Bus is the new version. After a restart of Plasma, the popup shows no version warning. |
| Run `lidget remove` | The unit, the activation file, the desktop entry, the icon, and the widget are gone. The data folder stays. |

## One-week check

Use Lidget for one week, with normal use of Claude Code and the Codex CLI.

Expected result: Claude Code and the Codex CLI stay signed in, and Lidget shows current values for the full week.
