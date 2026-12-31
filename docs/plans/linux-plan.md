# Lidget for Linux — Development plan

> Status: Pending (open gates in the evidence log) · Planned: 2026-11-26 · Branch: `main` (`linux` until 2026-12-29)

This plan covers a Linux version of Lidget for KDE Plasma 6 on Wayland.
[The main plan](lidget-plan.md) owns the Windows app and the decisions D1 to D69.
This plan uses its own decision numbers: L1, L2, and so on.

## Summary

A Linux service runs `Lidget.Core` and `Lidget.Providers` as a systemd user service.
A Plasma 6 widget in a panel shows the data of the service over the D-Bus session bus.
The work starts with a spike that proves the D-Bus link and measures its cost.

The MVP is complete when these items are true:

- The widget is in the top panel, left of the system tray, and shows the Claude and Codex limits.
- The widget updates when the service sends a change. QML does not poll.
- A click on the widget opens a popup with the limits, the reset times, the pace, the status, and a refresh button.
- Threshold notifications appear as KDE notifications.
- The Plasma settings dialog of the widget changes the settings of the service.
- One AppImage installs the service and the widget, and Velopack updates it.

## Goals and success criteria

- Goal: the D-Bus link works and has a low cost.
  - Success looks like: the spike records the memory, the CPU, and the update delay, and the maintainer accepts the numbers (L7).
- Goal: a Plasma user sees the limits in the panel with no extra sign-in.
  - Success looks like: after `lidget setup`, the widget shows each provider within 10 seconds.
- Goal: the Linux version obeys the same rules as Windows.
  - Success looks like: the `Retry-After` wait, the token refresh guard, and the 429 backoff work without change.
- Goal: the service and the widget always have the same version.
  - Success looks like: an update installs a new service and a new widget together (L10).

## Non-goals

- The statusline feed and its wrapper on Linux.
- Desktops other than KDE Plasma 6, such as GNOME or Waybar.
- nfpm packages, the AUR, the KDE Store, and Flatpak.
- NativeAOT for the service.
- A Windows app that uses the service.

## Decisions

| # | Area | Decision | Rationale | Decided by |
| --- | --- | --- | --- | --- |
| L1 | Shape | A Linux service that runs the core, and a native Plasma widget. KDE Plasma 6 only. | Plasma puts the widget and its popup in the panel. A Wayland app cannot put its own window next to the tray. The provider rules stay in tested C#. | user |
| L2 | Approach | The service and the widget use the D-Bus session bus. A spike proves the link first (T-L0.2). | D-Bus sends changes to the widget without a poll, a process start, or an open port. | user |
| L3 | Process | All work is on the long-lived branch `linux`. Merge `main` into `linux` when necessary. Do not rebase. | The maintainer asked for a dedicated branch. The branch history is published. | user |
| L4 | Scope | The MVP has the panel widget, the popup, and threshold notifications. Notify-on-reset and reset-expiry warnings are included. | The evaluators exist in `Lidget.Core`. Banked resets, the history chart, and costs come later. | user |
| L5 | Experience | The Plasma settings dialog of the widget edits the settings of the service through D-Bus. | One place for all settings, in the location that KDE users know. | user |
| L6 | Experience | The widget has the **Bars** (default) and **Rings** styles. The shared `WidgetStyle` setting selects the style. | The style has the same meaning on Windows and Linux. | user |
| L7 | Process | The spike has no fixed resource limits. It measures, records the numbers here, and stops for a go or no-go decision. | The maintainer decides with the numbers. | user |
| L8 | Approach | D-Bus contract: bus name `io.github.Stebulous.Lidget`, object `/io/github/Stebulous/Lidget`, interface `io.github.Stebulous.Lidget1`. The properties contain JSON strings with a `schemaVersion`. | A reverse-DNS name from the repository. JSON is easy to extend and easy to read in QML. | agent |
| L9 | Approach | The service makes the display text in C#, with `UsageFormat` and `UsagePace`. QML only shows it. | `AGENTS.md` keeps rules that tests can cover out of the UI. | agent |
| L10 | Packaging | One self-installing binary: `lidget setup` and `lidget remove` write to `~/.local` without root. Velopack packs it as an AppImage on the `linux` channel. | The service and the widget update together. The Windows release pipeline and the package ID `Lidget` stay. | user |
| L11 | Packaging | Updates work as on Windows: a check 24 hours apart, a background download, and the install at the next start of the service. | Same behavior and same code pattern as `UpdateService`. | agent |
| L12 | Approach | The contract adds `RefreshIfStale()`. The widget calls it when the popup opens. | The Windows flyout reads data that is older than 60 seconds when it opens (D23). The Linux version keeps the same request rule. | agent |
| L13 | Packaging | For an update, the service gives the package to the Velopack updater and stops with exit code 75. The unit has `ExitType=cgroup` and `RestartForceExitStatus=75`, so systemd starts the new AppImage. | A copy that the updater starts keeps the old AppImage mounted (evidence 2026-11-26). A copy that systemd starts does not. | agent |
| L14 | Packaging | The unit has `KillMode=mixed`. | With the default mode, a stop also stops the FUSE process of the AppImage, and the service crashes with SIGBUS (evidence 2026-11-26). | agent |
| L15 | Packaging | The binary writes its own version into the embedded `metadata.json` of the widget. | The widget warns when its version and the service version are different. One version source prevents a false warning. | agent |
| L16 | Service | A stop that takes more than 5 seconds ends the process with `_exit`, and the log names the step. The unit has `TimeoutStopSec=10`. | One stop on 2026-12-28 hung until systemd killed the service. The cause is not known (evidence 2026-12-29). | agent |
| L17 | Experience | The popup shows the banked resets as text. It cannot redeem them. L21 replaces the second sentence. | The service warns about an expiry, so the user must see which reset it is. Redemption stays out of scope. | agent |
| L18 | Packaging | One GitHub release has the Windows and the Linux packages, on separate Velopack channels. | A Linux-only release would be the latest release, and the Windows download link would have no installer. | agent |
| L19 | Experience | A settings change evaluates the last snapshots against the thresholds at once. The settings page shows the share that is left for each threshold. | The maintainer set thresholds in the QA and saw no notification. The check waited for the next refresh, and the widget shows the share that is left. | agent |
| L20 | Packaging | The service keeps downloaded updates in `~/.cache/Lidget/packages`, with access for the user only. | The Velopack default is `/var/tmp/velopack/Lidget`, which all users share. A second user cannot update, and another local user can put a package there (evidence 2026-12-29). | agent |
| L21 | Experience | The popup can use a banked reset, after a confirmation in the popup. `RedeemReset` returns at once, and `Snapshot` has the progress and the result. | The maintainer asked for it after 0.4.0. A Claude redemption can take longer than the 25-second limit of a D-Bus reply. | user |
| L22 | Experience | The Linux version has the functions of the Windows version, without the statusline feed: the history chart, the cost estimates, the reset history, the reset dot, and the popup from a notification. `GetHistory` returns the chart data only on request. | The maintainer asked for it for 0.5.0. The T3 Code feed and the response that Claude Code saves already keep the Claude values current. | user |

## Constraints

- The rules in `AGENTS.md` apply without change: tokens, the Claude and Codex files, `Retry-After`, and the redemption rules.
- The package ID stays `Lidget`. The Linux channel is `linux`, so that Windows installs do not get Linux packages.
- The data folder is `~/.local/share/LidgetData`. `AppInfo` gives this folder on Linux. `LIDGET_DATA_DIR` overrides it.
- `Lidget.sln` contains the WPF app, which cannot build on Linux. Linux builds use `Lidget.Linux.slnf`.
- A change to `Lidget.Core` or `Lidget.Providers` must not break Windows. The full `Lidget.sln` build and test on Windows is an open gate for each such change.

## Context

### Target system on 2026-11-26

- CachyOS, Plasma 6.8.3 on Wayland, Qt 6.12.
- The top panel is 27 px high. It has the global menu, a spacer, the system tray, and the clock.
- `~/.claude/.credentials.json`, `~/.claude.json`, `~/.codex`, and `~/.t3/userdata/logs/provider` exist. `codex` and `claude` are on `PATH`.

### Plasma QML D-Bus module

`org.kde.plasma.workspace.dbus` (from `plasma-workspace`) has these types.
The list comes from `/usr/lib/qt6/qml/org/kde/plasma/workspace/dbus/dbusplugin.qmltypes`.

| Type | Use in Lidget |
| --- | --- |
| `Properties` | A live map of the service properties. It changes on `PropertiesChanged`. |
| `SignalWatcher` | Receives custom signals, if the contract adds them. |
| `SessionBus.asyncCall` | Calls `Refresh` and `UpdateSettings`. |
| `DBusServiceWatcher` | Shows when the service is not running. |

`asyncCall` gives the `DBusPendingReply` to the two callbacks, not the return value.
A string result is in `reply.value.value`, and an error text is in `reply.error.message`.
A settings page can have a `saveConfig()` function and an `unsavedChanges` property.
`AppletConfiguration.qml` of Plasma calls the function at **Apply** and uses the property to enable **Apply**.

### Portability of the core

`Lidget.Core` and `Lidget.Providers` target `net10.0`.
These parts are specific to Windows:

- `KillOnCloseJob` stops the Codex process tree with a job object. `ProcessCodexTransport` uses it only on Windows.
- `CodexLocator` has a branch for other systems that finds `codex` on `PATH`.
- `lidget-statusline.exe` and `ClaudeStatusLineInstaller` use Windows paths and `powershell.exe` (non-goal).

## Approach

### D-Bus contract (L8)

```text
Object:     /io/github/Stebulous/Lidget
Interface:  io.github.Stebulous.Lidget1

Properties (read-only, sent with PropertiesChanged):
  Version     s   the service version
  Snapshot    s   JSON, schemaVersion 1: one entry for each provider
  Settings    s   JSON of LidgetSettings
  Activity    s   "refreshing" while a refresh that the user started runs, or empty (L22)
  DataFolder  s   the path of the data folder (L22)

Methods:
  Refresh()                    -> ()
  RefreshIfStale()             -> ()          refresh data older than 60 seconds (L12)
  UpdateSettings(s patchJson)  -> (s error)   empty string on success
  RedeemReset(s provider, s reset) -> (s error)  empty string when the redemption started (L21)
  GetHistory(s range)          -> (s history)  JSON of the chart for "day" or "week" (L22)

Signals:
  PopupRequested()             the user clicked a notification, so open the popup (L22)
```

Each provider entry has the status, the update time, and the limits.
Each limit has the raw values and the display text: the share text, the reset text, the pace text, and the severity.
The service builds `Snapshot` again when a snapshot arrives, and every 60 seconds for the pace.
It sends `PropertiesChanged` only when the JSON changes.

### Service

`src/Lidget.Daemon` is a `net10.0` console host.
It creates the same objects as `App.xaml.cs`, without the UI.
The objects are the scheduler, the two providers, the history recorder, the threshold evaluator, the reset tracker, the reset-expiry evaluator, and the cost tracker (L22).

- The D-Bus name replaces the Windows mutex. If another copy owns the name, the new copy stops.
- Notifications go to `org.freedesktop.Notifications`.
- Serilog writes to the data folder and to standard error. systemd sends standard error to the journal.
- At a normal stop, the service stops the `codex app-server` process tree. After a crash, systemd stops the processes in the cgroup of the service.

### Widget

The widget is in `linux/plasmoid/`, with the ID `io.github.stebulous.lidget`.

- The panel item shows the **Bars** or **Rings** style (L6). The Rings style follows D66: the outer ring is the weekly limit, and the inner ring is the session limit.
- The popup is a Plasma popup. Plasma puts it in the correct position on Wayland.
- If the service is not running, the panel item shows a dim logo. The popup tells the user to run `systemctl --user start lidget`.
- If the widget version and the `Version` property are different, the popup tells the user to sign out or to restart Plasma.

### Packaging (L10 and L11)

- `lidget setup` installs the widget from the binary with `kpackagetool6`.
- It writes `~/.config/systemd/user/lidget.service`. `ExecStart` is `$APPIMAGE`, or the binary path outside an AppImage.
- It writes the D-Bus activation file in `~/.local/share/dbus-1/services/`, and tells the session bus to read it again with `ReloadConfig`.
- It writes a hidden desktop entry, so that the Plasma notification settings show Lidget. It enables and starts the service.
- A second `lidget setup` changes nothing. If the AppImage moved, it corrects `ExecStart`.
- `lidget remove` stops and disables the service, and removes the unit, the activation file, and the widget. It keeps the data folder.
- At start, the service compares the widget in the binary with the installed widget. If they are different, it upgrades the installed widget.
- The unit uses `Restart=on-failure`. A crash starts the service again. A stop does not.
- An update exit (code 75) starts the service again after the updater is done (L13). The stop signal goes only to the service (L14).
- `lidget setup` does not put the widget in a panel. A scripted panel order takes effect only after a Plasma restart.

Alternatives that the maintainer did not select:

- A local HTTP endpoint: it needs a poll and an open port.
- A `lidget status --json` command that the widget starts on a timer: it starts a process for each poll. It is the fallback if the spike fails.
- An Avalonia port of `Lidget.App`: a Wayland app cannot put its popup next to the tray.
- Flatpak: a widget cannot be in a sandbox. The service must write `~/.claude/.credentials.json` and start the host `codex`.

## Work breakdown

### L0 — Setup and D-Bus spike

Outcome: the core builds and tests on Linux, and the spike numbers are in the [evidence log](#evidence-log).

- [x] **T-L0.1 Linux build**
  - Objective: build and test the portable projects on Linux.
  - Touches: `Lidget.Linux.slnf`, tests that fail only on Linux.
  - Depends on: none.
  - Steps:
    1. Install the .NET 10 SDK with pacman.
    2. Add `Lidget.Linux.slnf` without `Lidget.App`.
    3. Run `dotnet build` and `dotnet test` with the filter.
    4. Correct each test that fails on Linux, or skip it on Linux with the reason.
  - Acceptance: the build passes. Each test passes, or has a Linux skip with a reason.
  - Execution skill: lean-build.

- [x] **T-L0.2 Spike: D-Bus link**
  - Objective: prove that the widget gets service changes over D-Bus, and measure the cost.
  - Touches: `src/Lidget.Daemon`, `linux/plasmoid/`, the evidence log.
  - Depends on: T-L0.1.
  - Steps:
    1. Make a minimal service that owns the bus name. Give it a `Snapshot` property that changes every 10 seconds.
    2. Add `Refresh()` and a `Settings` property that `UpdateSettings` changes.
    3. Make a minimal widget that shows the property and the not-running state.
    4. Add a settings page that writes through D-Bus. Find how **Apply** can call D-Bus.
    5. Put the widget in the top panel.
    6. Measure the service memory and CPU for 10 idle minutes.
    7. Measure the plasmashell memory before and after the widget.
    8. Measure the delay from a change to the widget, with timestamps in the logs.
    9. Measure one start of a `status --json` command, for the fallback.
    10. Record the numbers, and stop for the maintainer decision (L7).
  - Acceptance: the evidence log has the numbers, and the maintainer decided go or no-go.
  - Execution skill: investigate-first.

### L1 — MVP

Outcome: the MVP in the [Summary](#summary) works on the target system.
Start L1 only after a go decision on T-L0.2.

- [x] **T-L1.1 Snapshot document and settings patch** — `Lidget.Core` builds the `Snapshot` JSON and checks a settings patch. Acceptance: tests cover the JSON shape, Used and Remaining, the pace, an unknown key, and a value out of range.
- [x] **T-L1.2 Service** — the full host, the D-Bus object, the notifications, the 60-second rebuild, and the Codex process stop. Acceptance: `busctl --user introspect` shows the contract with live values. No `codex` process stays after `systemctl --user stop` or `kill -9`.
- [x] **T-L1.3 Widget** — the two styles, the popup, the not-running state, the refresh button, and the full settings page. Acceptance: each item in [Widget](#widget) works in the 27 px top panel.
- [x] **T-L1.4 Setup and documentation** — `lidget setup`, `lidget remove`, the embedded widget and unit templates, [`docs/linux.md`](../linux.md), and new rows in `AGENTS.md`. Acceptance: setup works for a new user, a second setup changes nothing, and remove keeps only the data folder.
- [x] **T-L1.5 Local Velopack build** — `vpk pack` for `linux-x64` on the `linux` channel, and an update from version A to version B from a local folder. Acceptance: the update installs at the next start, and the widget changes to version B after a Plasma restart. No release is published.
- [x] **T-L1.6 QA** — light and dark themes, 100% and 125% scale, a stop and a start of the service, a provider failure, and a threshold notification. Acceptance: the evidence log has the results and the tested commit.

### L2 — First release

Outcome: a published release has `Lidget.AppImage`, next to the Windows packages.
This part replaces the non-goals "a published Linux release" and "a merge of the `linux` branch into `main`".

- [x] **T-L2.1 Polish** — the stop deadline (L16), the banked resets in the popup (L17), and a Lidget icon.
- [x] **T-L2.2 Pipeline and documentation** — the Linux jobs in CI and in the release workflow (L18), the README, the release runbook, and the QA checklist.
- [x] **T-L2.3 Release candidate QA** — the [Linux checks](../qa-checklist.md#linux) on an installed release candidate. Codex is not checked live, because the maintainer has no Codex plan now.
- [x] **T-L2.4 Release** — push `linux`, get green CI for Windows and Linux, merge into `main`, and follow [the release runbook](../releasing.md). Each step needs the maintainer's permission.

## Assumptions to confirm

- The Windows build of `Lidget.sln` passes after each change to the shared projects. Open gate: it needs the Windows workstation.
- The systemd unit name is `lidget.service`.

## Evidence log

Each entry has a date, a revision, the commands, the results, and the open gates.

### 2026-11-26 — T-L0.1 Linux build and T-L0.2 D-Bus spike (revision `fe054a0`)

- Setup: `dotnet-sdk` 10.0.114 from the Arch `extra` repository. `dotnet build Lidget.Linux.slnf` gives 0 warnings.
- Tests: `dotnet test Lidget.Linux.slnf` gives 360 passed and 6 skipped.
  `WindowsFact` skips 4 statusline tests and 2 Codex locator tests that use Windows paths.
- Spike service: `lidget serve --interval 10` (Release, framework-dependent) sends a fake snapshot every 10 seconds.
  This rate is 6 times the MVP rate of one rebuild every 60 seconds.
- D-Bus checks with `busctl` and `dbus-monitor`:
  - The introspection shows the contract, and each property has `emits-change`.
  - Each change sends one `PropertiesChanged` signal.
  - `UpdateSettings` returns the error text for a value out of range, and an empty string on success.
  - A second copy cannot get the bus name, and stops with exit code 1.
  - At `SIGTERM`, the service stops cleanly.
- Widget checks in the top panel (Plasma 6.8.3, Wayland):
  - The panel text and the popup follow `Snapshot`. The popup opened with a temporary global shortcut, and Plasma put it below the panel item.
  - At a service stop, the widget shows the not-running state. At a new start, it reads the properties again with `updateAll()`.
  - The settings dialog shows the live `Settings` values. **Apply** stays disabled while the values do not change.
  - `qml6` (offscreen) called `UpdateSettings`, `Refresh`, and an unknown method with the widget code. The results are in [Plasma QML D-Bus module](#plasma-qml-d-bus-module).
- Measurements, 10 minutes, one sample each minute from `/proc`:

  | Item | Result |
  | --- | --- |
  | Delay from a push to the widget | 71 pushes: median 1 ms, maximum 1 ms. The first read after a widget load or a service start took 28 ms to 920 ms. |
  | Service CPU | 0.33 s in the last 9 minutes: 0.06% of one core |
  | Service memory | RSS 42 MB to 54 MB, PSS 25 MB to 36 MB. The value went up during the run. |
  | plasmashell memory | +1.3 MB with the widget in the panel. +8 MB after the first popup open, and +14 MB after the settings dialog opened one time. |
  | Fallback: one start of `lidget status --json` | 6 runs: 62 ms to 72 ms wall time, 61 ms to 70 ms CPU, 32 MB peak RSS |

- Comparison: a fallback poll every 10 seconds uses about 0.65% of one core, and every 60 seconds about 0.11%.
  The data in the widget can be as old as the poll interval.
  The fallback does not remove the service, because notifications and history need a process that runs all the time.
- Findings for L1:
  - A scripted change of the panel order takes effect only after a Plasma restart. `lidget setup` must not depend on it.
  - The service memory went up in 10 minutes. T-L1.2 must measure it for 1 hour, and try the garbage collector settings.
  - The spike text used "C" for Claude and for Codex. T-L1.3 uses the provider logos.
- The spike widget, its shortcut, and its package were removed, and the panel order is the same as before.
- Open gates:
  - A click on **Apply** in the real dialog is not tested. The session had no tool to click.
  - The maintainer decides go or no-go (L7).

### 2026-11-26 — L1 MVP (revisions `f79500b` to `e15edfd`)

- Decision: the maintainer decided go on T-L0.2 (L7). L1 started.
- Build and tests: `dotnet build Lidget.Linux.slnf` gives 0 warnings. `dotnet test Lidget.Linux.slnf` gives 406 passed and 6 skipped.
- Service with the real providers (T-L1.2):
  - `busctl --user introspect` shows the contract with live values for Claude and Codex.
  - At `SIGTERM` and at `systemctl --user stop`, the service stops `codex app-server`.
  - At `kill -9`, `codex app-server` stops when its input closes. systemd starts the service again after 10 seconds.
  - A D-Bus call to the bus name starts the unit, after `lidget setup` sends `ReloadConfig` to the bus.
- Widget in the top panel, Plasma 6.8.3 (T-L1.3 and T-L1.6):
  - Bars and Rings, the popup, the not-running state, and the recovery after a new start work.
  - WhiteSur dark and WhiteSur light colors, and 100% and 125% scale, show correctly. The settings were restored after each check.
  - A threshold of 40% gave a Plasma notification for the Codex weekly limit. The thresholds were set back to 80 and 95.
  - Without `codex` on `PATH`, the popup shows **Install the Codex CLI to show Codex limits.**, and Claude keeps its data.
  - The settings dialog shows the live settings. **Apply** stays disabled while the values do not change.
- Theme check (`b2d949a`): the bars use the bar of the Plasma style. A popup size that Plasma saved cut the last row, so the popup height now follows its content.
  The test copy was installed with `kpackagetool6`, not from an AppImage.
- Setup (T-L1.4):
  - A second `lidget setup` changes nothing. A setup from a new path with a space corrects `ExecStart` and restarts the service.
  - `lidget remove` removes the unit, the activation file, the desktop entry, and the widget in the panel. The panel order was the same as before.
- Velopack (T-L1.5): `scripts/pack-linux.sh` makes a 42 MB AppImage. It needs `squashfs-tools`, which was installed with pacman.
  - AppImage 0.3.1 downloaded 0.3.2 from a local folder. At the next start, it installed 0.3.2, and the widget changed to 0.3.2 after a Plasma restart.
  - Finding: when the updater started the new version, the old AppImage stayed mounted. L13 makes systemd start it.
  - Finding: `systemctl --user stop` stopped the FUSE process of the AppImage first, and the service crashed with SIGBUS (3 of 3 stops). With L14, 3 of 3 stops were clean.
- Service resources, 1 hour, AppImage 0.3.2, one sample each minute from `/proc`:

  | Item | Result |
  | --- | --- |
  | Service RSS | 74 MB to 93 MB. The last sample was 74 MB. The value did not go up over the hour. |
  | Service PSS | 66 MB to 85 MB |
  | Service CPU | 1.4 s in 59 minutes: 0.04% of one core |
  | Unit memory (`memory.current`, with `codex app-server`) | 133 MB to 165 MB |

  The service uses workstation garbage collection without the background thread.
- The QA data folder, the Velopack cache, and the test AppImages were deleted. `LIDGET_UPDATE_FEED` was removed from the systemd user manager.
- Open gates:
  - A click on **Apply** in the real dialog is not tested. The session had no tool to click.
  - The Windows build and test of `Lidget.sln` (Constraints). The test project now references `Lidget.Daemon`.
  - The panel position left of the system tray needs a manual drag (`lidget setup` does not change the panel).

### 2026-12-29 — Shutdown hang and T-L2.1 polish (0.4.0-rc.1, not installed)

- Daily use: the installed 0.3.0 ran until 2026-12-29 with Claude only. Codex was turned off in the settings.
- Finding: the journal from December 27 has 4 stops. On December 28, one stop during a power-off logged "Stopping" and then hung.
  systemd killed the service after 10 seconds, the limit of this computer. The systemd default is 90 seconds.
- The cause is not known. The 0.3.0 build did not hang in 252 test stops, with log writes to the T3 Code feed and D-Bus calls.
- L16 ends such a stop. A test program with a blocked exit ended after 5.0 seconds. The 0.4.0-rc.1 build did not hang in 132 test stops.
- Build and tests: 0 warnings, 412 passed, and 6 skipped. The computer has only .NET 11, so the tests used `DOTNET_ROLL_FORWARD=Major`.
- The popup with sample resets was checked in an offscreen `qml6` window, not in a panel.
- Incident: the first stress test started the D-Bus activation file of the real installation.
  A second copy of 0.3.0 used the real data folder for 24 seconds, and it probably sent one Claude usage request. No rate limit followed.
  Set `HOME` and `XDG_DATA_HOME` before `dbus-run-session` to prevent this.
- Open gates at that time: T-L2.3, T-L2.4, and the Windows build of `Lidget.sln`. The next entry has the later results.

### 2026-12-29 — T-L2.3 installed release candidate (0.4.0-rc.1, source of `467128b`, CI on `5160bbe`)

- CI run 52495695144 passed on Windows (`Lidget.sln`) and on Linux (`Lidget.Linux.slnf`). This closes the gate "the Windows build and test of `Lidget.sln`".
- Update: the installed 0.3.0 downloaded 0.4.0-rc.1 from a local `LIDGET_UPDATE_FEED`, and installed it at the next start.
  The service changed the widget and added the icon. systemd started the new version 10 seconds later.
- `lidget setup` wrote the unit with `TimeoutStopSec=10`. A second `lidget setup` changed nothing, and the process ID stayed the same.
- A stop took 59 ms. After a restart of Plasma, the widget was in its panel position. Claude had status `ok`, and the log had no warning.
- `UpdateSettings` rejected the threshold 200 with an error text, and `settings.json` did not change.
- The feed variable was removed from the systemd user manager. The 0.3.0 AppImage is kept as a backup.
- Not checked in the desktop: **Apply** in the real dialog, the popup in the panel, the notification icon, and a stop at sign-out.
- Not checked with this version: `lidget remove`, and a first setup on an account without Lidget.
- Open gates: the checks that are not done, T-L2.4, and the Linux job of the release workflow, which runs only for a tag.

### 2026-12-29 — T-L2.3 notifications and desktop checks (0.4.0-rc.2)

- The maintainer checked the popup, **Apply** in the settings dialog, and the sign-out on 0.4.0-rc.1, and accepted them.
  The journal shows that the stop at 5:24 AM ended in the same second.
- Finding: no notification showed after the maintainer changed the thresholds. The log and the state file show no error and no passed threshold.
  The saved thresholds were 70, 80, and 95, and the used share was 42%. L19 makes the check immediate and the setting clearer.
- Build and tests: 0 warnings, 413 passed, and 6 skipped.
- The updater installed 0.4.0-rc.2 over 0.4.0-rc.1 from a local folder.
- With a temporary threshold of 42% and a used share of 43%, a Plasma notification showed in 67 ms, with the Lidget name and icon.
  The settings were restored, and `settings.json` is identical to the copy from before the check.
- Open gates: `lidget remove` and a first setup on an account without Lidget, T-L2.4, and the Linux job of the release workflow.

### 2026-12-29 — T-L2.3 first setup and removal on a new account (0.4.0-rc.2 to 0.4.0-rc.4)

- Method: a temporary local account with its own systemd user manager and a virtual `kwin_wayland` session with Plasma 6.8.4.
  The account had no Claude or Codex sign-in, so it sent no usage request. The account was deleted after the test.
- First setup: `lidget setup` took 0.8 seconds. A second setup changed nothing. The widget and the popup showed the sign-in and install messages.
- A stop and a start of `graphical-session.target` stopped and started the service.
- `lidget remove` removed the widget from the panel and all its files. Only the data folder stayed. A new setup after it worked.
- Widget list: Lidget showed with its icon in 3 of 4 first opens after a setup. The other time, in a new Plasma session, it showed after the list was opened again.
- Finding: on this account, 0.4.0-rc.2 could not update. It logged `AcquireLockFailedException`, because another user owns `/var/tmp/velopack/Lidget`.
  L20 corrects it: 0.4.0-rc.3 updated to 0.4.0-rc.4 on the same account, with the package in its cache folder.
- Build and tests: 0 warnings, 414 passed, and 6 skipped. The maintainer's installation has 0.4.0-rc.3.
- Open gates: T-L2.4, the Linux job of the release workflow, and an update from a published GitHub release. Codex was not checked live.

### 2026-12-29 — T-L2.4 draft release 0.4.0 (tag `v0.4.0`, revision `db36853`)

- The maintainer approved the merge, the tag, and the draft. `main` was fast-forwarded to `linux`. CI passed on Windows and Linux.
- Release run 52507345750 passed. The `linux` job added its files to the draft of the `release` job with `--merge`.
  Velopack does not upload `RELEASES-linux`, so the release runbook does not list it now.
- The draft has 9 assets. The SHA-256 values and the sizes of the 3 packages match the two update feeds.
- `Lidget.AppImage` from the draft gave version 0.4.0, started with a separate home folder and D-Bus, and stopped cleanly.
- Windows: `src/Lidget.App`, `src/Lidget.StatusLine`, and `src/Lidget.Providers` did not change after `v0.3.0`.
- Open gates: the check of the draft installer on Windows, the publication, and an update from the published release on Windows and Linux.
  The maintainer's Linux installation stays on 0.4.0-rc.3 for that update check.

### 2026-12-29 — T-L2.4 published release 0.4.0

- The maintainer installed the draft on Windows, reported that it worked, and approved the publication.
- `v0.4.0` is the latest release. The Setup, Portable, and AppImage links and the two update feeds work without a sign-in.
- Linux update from GitHub: 0.4.0-rc.3 downloaded 0.4.0 in 2 seconds, and installed it at the next start.
  The installed file is identical to the published `Lidget.AppImage`. systemd started the new version 10 seconds later.
- After the update, Claude had status `ok`, the log had no warning, and `settings.json` did not change.
- Finding: at the sign-in at 6:46 AM, the network was not ready, and the update check failed. The next check is 24 hours later or at the next start.
- Open gates: an automatic update from 0.3.0 to 0.4.0 on Windows, and a live check of Codex on Linux.

### 2026-12-29 — Update check retry (D68, after `v0.4.0`)

- `UpdateSchedule` replaces the equal loops of the Windows and Linux update services.
- Build and tests on Linux: 0 warnings, 422 passed, and 6 skipped. The 8 new tests passed 15 times in a row.
- `Lidget.App` compiled on Linux with `EnableWindowsTargeting`, with 0 warnings. It did not run.
- A test AppImage with version 0.3.9 ran with a separate home folder and D-Bus, and an update feed that was closed at first.
  The first check failed at 9:08:25 AM. The second check, at 9:13:25 AM, downloaded 0.4.0.
- Open gates: CI on Windows, and the release of this change.

### 2026-12-29 — Use of a banked reset (L21, after `v0.4.0`)

- Build and tests on Linux: 0 warnings, 431 passed, and 6 skipped. `Lidget.App` compiled on Linux, but did not run.
- Click tests of `ResetsRow.qml` with `qmltestrunner`: 8 passed. The first click, a double-click, and the Enter key send no redemption.
- The real widget ran in `plasmawindowed` on a virtual `kwin_wayland`, with the real bus object and a provider that is not real.
  The cancel sent nothing. The confirmation sent one request. A second call at the same time and a reset that is not usable were refused.
- The real service, with a separate home folder, refused a reset that is not in its snapshot.
- No real reset was spent.
- Open gates: a real redemption on Linux, the check in a Plasma panel, CI on Windows, and the release of this change.

### 2026-12-29 — Same functions as Windows (L22, after `v0.4.0`)

- Build and tests on Linux: 0 warnings, 462 passed, and 6 skipped. `Lidget.App` compiled on Linux, but did not run.
- Click tests of `ResetsRow.qml` with `qmltestrunner`: 10 passed.
- The real service ran with a separate home folder and a copy of the maintainer's history. The chart, the costs, and the reset history showed.
  The peak memory was 130 MB with a cost scan of the real session logs.
- The widget ran in a real panel: `plasmashell` 6.8.4 on a virtual `kwin_wayland`, with a provider that is not real.
  The dot showed in both styles. `PopupRequested` opened the popup, and `Activity` showed the spinner.
- `DesktopNotifier` with a notification server that is not real: only a click on a Lidget notification sent `PopupRequested`.
  It also worked after a restart of the notification server.
- Finding: the popup stayed too low and scrolled, although the screen had space. The content shrinks and grows while it loads.
  The compositor answered the first size change late, and that answer undid the second change. The popup now changes its height one time, when the content is stable.
  The full popup showed at 100%, 125%, and 200% scale.
- Finding: the price table had no entry for the newest Claude models. D69 corrects it for Windows and Linux.
- The images `docs/images/linux-widget.png` and `docs/images/linux-popup.png` show example values.
- Open gates in the desktop: a click on a real notification, **Refresh** in the right-click menu, and **Open data folder**.
- Other open gates: a real redemption on Linux, Codex on Linux, CI on Windows, and the release of this change.

### 2026-12-30 — 0.5.0 release candidate QA (0.5.0-rc.2, CI on `e4ea516`)

- CI run 52545755586 passed: 468 tests on Windows, and 462 on Linux with 6 skipped.
- Update: the installed 0.5.0-rc.1 installed 0.5.0-rc.2 from a local `LIDGET_UPDATE_FEED`. `settings.json` did not change, and the log had no warning.
- Claude had status `ok`. Each model in the cost estimate had a price.
- The maintainer did the open checks in the desktop, and accepted them: the popup, **Refresh**, **Open data folder**, and a click on a real notification.
  The notification check used a temporary threshold of 10% with a used share of 15%.
- No real reset was spent.
- Open gates: a real redemption on Linux, Codex on Linux, the draft installer on Windows, and the release of 0.5.0.

### 2026-12-31 — Published release 0.5.0 (tag `v0.5.0`, revision `a6929ac`)

- CI and release run 52902301063 passed: 468 tests on Windows, and 462 on Linux with 6 skipped.
- The draft had 10 assets, with a delta package for each platform. The SHA-256 values and the sizes of the 4 packages matched the two update feeds.
- `Lidget.AppImage` from the draft gave version 0.5.0 with a separate home folder and D-Bus, and stopped cleanly.
- The maintainer installed the draft on Windows, reported that it looked good, and approved the publication.
- `v0.5.0` is the latest release. The Setup, Portable, and AppImage links and the two update feeds work without a sign-in.
- Linux update from GitHub: 0.5.0-rc.2 installed 0.5.0 at the next start. The installed file is identical to the published `Lidget.AppImage`.
  `settings.json` did not change, and the service log had no warning.
- Open gates: a real redemption on Linux, a live check of Codex on Linux, and an automatic update from 0.4.0 to 0.5.0 on Windows.
