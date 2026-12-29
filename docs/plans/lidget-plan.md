# Lidget — Development plan

> Status: Released (0.3.0, 2026-11-14) · Planned: 2026-10-22 · Repository: `https://github.com/Stebulous/lidget`

The name is final: "Lidget" joins "limits" and "widget" (D42).

## Summary

Lidget is a Windows 11 app that shows the usage limits of AI subscription plans in a small widget inside the taskbar.
Lidget tracks Claude (Pro/Max) and Codex (ChatGPT plans).
A click on the widget opens a Fluent flyout with limit details, local cost estimates, and a usage history chart.
Lidget is a public open-source project with the MIT license, distributed through GitHub Releases with automatic updates.

The design takes ideas from two projects:

- [FluentFlyout](https://github.com/unchihugo/FluentFlyout) (GPL-3.0): a WPF app that puts a widget window into the Windows 11 taskbar.
- [OpenUsage](https://github.com/robinebers/openusage) (MIT): a macOS menu bar app that tracks AI subscription usage.

## Goals and success criteria

- Goal: a user with Claude Code or Codex CLI logged in sees current limit usage in the taskbar with no extra login.
  - Success looks like: after the first start, the widget shows a logo, a bar, and a percentage for each provider within 10 seconds.
- Goal: the data stays current without user action.
  - Success looks like: values refresh every 5 minutes by default, and reset countdowns are correct to the minute.
- Goal: Lidget never breaks the login of the user's CLI tools.
  - Success looks like: Claude Code and Codex CLI continue to work after one week of Lidget operation with normal CLI use.
- Goal: the widget stays visible through normal shell events.
  - Success looks like: the widget comes back after an Explorer restart, a DPI change, and a theme change, as the manual QA checklist records.
- Goal: users get a warning before they reach a limit.
  - Success looks like: a toast notification appears when a limit crosses 80% and 95%, one time for each limit window.
- Goal: a user can install and update Lidget from GitHub Releases.
  - Success looks like: the Velopack installer installs the app, and a newer release updates it automatically.
- Goal: a user does not lose a banked reset by accident (M5).
  - Success looks like: the flyout shows each banked reset with its expiry time, and a toast warns before the expiry.
    The user can redeem a reset in Lidget.

## Non-goals

Lidget does not include these items.
Record a new decision before you build one. [Later](#later) lists the candidates.

- Providers other than Claude and Codex (for example Cursor, Copilot, Gemini, OpenRouter).
- Account switching or multiple accounts for one provider.
- A CLI or a local HTTP API for limit data.
- A general widget platform, widgets that are not about AI usage, or a third-party plugin system.
- A system tray icon.
- Widgets on secondary monitors, or support for a vertical taskbar.
- Windows 10 support.
- MSIX packaging or a Microsoft Store listing.
- Code signing.
- Localization. Lidget is English only.
- A separate in-app OAuth login. Lidget uses the existing CLI logins.
- Automatic redemption of a banked reset. Lidget redeems a reset only after the user confirms (D61).
- Code copied from FluentFlyout. Its license is GPL-3.0, and Lidget is MIT.

## Decisions

| # | Area | Decision | Rationale | Decided by |
| --- | --- | --- | --- | --- |
| D1 | Intent | Public open-source app with the MIT license | Matches OpenUsage, permits contributions, and keeps a later Store option | user |
| D2 | Intent | Future work deepens AI-usage features (more providers, history, alerts). No widget platform and no plugin system. | Keeps the core focused on one domain | user |
| D3 | Shape | Providers: Claude (Pro/Max) and Codex | The two best-understood integrations | user |
| D4 | Shape | The first release includes threshold notifications, local cost estimates, and a usage history chart | User selection | user |
| D5 | Shape | No tray icon. Settings and Quit are in the widget context menu and the flyout. | User selection | user |
| D6 | Experience | Widget shows logo, thin bar, and percentage for each provider | Readable at a glance | user |
| D7 | Experience | Native Fluent style: Segoe UI Variable, Mica, system light or dark theme, system accent color | Matches the taskbar and system flyouts | user |
| D8 | Approach | C# on .NET 10 with WPF and WPF-UI | Proven taskbar embedding technique (FluentFlyout) and mature Fluent libraries | user |
| D9 | Approach | Claude data: OAuth usage endpoint is the primary source | No official on-demand source exists | user |
| D10 | Approach | Claude token refresh: guarded refresh with write-back to the CLI credentials file | Data stays current, and the CLI keeps a valid single-use refresh token | user |
| D11 | Approach | Claude data: an optional statusline feed, off by default | Official Claude Code data. It is a second source if the endpoint changes. | user |
| D12 | Approach | Codex data: `codex app-server` JSON-RPC (`account/rateLimits/read` and `account/rateLimits/updated`) | OpenAI maintains the protocol. Codex owns its login and token refresh. | user |
| D13 | Delivery | GitHub Releases with Velopack installer and automatic updates, unsigned at first | One-click install, silent updates, no certificate cost | user |
| D14 | Approach | Agent Client Protocol (ACP) is not a data source | ACP `usage_update` reports context size and session cost only, not subscription limits | user |
| D15 | Shape | Windows 11 22H2 and later, horizontal taskbar, primary monitor only | Limits shell-integration scope | agent default |
| D16 | Experience | Widget position: left of the system tray, with an offset setting | Same location as FluentFlyout. Does not cover task buttons. | agent default |
| D17 | Experience | If taskbar embedding fails, show a floating pill window and one toast notification | Without a tray icon, the app must stay visible | agent default |
| D18 | Experience | Left-click toggles the flyout. Hover shows reset times. Right-click opens Refresh, Settings, and Quit. | Conventional taskbar interaction | agent default |
| D19 | Experience | Widget percentage shows the tightest limit by default. Settings can select session or weekly. | The tightest limit is the one that stops work | agent default |
| D20 | Experience | Colors: green below 75%, amber from 75%, red from 90% | Common warning thresholds | agent default |
| D21 | Experience | Flyout: one card for each provider with session and weekly bars, reset countdowns, cost tiles, history chart, last-updated time, refresh button, and settings button | Shows all provider data in one surface | agent default |
| D22 | Experience | Settings: enable each provider, refresh interval, notification thresholds, widget metric, start with Windows, history retention, statusline feed, widget offset | Covers each configurable decision | agent default |
| D23 | Approach | Refresh every 5 minutes by default (range 1 to 30). Refresh when the flyout opens and data is older than 60 seconds. Exponential backoff after HTTP 429. | Same default as OpenUsage. Limits load on the endpoints. | agent default |
| D24 | Approach | Projects: `Lidget.Core`, `Lidget.Providers`, `Lidget.App`, `Lidget.StatusLine`, `Lidget.Tests` | Keeps WPF out of logic that tests cover | agent default |
| D25 | Approach | Storage in `%LOCALAPPDATA%\LidgetData\`: `settings.json`, `history.db` (SQLite), `logs\` (location changed by D40) | Standard per-user location | agent default |
| D26 | Approach | History: one row for each limit at each refresh, kept 90 days by default | Enough data for 24-hour and 7-day charts and later trends | agent default |
| D27 | Approach | Cost estimates: incremental parse of Claude Code and Codex session logs, priced from a bundled table, labeled "API-equivalent estimate" | Same method as OpenUsage and ccusage | agent default |
| D28 | Approach | Notifications at 80% and 95% by default, one time for each limit window, plus an optional reset notice | Useful warning without repeated noise | agent default |
| D29 | Approach | Start with Windows is on by default, through the `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` registry value | A taskbar widget is useful only when it runs | agent default |
| D30 | Delivery | Logs roll daily and are kept 7 days. Tokens are redacted from all logs. | Diagnostics without credential exposure | agent default |
| D31 | Delivery | Unit tests for logic, a manual QA checklist for shell integration | The shell integration cannot run in CI | agent default |
| D32 | Delivery | GitHub Actions: build and test on each push, Velopack pack and GitHub Releases upload on a `v*` tag | Repeatable releases | agent default |
| D33 | Approach | The app name, package ID, and data folder name come from one constant | Makes the planned rename a small change | agent default |
| D34 | Approach | Charts use LiveCharts2. Notifications use `Microsoft.Toolkit.Uwp.Notifications`. | MIT libraries that work in unpackaged WPF apps | agent default |
| D35 | Delivery | Publish self-contained for `win-x64` | No .NET runtime prerequisite for users | agent default |
| D36 | Experience | The flyout uses Acrylic, and the settings window uses Mica (refines D7) | Windows uses Acrylic for transient flyouts and Mica for app windows | agent default |
| D37 | Approach | When `PATH` has the npm `codex.cmd` shim, Lidget starts the native `codex.exe` from the npm package | The shim needs `node` on `PATH` and adds a process between Lidget and the app-server | agent default |
| D38 | Approach | `CostTracker` scans the session logs separately from the limit refresh, and `ProviderSnapshot` has no cost field | A log scan and a limit refresh have different sources, timings, and failures. Limit snapshots stay small for history and notifications. | agent default |
| D39 | Approach | A notification window is a limit ID and its reset time. A reset time that changes by 30 minutes or less is the same window. The reset notice shows only for a window that reached a threshold. A click on a toast opens the flyout. | Sources report reset times with small differences. A reset notice after low usage is noise. | agent default |
| D40 | Approach | User data is in `%LOCALAPPDATA%\LidgetData`, outside the Velopack install folder `%LOCALAPPDATA%\Lidget`. An uninstall keeps the user data. | The T4.1 test showed that the Velopack installer and uninstaller delete the complete install folder. | agent default |
| D41 | Delivery | The release workflow uploads to a draft GitHub release. The maintainer publishes it after a review. The installer adds a Start menu shortcut only. | Lidget updates only from published releases, so a bad build does not reach users before the review. A taskbar widget does not need a desktop shortcut. | agent default |
| D42 | Delivery | The final name is "Lidget", from "limits" and "widget". The package ID `Lidget` is fixed from the first release. | The repository has this name, and the name describes the app. | user |
| D43 | Experience | `TaskbarHost` reads the taskbar button edges with UI Automation. If the widget would cover app buttons, Lidget shows the pill. The widget goes back into the taskbar when the space is 24 DIP larger than the widget needs. With left alignment, the widget ends left of the Widgets button. | T4.3 showed that at 200% scale the widget covered app buttons, and that with left alignment it covered the Widgets button. The extra space stops a switch at each small change. | agent default |
| D44 | Experience | The widget, the flyout, the chart, and the notification text show the share of each limit that is left, by default. The **Show limits as** setting changes them to the used share. The bar colors (D20) and the notification thresholds (D28) always use the used share. | A high used percentage can read like a full tank. The share that is left is the usual way to show a limit. | user |
| D45 | Approach | Claude data: a T3 Code feed, on by default. Lidget reads the Claude Agent SDK `rate_limit_event` lines in `~/.t3/userdata/logs/provider/events.*.log`, and does not write T3 Code files. | Claude Code runs the statusline only in its terminal interface, so the statusline feed (D11) gets no data from T3 Code sessions. | user |
| D46 | Approach | Claude usage endpoint: a feed reading is current for 10 minutes. While the session and weekly readings are current, Lidget requests the endpoint at most one time each hour. After HTTP 429, Lidget waits for the `Retry-After` time, or 15 minutes without the header. It shows the feed values with the `Ok` status during the wait. (Refines D23 for Claude.) | Anthropic answered with HTTP 429 and a `Retry-After` of about 54 minutes after a small number of requests. | user |
| D47 | Experience | History stores a reading only when its value changes, or when 10 minutes passed since the last stored row for the limit. The chart draws steps, shows a reading without neighbors as a dot, and breaks the line at gaps of more than 45 minutes. | Feeds push readings every few seconds while you work. Usage changes in steps, and a sloped line between distant readings shows values that were not measured. | agent default |
| D48 | Approach | Claude data: Lidget reads the usage response that Claude Code saves in `~/.claude.json` (`cachedUsageUtilization`), with the same 1-hour limit and account check as Claude Code. Without current feed readings, Lidget requests the endpoint only when the newest response from Lidget or Claude Code is 15 minutes old. (Refines D46.) Lidget does not start the Claude Code CLI to ask for usage. | T3 Code gets its limits from a Claude Code CLI that it starts every 5 minutes. The CLI requests the same endpoint with the same login, and saves each response. A saved response costs no request. Starting the CLI would add a large process and use an API that is marked experimental. | user |
| D49 | Approach | `ClaudeProvider` saves the end of a rate-limit wait in `claude-usage-wait.json` in the data folder, and restores it at start. A successful response deletes the file. A saved wait that ends more than 1 day after the start is ignored. | Each restart during a wait sent one request, and each refused request can start a new 1-hour wait. | user |
| D50 | Experience | Pace: each flyout bar has an even-pace marker and a text: "On pace", "10% in reserve", "12% in deficit", with "Runs out in 1h 40m" when the limit runs out before its reset. The widget bar shows the marker while **Show pace in the taskbar** is on. The setting is on by default. | Reserve and deficit have the same meaning in both display modes (D44). A marker adds no width to the widget. | user |
| D51 | Approach | Pace rules: a difference of 5 percentage points or less is on pace. The run-out time uses the average rate of the current window, and shows only after 5% of the window. Severity colors (D20) and notifications (D28) do not use the pace. Window lengths come from the provider data: 5 hours and 7 days for Claude, and `windowDurationMins` for Codex. | The first requests of a window give a rate that changes too much. Colors and notifications stay predictable. | agent default |
| D52 | Approach | Codex data: Lidget reads the `codex` bucket of `rateLimitsByLimitId`, and uses `rateLimits` only when the bucket is missing. It ignores an `account/rateLimits/updated` snapshot with another `limitId`. (Refines D12.) | The 0.163.0 schema calls `rateLimits` a single-bucket view for compatibility. Before this change, a model limit in a notification could replace the plan allowance. | agent default |
| D53 | Approach | The flyout adds the history chart only while it is open, and the progress ring only during a refresh. The chart does not reload while the flyout is hidden. | A loaded LiveCharts chart handles each WPF frame. The WPF-UI ring only pauses its animation when it is hidden, and WPF keeps rendering frames. A hidden window keeps both, so the idle widget used CPU until Lidget quit. | agent default |
| D54 | Approach | Claude data: after HTTP 429 or another temporary endpoint failure, Lidget keeps the newest response from Lidget or from Claude Code, at any age, until each limit resets. The status stays `Ok` for 1 hour. After that, the status is `Stale`, with the error message and the real age. A refused login does not keep the response of Lidget. (Refines D46.) | A 429 removed the last good response. When the saved copy passed 1 hour, the flyout fell back to a feed reading that was 4.5 hours old. | user |
| D55 | Approach | Claude usage endpoint: without current feed readings, Lidget requests the endpoint at most one time in 30 minutes, not 15. (Refines D46.) | Requests every 15 minutes during idle time ended in HTTP 429 after about 2.25 hours on two nights. Anthropic does not publish the limit, so 30 minutes is a first value to measure. | user |
| D56 | Scope | Later list, sorted on 2026-11-05. Next: usage trends and forecasts, and banked limit resets. Parked: code signing, winget, `win-arm64` builds, more providers, more accounts, and a CLI or local HTTP API. Dropped: MSIX and the Microsoft Store, and a direct Codex endpoint fallback. | Signing costs too much for one open-source project now, and winget waits for signing. The Velopack installer and updates are sufficient without the Store. A direct Codex fallback must read the Codex login, and Codex owns its login (D12). Each new provider needs an account for the live checks. | user |
| D57 | Scope | M5 adds banked resets for Claude and Codex. Lidget shows them, warns before they expire, redeems one after the user confirms, and keeps a history. The tray icon, secondary monitors, and the vertical taskbar are parked. (Refines D56.) | A reset that expires without use is lost. Each provider shows its resets only on its own page. | user |
| D58 | Approach | Claude banked resets: Lidget adds `cedar_ember=1` to its usage endpoint request, and reads the `cedar_ember` block of the response. It sends no separate request for resets. A response without the block means that Lidget has no reset data. It is not an error. | T3 Code (MIT) reads the block from this endpoint. The saved response and the feeds do not have the block. One request for limits and resets keeps the load on the endpoint the same. | user |
| D59 | Approach | Claude reset data age: Lidget keeps the last reset data with its own time. If the data is older than 6 hours, Lidget sends its own usage request, although a saved response or a feed is current. The `Retry-After` wait and the 30-minute minimum (D55) still apply. (Refines D48.) | While Claude Code saves responses, Lidget sends no request (D48), and the reset data does not change. The rule adds a maximum of 4 requests each day. | user |
| D60 | Approach | Codex banked resets: each limit read keeps `excludeResetCreditDetails`, and reads `rateLimitResetCredits.availableCount`. Lidget reads the details when the count changes, when the flyout opens and the details are older than 10 minutes, and one time in 6 hours. | The Codex schema says that a background read must skip the detail lookup. Expiry times change only when the list changes. | agent default |
| D61 | Approach | Redemption: Lidget redeems a reset only after the user confirms in a dialog. Codex: `account/rateLimitResetCredit/consume` with the credit ID. Claude: `POST /api/organizations/{organization}/reset_rate_limits` with the grant ID. Lidget saves an idempotency key in the data folder before the request, and uses the same key until the provider gives a final result. Lidget redeems one reset at a time for each provider. | The user cannot get a redeemed reset back. A lost response must not spend a second reset. T3 Code and reset-reaper use the same key rule. | user |
| D62 | Experience | Confirmation dialog: it shows the reset title, the expiry time, and the used share of the session and weekly limits. **Cancel** is the default button. If the provider answers that no limit can be reset, Lidget shows that message, and the reset stays available. | The user sees when a redemption gives little, for example at 4% used. | agent default |
| D63 | Experience | Flyout: each provider card has a **Resets** row with the count and the next expiry time. The row opens a list of the available resets, each with a **Use reset** button, and a **History** list. Lidget hides the row when the provider gives no reset data. | The Codex usage page has the same structure. | agent default |
| D64 | Experience | Expiry warnings: one toast 24 hours before a reset expires, and one toast 2 hours before. A click opens the flyout. The **Warn before a reset expires** setting is on by default. The flyout shows a reset in amber during its last 24 hours. | The first toast gives time to plan. The second toast is the last warning. | agent default |
| D65 | Approach | Reset history: `history.db` gets a table of reset events. The events are: first seen, redeemed in Lidget, used in another app, and expired. A reset that goes away before its expiry time counts as used in another app. | The providers list only the available resets. Lidget must record the changes to show a history. | user |
| D66 | Experience | Ring widget style: the **Widget style** setting selects **Bars** (default) or **Rings**. The Rings style shows each provider logo in two concentric rings: the outer ring for the weekly limit, and the inner ring for the session limit. In the two styles, a dot on the logo shows that a banked reset is available. The **Show resets in the taskbar** setting controls the dot, and is on by default. | The user asked for indicators like the OpenBot indicators. Rings use less taskbar width, and they give the dot a clear position. | user |
| D67 | Approach | Claude user agent: the usage request and the reset request send `User-Agent: claude-cli/<version> (external, cli)`, as T3 Code does. The version comes from `lastReleaseNotesSeen` in `~/.claude.json`, with `2.1.322` as the fallback. (Refines D58 and D61.) | On 2026-11-10, the endpoint gave no reset data to the `Lidget/0.2.2` user agent, and 4 grants to the Claude Code user agent, with the same login. The maintainer asked for the method of T3 Code, and accepted this user agent on 2026-11-14. | user |
| D68 | Packaging | After a failed update check, Lidget tries again after 5 minutes. Each more failure doubles the delay, up to 24 hours. `UpdateSchedule` in `Lidget.Core` has this rule for Windows and Linux. | At a sign-in before the network is ready, the check failed, and the next one was 24 hours later (Linux plan evidence 2026-12-29). | agent |
| D69 | Approach | Model prices: the Claude 5 prices in `assets/pricing.json` come from the Anthropic price list. A model name with a longer version number than each known name has no price, and the cost note names the model. (Refines D27.) | On 2026-12-29, the table had no entry for Opus 5.6. The name matched `claude-opus-5`, so its estimate was 25% too high without a note. | agent default |

## Constraints

- Platform: Windows 11 22H2 or later. Target framework `net10.0-windows10.0.22621.0`.
- Stack: C# with WPF, [WPF-UI](https://github.com/lepoco/wpfui), CommunityToolkit.Mvvm, Microsoft.Data.Sqlite, LiveCharts2, Velopack.
- License: MIT. Do not copy code from FluentFlyout (GPL-3.0). You can use its technique, and you must write the code yourself.
- You can port logic from OpenUsage (MIT). Keep its copyright notice in a `THIRD-PARTY-NOTICES.md` file for each ported part.
- Lidget must not write to `~/.codex/auth.json`.
- Lidget writes `~/.claude/.credentials.json` only in the guarded refresh (T1.3).
- Lidget writes `~/.claude/settings.json` only when the user changes the statusline feed setting (T1.6).
- Lidget must never log tokens, the contents of a credentials file, or authorization headers.
- High DPI: the app manifest must declare per-monitor DPI awareness v2.
- Git: follow the gitmoji commit format, one coherent change for each commit. Do not push or create a GitHub remote until the user asks.

## Context

### Repository state on 2026-10-22

The directory contains only this plan.
It is not a git repository yet.
The workstation has .NET SDK 9.0.319 and does not have .NET 10.
The GitHub CLI (`gh`) is logged in.

### Taskbar embedding technique (FluentFlyout)

`FluentFlyoutWPF/Windows/TaskbarWindow.xaml.cs` in FluentFlyout uses this technique.
Read it to learn the technique. Do not copy it.

1. Find the taskbar with `FindWindow("Shell_TrayWnd", null)`.
2. Change the WPF window style from `WS_POPUP` to `WS_CHILD` with `SetWindowLong(GWL_STYLE)`.
3. Make the window a child of the taskbar with `SetParent`.
4. Find the tray area with `FindWindowEx(taskbar, "TrayNotifyWnd")`. Use UI Automation to find XAML taskbar elements by `AutomationId`.
5. Compute the widget position from the tray rectangle and the taskbar rectangle, in physical pixels.

The taskbar window can be absent at startup, and Explorer can restart.
Register the `TaskbarCreated` message with `RegisterWindowMessage` and embed again when it arrives.

### Claude data sources

OpenUsage source files show the current Claude integration:

- `Sources/OpenUsage/Providers/Claude/ClaudeAuthStore.swift`: credentials paths, OAuth refresh URL, and client ID.
- `Sources/OpenUsage/Providers/Claude/ClaudeUsageClient.swift`: usage request, headers, and refresh request.
- `Sources/OpenUsage/Providers/Claude/ClaudeUsageMapper.swift`: response fields and their meaning.
- `Sources/OpenUsage/Providers/Claude/ClaudeLogUsageScanner.swift`: session log parsing for cost estimates.

Known facts at planning time. Check each one in T0.2:

- Claude Code on Windows stores OAuth credentials in `~/.claude/.credentials.json`. The `CLAUDE_CONFIG_DIR` environment variable changes the directory.
- The usage request is `GET https://api.anthropic.com/api/oauth/usage` with `Authorization: Bearer <access token>` and `anthropic-beta: oauth-2025-04-20`.
- The refresh URL in OpenUsage is `https://platform.claude.com/v1/oauth/token`.
- Refresh tokens are single-use. If Lidget refreshes and does not write the new token back, the CLI loses its login.
- Claude Code gives a statusline command a JSON object on stdin. For Pro and Max users, that object has `rate_limits.five_hour` and `rate_limits.seven_day`, each with `used_percentage` and `resets_at` (Unix seconds). Some sources write `reset_at`. The object has `rate_limits` only after the first response in a session.

### Codex data sources

- `codex app-server` is a JSON-RPC 2.0 server over stdio in the Codex CLI.
- `account/rateLimits/read` returns the current rate limits without a model request ([openai/codex PR #5302](https://github.com/openai/codex/pull/5302)).
- A later change added `rate_limits_by_name` beside `rate_limits`.
- The server sends `account/rateLimits/updated` notifications.
- The protocol schema is marked unstable. The CLI can write the schema for its installed version: see `codex app-server --help` for the `generate-json-schema` and `generate-ts` subcommands.
- Codex session logs are in `~/.codex/sessions/`. The `CODEX_HOME` environment variable changes the directory. `Sources/OpenUsage/Providers/Codex/CodexLogUsageScanner.swift` and `CodexUsagePricing.swift` in OpenUsage show the parsing and pricing.

### Agent Client Protocol

The Agent Client Protocol (ACP) `usage_update` session notification has `used` and `size` (context tokens) and an optional `cost`.
It has no subscription limit fields, so Lidget does not use ACP (D14).

## Approach

### Architecture

```text
lidget/
├─ Lidget.sln
├─ Directory.Build.props          nullable, warnings as errors, LangVersion latest
├─ src/
│  ├─ Lidget.Core/                no WPF references
│  │  ├─ AppInfo.cs               name, package ID, data folder (D33)
│  │  ├─ Models/                  ProviderSnapshot, LimitWindow, CostSummary, ProviderStatus
│  │  ├─ Providers/IUsageProvider.cs
│  │  ├─ Refresh/RefreshScheduler.cs
│  │  ├─ Storage/                 SettingsStore, HistoryStore (SQLite), AtomicFile
│  │  ├─ Costs/                   PricingTable, CostCache (SQLite), CostTracker, incremental log scanner
│  │  └─ Notifications/           ThresholdEvaluator (logic only)
│  ├─ Lidget.Providers/
│  │  ├─ Claude/                  ClaudeCredentialStore, ClaudeUsageClient, ClaudeUsageMapper,
│  │  │                           ClaudeStatusLineSource, ClaudeLogScanner, ClaudeProvider
│  │  └─ Codex/                   CodexLocator, CodexAppServerClient, CodexRateLimitMapper,
│  │                              CodexLogScanner, CodexProvider
│  ├─ Lidget.App/                 WPF
│  │  ├─ Shell/                   TaskbarHost, Win32 interop, FallbackPillWindow
│  │  ├─ Views/                   WidgetView, FlyoutWindow, SettingsWindow
│  │  ├─ ViewModels/
│  │  └─ Services/                ToastService, StartupRegistration, UpdateService
│  └─ Lidget.StatusLine/          NativeAOT console app: lidget-statusline.exe
├─ tests/Lidget.Tests/            xUnit, fixtures/ with sanitized recorded responses
├─ assets/pricing.json            model prices for each million tokens
└─ docs/
   ├─ plans/lidget-plan.md        this plan
   └─ qa-checklist.md             manual shell-integration checks
```

### Data model

```csharp
public enum LimitKind { Session, Weekly, Other }
public enum ProviderStatus { Ok, Stale, NeedsLogin, NotInstalled, RateLimited, Error }

public sealed record LimitWindow(
    string Id,              // stable, for example "claude.five_hour"
    LimitKind Kind,
    string Label,           // "Session (5h)", "Weekly"
    double UsedPercent,     // 0 to 100
    DateTimeOffset? ResetsAt,
    string Source,          // "endpoint", "statusline", "app-server"
    DateTimeOffset ObservedAt);

public sealed record CostSummary(decimal Today, decimal Last7Days, decimal Last30Days, string Currency)
{
    public IReadOnlyList<string> UnpricedModels { get; init; } = [];
}

public sealed record ProviderSnapshot(
    string ProviderId,      // "claude", "codex"
    ProviderStatus Status,
    IReadOnlyList<LimitWindow> Limits,
    string? StatusMessage,  // user-facing action, for example "Run `codex login`"
    DateTimeOffset UpdatedAt);

public interface IUsageProvider : IAsyncDisposable
{
    string Id { get; }
    string DisplayName { get; }
    Task<ProviderSnapshot> RefreshAsync(CancellationToken ct);
    event EventHandler<ProviderSnapshot>? SnapshotPushed; // app-server notifications, statusline feed
}
```

The tightest limit is the `LimitWindow` with the highest `UsedPercent` (D19).
Use `TimeProvider` for all time access so that tests can control the clock.

### Data flow

1. `RefreshScheduler` calls `RefreshAsync` on each enabled provider at the interval (D23).
2. Each provider returns a `ProviderSnapshot`. A failure in one provider does not stop the others.
3. Push sources raise `SnapshotPushed` between refreshes.
4. The scheduler publishes each snapshot to the view models, `HistoryStore`, and `ThresholdEvaluator`.
5. `CostTracker` scans the session logs of enabled providers at the refresh interval (D38). It also scans when the flyout opens and the last scan is older than 60 seconds. It publishes one `CostSummary` for each provider to the view models.

### Claude guarded refresh (D10)

1. Read `.credentials.json`. Keep the file bytes, the last write time, and a hash.
2. If the access token expires more than 5 minutes from now, use it. Do not refresh.
3. Read the file again. If it changed, use the new token and go back to step 2.
4. Send the refresh request.
5. Read the file again. If it changed since step 3, discard the refresh result and use the file token.
6. Write the new tokens to the file, and keep all other fields unchanged. Replace the file atomically with `AtomicFile`.
7. If the refresh returns `refresh_token_reused` or an equivalent error, read the file again and retry one time.
8. If the refresh fails, set the status to `NeedsLogin` with the message "Open Claude Code to sign in again".

On HTTP 401 from the usage endpoint, run one forced refresh and retry the request one time.

### Claude statusline feed (D11)

- When the user enables the feed, Lidget does these steps:
  1. Copy `~/.claude/settings.json` to `settings.json.lidget-backup`.
  2. Save the current `statusLine` object to `%LOCALAPPDATA%\LidgetData\statusline-original.json`.
  3. Set `statusLine` to `{ "type": "command", "command": "<path>\\lidget-statusline.exe" }`.
- Edit the file with `System.Text.Json.Nodes` so that all other keys stay unchanged.
- When the user disables the feed, Lidget restores the saved `statusLine` object, or removes the key if no original existed.
- `lidget-statusline.exe` does these steps:
  1. Read stdin.
  2. If `rate_limits` is present, write it with a timestamp to `%LOCALAPPDATA%\LidgetData\claude-statusline.json` atomically.
  3. Run the original command with the same stdin, and copy its stdout to stdout.
  4. If no original command exists, write nothing.
- `lidget-statusline.exe` must finish in less than 100 ms when no original command exists. Errors in the feed must not change the output of the original command.
- `ClaudeStatusLineSource` watches `claude-statusline.json` with `FileSystemWatcher` and raises `SnapshotPushed`.
- `ClaudeProvider` merges both sources: for each limit, the newer `ObservedAt` wins.
- Project-level `statusLine` settings override the user setting. The Settings window states this limitation.
- Claude Code runs the statusline only in its terminal interface. D45 adds a T3 Code feed for sessions in T3 Code, and [Data sources and files](../data-sources.md) describes the current sources.

### Codex app-server client (D12)

- `CodexLocator` finds `codex` on `PATH`, including the npm `codex.cmd` shim. If it does not find `codex`, the status is `NotInstalled` with the message "Install Codex CLI".
- `CodexAppServerClient` starts one `codex app-server` process with redirected stdio.
- Assign the process to a Windows job object with kill-on-close, so that it stops when Lidget stops.
- Send `initialize`, then call `account/rateLimits/read` at each refresh. Apply `account/rateLimits/updated` notifications as they arrive.
- Use hand-written request and response types in `System.Text.Json`. Base them on the schema that `codex app-server` writes for the installed version.
- Ignore unknown fields. A missing required field gives `Error` status with a log entry, not a crash.
- If the process exits, restart it with backoff: 2 s, 10 s, 60 s, then 5 minutes.
- If the response reports no ChatGPT login, the status is `NeedsLogin` with the message "Run `codex login`".

### Taskbar host and fallback (D15 to D17)

`TaskbarHost` embeds the widget and recomputes its position on these events:

- startup
- `TaskbarCreated`
- `WM_DISPLAYCHANGE` and `WM_DPICHANGED`
- `WM_SETTINGCHANGE` (taskbar alignment and theme)
- a 2-second timer that checks the tray rectangle

When Explorer exits, Windows destroys the embedded window without a WPF `Closed` event.
`TaskbarHost` therefore checks the native window handle and its parent at each event, and embeds a new window when the handle is not valid.

If `Shell_TrayWnd` is absent for 30 seconds, the taskbar is not at the bottom, or the widget would cover taskbar buttons (D43), `TaskbarHost` shows `FallbackPillWindow`.
The pill is a topmost, draggable, borderless window with the same widget content.
`TaskbarHost` shows one toast that explains the fallback.

### Banked resets (D57 to D66)

A banked reset is provider-neutral in `Lidget.Core`. Each provider maps its own data to this model.

```csharp
public sealed record BankedReset(
    string Id,                 // Codex credit ID or Claude grant ID. Lidget does not log it.
    string? Title,             // provider text, for example "Full reset (Weekly + 5 hr)"
    int Count,                 // 1 for Codex, `resets_left` for Claude
    DateTimeOffset? GrantedAt,
    DateTimeOffset? ExpiresAt,
    bool CanRedeemNow);

public sealed record ResetSummary(
    int AvailableCount,
    IReadOnlyList<BankedReset>? Resets,  // null: only the count is known
    string? NextResetId,                 // the reset that the provider redeems first
    DateTimeOffset ObservedAt);

public enum RedeemOutcome
{
    Reset, NothingToReset, NoReset, AlreadyRedeemed,
    CoolingDown, RateLimited, NeedsLogin, Unconfirmed, Failed
}

public interface IResetRedeemer
{
    Task<RedeemOutcome> RedeemAsync(string resetId, CancellationToken ct);
}
```

`ProviderSnapshot` gets an optional `ResetSummary`. A provider that implements `IResetRedeemer` can redeem.

| Item | Claude | Codex |
| --- | --- | --- |
| Read | `cedar_ember` block of the usage response (D58) | `rateLimitResetCredits` of `account/rateLimits/read` (D60) |
| Fields | `eligible`, `grants` (`id`, `label`, `resets_left`, `starts_at`, `ends_at`, `paused`, `usable_now`), `next_grant_id` | `availableCount`, `credits` (`id`, `title`, `description`, `status`, `grantedAt`, `expiresAt`) |
| Redeem | `POST /api/organizations/{organization}/reset_rate_limits` with `program`, `grant_id`, `request_id` | `account/rateLimitResetCredit/consume` with `creditId`, `idempotencyKey` |
| Results | `reset`, `already_used`, `not_limited`, `cooldown`, `ineligible`, `unavailable` | `reset`, `nothingToReset`, `noCredit`, `alreadyRedeemed` |
| Which reset | The grant in `next_grant_id` only | The reset that the user selects |

Data flow:

1. Each provider puts its `ResetSummary` in the snapshot. Claude keeps the last summary when a refresh uses the saved response or a feed.
2. `ResetTracker` compares each summary with the stored resets, and writes reset events to `history.db` (D65).
3. `ResetExpiryEvaluator` gives the expiry warnings (D64). It uses the same saved state as `ThresholdEvaluator`, so a restart does not repeat a toast.
4. The flyout shows the **Resets** row from the snapshot and the history from the store (D63).
5. For a redemption, the redeemer saves the idempotency key, sends the request, and saves the result (D61).
   A timeout or an `unavailable` result keeps the key. The next try uses the same key.
6. After a final result, Lidget refreshes the provider, so that the limits and the reset list are current.

The redemption service has no user interface code.
A later automatic redemption rule can use it without a change (see [Later](#later)).

## Work breakdown

Milestones M0 to M4 built the first release, 0.1.0. All their tasks are complete.
Each later change has a decision in [Decisions](#decisions) and an entry in the [Evidence log](#evidence-log).
M5 is complete for the release 0.3.0, except the manual toast check of T5.7.

### M0 — Bootstrap and spikes

Outcome: the solution builds, and three spikes prove the three unknowns: the Claude endpoint, the Codex app-server, and taskbar embedding.

- [x] **T0.1 Bootstrap the repository**
  - Objective: create a buildable solution with CI.
  - Touches: `.gitignore`, `.gitattributes`, `LICENSE` (MIT), `README.md` (stub with purpose and "work in progress"), `Lidget.sln`, `Directory.Build.props`, all projects in [Architecture](#architecture), `src/Lidget.Core/AppInfo.cs`, `.github/workflows/ci.yml`.
  - Depends on: none.
  - Steps:
    1. Install the .NET 10 SDK: `winget install Microsoft.DotNet.SDK.10`.
    2. Run `git init -b main`.
    3. Create the solution and projects.
    4. Commit this plan with the bootstrap.
  - Acceptance: `dotnet build -c Release` and `dotnet test` pass. `Lidget.App` starts and shows an empty window. CI YAML runs `dotnet build` and `dotnet test` on `windows-latest`.
  - Execution skill: lean-build.
  - Parallel-safe: no.

- [x] **T0.2 Spike: Claude usage endpoint**
  - Objective: prove that the endpoint returns session and weekly limits with the user's real login.
  - Touches: `tests/Lidget.Tests/fixtures/claude/` (sanitized responses), plan evidence log.
  - Depends on: T0.1.
  - Steps:
    1. Read the OpenUsage Claude files in [Claude data sources](#claude-data-sources).
    2. Write a temporary console command that reads the token and calls the usage endpoint. The command must not refresh tokens.
    3. Save the response with all identifiers replaced by synthetic values.
    4. Record the response fields, the refresh URL, the client ID source, and the credentials file shape in the evidence log.
  - Acceptance: a fixture shows the 5-hour and 7-day windows with utilization and reset times.
  - Execution skill: investigate-first.
  - Parallel-safe: yes, with T0.3 and T0.4.

- [x] **T0.3 Spike: Codex app-server**
  - Objective: prove that `account/rateLimits/read` returns the 5-hour and weekly windows.
  - Touches: `tests/Lidget.Tests/fixtures/codex/` (sanitized JSON-RPC transcript and generated schema), plan evidence log.
  - Depends on: T0.1.
  - Steps:
    1. Run `codex --version` and record the version.
    2. Generate the JSON schema for the installed version.
    3. Start `codex app-server`. Send `initialize` and `account/rateLimits/read`.
    4. Record the message framing, the handshake, and the response shape.
  - Acceptance: a transcript fixture shows both windows with used percent and reset time, and the evidence log records the Codex version.
  - Execution skill: investigate-first.
  - Parallel-safe: yes, with T0.2 and T0.4.

- [x] **T0.4 Spike: taskbar embedding**
  - Objective: prove a WPF child window in the taskbar, left of the tray.
  - Touches: `src/Lidget.App/Shell/` (spike code that T2.1 can keep).
  - Depends on: T0.1.
  - Acceptance:
    - A colored placeholder shows left of the tray at 100% and 150% scale.
    - The placeholder comes back after `taskkill /f /im explorer.exe` and `start explorer.exe`.
    - The placeholder does not cover task buttons with centered or left alignment.
  - Execution skill: investigate-first.
  - Parallel-safe: yes, with T0.2 and T0.3.

### M1 — Core and providers

Outcome: `Lidget.Core` and `Lidget.Providers` produce correct snapshots for both providers, and unit tests prove the logic.

- [x] **T1.1 Core model and settings**
  - Objective: add the data model, the provider interface, the settings store, and the atomic file writer.
  - Touches: `src/Lidget.Core/Models/`, `Providers/IUsageProvider.cs`, `Storage/SettingsStore.cs`, `Storage/AtomicFile.cs`, tests.
  - Depends on: T0.1.
  - Acceptance: tests prove these points:
    - Settings round-trip with the defaults for D22 and D23.
    - The tightest-limit selection is correct.
    - `AtomicFile` writes a temporary file in the same directory, replaces the target, and leaves no temporary file.
  - Execution skill: lean-build.
  - Parallel-safe: no.

- [x] **T1.2 Refresh scheduler**
  - Objective: refresh providers on the interval, on demand, and with backoff.
  - Touches: `src/Lidget.Core/Refresh/`, tests.
  - Depends on: T1.1.
  - Acceptance: tests with a fake `TimeProvider` prove the interval, the 60-second staleness rule, the 429 backoff, provider isolation, and push snapshots.
  - Execution skill: lean-build.
  - Parallel-safe: yes, with T1.3 to T1.6.

- [x] **T1.3 Claude credential store with guarded refresh**
  - Objective: implement [Claude guarded refresh](#claude-guarded-refresh-d10).
  - Touches: `src/Lidget.Providers/Claude/ClaudeCredentialStore.cs`, tests.
  - Depends on: T0.2, T1.1.
  - Acceptance: tests with temporary directories and a fake HTTP handler prove these points:
    - The store does not refresh a valid token.
    - The written file keeps unknown fields.
    - The write is atomic.
    - A file changed during refresh wins.
    - The store retries one time after `refresh_token_reused`.
    - `CLAUDE_CONFIG_DIR` changes the path.
    - No token text appears in log output.
  - Execution skill: lean-build.
  - Parallel-safe: yes, with T1.2, T1.5, and T1.6.

- [x] **T1.4 Claude usage client, mapper, and provider**
  - Objective: map the endpoint response to a `ProviderSnapshot`.
  - Touches: `src/Lidget.Providers/Claude/ClaudeUsageClient.cs`, `ClaudeUsageMapper.cs`, `ClaudeProvider.cs`, tests.
  - Depends on: T1.3.
  - Acceptance: fixture tests prove the session and weekly mapping, the 401 retry, the 429 `RateLimited` status, and `NeedsLogin` when no credentials file exists.
  - Execution skill: lean-build.
  - Parallel-safe: yes, with T1.5.

- [x] **T1.5 Codex app-server client and provider**
  - Objective: implement [Codex app-server client](#codex-app-server-client-d12).
  - Touches: `src/Lidget.Providers/Codex/`, tests.
  - Depends on: T0.3, T1.1.
  - Acceptance: tests with a fake stdio transport replay the T0.3 transcript and prove these points:
    - The mapper produces both windows.
    - Notifications push snapshots.
    - Unknown fields are ignored.
    - The backoff sequence is correct.
    - The status is `NotInstalled` or `NeedsLogin` in each case.
    - A manual run against the real CLI shows current values.
  - Execution skill: lean-build.
  - Parallel-safe: yes, with T1.3 and T1.4.

- [x] **T1.6 Claude statusline feed**
  - Objective: implement [Claude statusline feed](#claude-statusline-feed-d11).
  - Touches: `src/Lidget.StatusLine/`, `src/Lidget.Core/StatusLine/StatusLineFiles.cs`, `src/Lidget.Providers/Claude/ClaudeStatusLineSource.cs`, `src/Lidget.Providers/Claude/ClaudeStatusLineInstaller.cs`, tests.
  - Depends on: T1.1, T1.4.
  - Acceptance:
    - Tests prove that enabling and disabling the feed in `settings.json` keeps other keys, restores the original, and removes the key when no original existed.
    - Tests prove that the wrapper forwards stdin and stdout of an original command.
    - Tests prove that the provider merge prefers the newer reading.
    - A manual check in Claude Code shows the original statusline unchanged, and `claude-statusline.json` updates.
  - Execution skill: lean-build.
  - Parallel-safe: no.

### M2 — Taskbar widget, flyout, and settings

Outcome: a user can run Lidget, see the widget in the taskbar, open the flyout, and change settings.

- [x] **T2.1 Taskbar host and fallback pill**
  - Objective: make the T0.4 spike a complete `TaskbarHost` with the fallback in [Taskbar host and fallback](#taskbar-host-and-fallback-d15-to-d17).
  - Touches: `src/Lidget.App/Shell/`.
  - Depends on: T0.4.
  - Acceptance: these shell items of `docs/qa-checklist.md` pass:
    - Explorer restart.
    - 100%, 150%, and 200% scale.
    - Alignment change and auto-hide taskbar.
    - The fallback pill when embedding is forced to fail.
  - Execution skill: lean-build.
  - Parallel-safe: yes, with T2.4.

- [x] **T2.2 Widget view**
  - Objective: show logo, bar, and percentage for each enabled provider (D6, D19, D20).
  - Touches: `src/Lidget.App/Views/WidgetView.xaml`, `ViewModels/UsageViewModel.cs`, `ViewModels/ProviderViewModel.cs`, `Resources/ProviderIcons.xaml`.
  - Depends on: T1.2, T1.4, T1.5, T2.1.
  - Acceptance:
    - The widget shows live data for both providers.
    - Colors change at 75% and 90%.
    - Non-`Ok` statuses show a gray bar and a status glyph.
    - The tooltip shows reset countdowns.
    - The right-click menu runs Refresh, Settings, and Quit.
    - The widget text matches the clock in light and dark themes.
  - Execution skill: lean-build.
  - Parallel-safe: no.

- [x] **T2.3 Flyout**
  - Objective: show provider detail cards above the widget (D7, D21, D36).
  - Touches: `src/Lidget.App/Views/FlyoutWindow.xaml`, `ViewModels/UsageViewModel.cs`.
  - Depends on: T2.2.
  - Acceptance:
    - Left-click opens the flyout above the widget with Acrylic, and a second click or focus loss closes it.
    - The cards show session and weekly bars, countdowns, status messages, and last-updated time.
    - The refresh button refreshes the providers.
    - The cost tiles and the chart have layout slots, hidden until M3.
  - Execution skill: lean-build.
  - Parallel-safe: no.

- [x] **T2.4 Settings window and startup registration**
  - Objective: give the user control of each setting in D22.
  - Touches: `src/Lidget.App/Views/SettingsWindow.xaml`, `ViewModels/SettingsViewModel.cs`, `Services/StartupRegistration.cs`.
  - Depends on: T1.1, T1.6.
  - Acceptance:
    - Each setting saves and applies without a restart.
    - Start with Windows adds and removes the `Run` value.
    - The statusline toggle calls the T1.6 editor and states the project-level limitation.
  - Execution skill: lean-build.
  - Parallel-safe: yes, with T2.1.

### M3 — History, costs, and notifications

Outcome: the flyout shows the history chart and cost tiles, and threshold notifications work.

- [x] **T3.1 History store**
  - Objective: keep limit history in SQLite (D26).
  - Touches: `src/Lidget.Core/Storage/HistoryStore.cs`, tests.
  - Depends on: T1.2.
  - Acceptance: tests prove the schema creation, one row for each limit at each snapshot, and the retention purge.
    Tests also prove range queries for 24 hours and 7 days.
  - Execution skill: lean-build.
  - Parallel-safe: yes, with T3.3 and T3.4.

- [x] **T3.2 History chart**
  - Objective: show usage over time in the flyout with LiveCharts2.
  - Touches: `src/Lidget.App/Views/HistoryChartView.xaml`, `ViewModels/HistoryViewModel.cs`, `src/Lidget.Core/Storage/HistoryRecorder.cs`.
  - Depends on: T2.3, T3.1.
  - Acceptance: the chart shows each limit for 24 hours and 7 days, with a toggle between the two ranges.
    The chart follows the theme and shows an empty state when no data exists.
  - Execution skill: lean-build.
  - Parallel-safe: no.

- [x] **T3.3 Local cost estimates**
  - Objective: show API-equivalent cost for Today, 7 days, and 30 days (D27).
  - Touches: `src/Lidget.Providers/Claude/ClaudeLogScanner.cs`, `src/Lidget.Providers/Codex/CodexLogScanner.cs`, `src/Lidget.Core/Costs/`, `assets/pricing.json`, `src/Lidget.App/Views/FlyoutWindow.xaml`, `THIRD-PARTY-NOTICES.md`, tests.
  - Depends on: T1.4, T1.5, T3.1.
  - Steps:
    1. Port the parsing and deduplication rules from the OpenUsage scanners.
    2. Keep the read position of each file in SQLite, so that each refresh reads only new lines.
    3. Price input, output, cache-write, and cache-read tokens for each model from `pricing.json`.
    4. Group by local calendar day.
    5. Count tokens of unknown models, and show "some models not priced" in the flyout.
  - Acceptance: fixture tests prove the totals, the deduplication, the incremental reads, and the day boundaries. The flyout tiles show the label "API-equivalent estimate".
  - Execution skill: lean-build.
  - Parallel-safe: yes, with T3.1 and T3.4 after its dependencies.

- [x] **T3.4 Threshold notifications**
  - Objective: show toasts at the configured thresholds (D28) and for the embedding fallback (D17).
  - Touches: `src/Lidget.Core/Notifications/ThresholdEvaluator.cs`, `src/Lidget.App/Services/ToastService.cs`, `src/Lidget.App/App.xaml.cs`, tests.
  - Depends on: T1.2, T2.1.
  - Acceptance:
    - Tests prove one notification for each threshold in each limit window, with the key (provider, limit ID, `ResetsAt`).
    - Tests prove that no repeat occurs after a restart (state persisted) and that the reset notice obeys its setting.
    - A manual check shows a real toast.
  - Execution skill: lean-build.
  - Parallel-safe: yes, with T3.1 and T3.3.

### M4 — Release

Outcome: a tagged commit produces an installable, self-updating release.
The release stays local until the user approves publication.

- [x] **T4.1 Velopack integration and release workflow**
  - Objective: install and update with Velopack from GitHub Releases (D13, D35).
  - Touches: `src/Lidget.App/Program.cs` (`VelopackApp.Build().Run()` first in `Main`), `Services/UpdateService.cs`, `scripts/pack.ps1`, `dotnet-tools.json`, `.github/workflows/release.yml`.
  - Depends on: M2.
  - Steps:
    1. Check for updates at startup and every 24 hours.
    2. Download updates in the background, and apply them at the next start.
    3. On a `v*` tag, the workflow runs `dotnet publish -r win-x64 --self-contained`, then `vpk pack`, then `vpk upload github`.
    4. Include `lidget-statusline.exe` in the package.
    5. In the Velopack uninstall hook, restore the Claude Code statusline setting, remove the `Run` value, and call `ToastNotificationManagerCompat.Uninstall()`.
  - Acceptance:
    - A local `vpk pack` installs Lidget.
    - A second local package with a higher version updates the installed app from a local feed.
    - The workflow YAML passes `actionlint` or a dry run.
  - Execution skill: lean-build.
  - Parallel-safe: yes, with T4.2.

- [x] **T4.2 Documentation**
  - Objective: write the minimum docs for users and contributors.
  - Touches: `README.md`, `docs/qa-checklist.md`, `docs/images/`, `THIRD-PARTY-NOTICES.md`.
  - Depends on: M3.
  - The README contains these parts:
    - What Lidget does, with a screenshot.
    - Install steps, including the SmartScreen warning for unsigned builds.
    - The data sources and the files that Lidget reads and writes.
    - A statement that the Claude endpoint is undocumented and can change.
    - Build and test commands.
  - Load the `repo-docs` skill before you write these docs.
  - Acceptance: the `repo-docs` audit script passes on the changed docs, and each command in the README runs.
  - Execution skill: lean-build.
  - Parallel-safe: yes, with T4.1.

- [x] **T4.3 Release candidate QA**
  - Objective: prove the success criteria on a clean install.
  - Touches: plan evidence log.
  - Depends on: T4.1, T4.2.
  - Acceptance:
    - Every item in `docs/qa-checklist.md` passes on an installed build, and the evidence log records the results with the revision.
    - Do not publish a release or push a tag until the user approves. The user approved the v0.1.0 release on 2026-10-22.
  - Open gate: the one-week check continues after the release.
  - Execution skill: verify-and-stop.
  - Parallel-safe: no.

### M5 — Banked resets

Outcome: for Claude and Codex, the user sees the banked resets, gets a warning before one expires, and can redeem one in Lidget.
The release is 0.3.0. Update the guide that owns each behavior in the same task.

- [x] **T5.1 Spike: Claude reset block**
  - Objective: prove the `cedar_ember` block on the maintainer's account (D58).
  - Touches: `tests/Lidget.Tests/fixtures/claude/`, plan evidence log.
  - Depends on: none.
  - Steps:
    1. Read `apps/server/src/provider/claudeResetCredits.ts` in T3 Code.
    2. Add `cedar_ember=1` to the usage request in a Debug build. Use `LIDGET_DATA_DIR` with a copy of the data folder.
    3. Let the Debug build send its usual request. Do not send an extra request.
    4. Save the response as a fixture. Replace each grant ID and each account value.
    5. Save a Codex detail response as a fixture in the same way.
  - Acceptance:
    - The evidence log has the field list, and the count agrees with the Claude usage page.
    - The log shows one usage request for the run.
    - The limit values of the response agree with a response without the parameter.
  - Execution skill: investigate-first.
  - Parallel-safe: yes, with T5.2.

- [x] **T5.2 Reset model, tracker, and history**
  - Objective: add the model in [Banked resets](#banked-resets-d57-to-d66), and record reset events (D65).
  - Touches: `src/Lidget.Core/Models/ProviderSnapshot.cs`, `src/Lidget.Core/Resets/` (new), `src/Lidget.Core/Storage/HistoryStore.cs`, tests.
  - Depends on: none.
  - Acceptance:
    - Tests prove the schema migration of an existing `history.db`.
    - Tests prove each event: first seen, redeemed in Lidget, used in another app, and expired.
    - Tests prove that a summary with only a count, and a refresh without reset data, write no false event.
    - Tests prove that a Claude grant with a lower `resets_left` records one use for each step.
  - Execution skill: lean-build.
  - Parallel-safe: yes, with T5.1.

- [x] **T5.3 Claude reset source**
  - Objective: read Claude banked resets with the usage request (D58, D59).
  - Touches: `src/Lidget.Providers/Claude/ClaudeEndpoints.cs`, `ClaudeUsageClient.cs`, `ClaudeResetMapper.cs` (new), `ClaudeProvider.cs`, `THIRD-PARTY-NOTICES.md`, `docs/data-sources.md`, tests.
  - Depends on: T5.1, T5.2.
  - Acceptance:
    - Tests prove the mapper with the fixture: paused grants, grants that are not usable, expired grants, and a missing block.
    - Tests prove that a refresh from the saved response or a feed keeps the last reset summary.
    - Tests prove the 6-hour rule with a fake clock, and that the rule obeys the `Retry-After` wait and the 30-minute minimum.
    - `THIRD-PARTY-NOTICES.md` has a T3 Code entry.
  - Execution skill: lean-build.
  - Parallel-safe: yes, with T5.4.

- [x] **T5.4 Codex reset source**
  - Objective: read Codex banked resets from the app-server (D60).
  - Touches: `src/Lidget.Providers/Codex/CodexProvider.cs`, `CodexRateLimitMapper.cs`, `docs/data-sources.md`, tests.
  - Depends on: T5.2.
  - Acceptance:
    - Tests prove the count from a background read, and the detail read for each rule in D60.
    - Tests prove that a credit with the status `redeeming`, `redeemed`, or `unknown` is not available.
    - A response without `rateLimitResetCredits`, from an older Codex version, gives no reset data and no error.
  - Execution skill: lean-build.
  - Parallel-safe: yes, with T5.3.

- [x] **T5.5 Redemption**
  - Objective: redeem one reset safely for each provider (D61).
  - Touches: `src/Lidget.Core/Resets/`, `src/Lidget.Providers/Claude/ClaudeResetClient.cs` (new), `src/Lidget.Providers/Codex/CodexProvider.cs`, `AGENTS.md`, `docs/data-sources.md`, tests.
  - Depends on: T5.3, T5.4.
  - Acceptance:
    - Tests prove each result in the table in [Banked resets](#banked-resets-d57-to-d66), with a fake HTTP handler and a fake transport.
    - Tests prove that a timeout keeps the key, that a restart reads the key again, and that a final result deletes it.
    - Tests prove that a second redemption for the same provider waits for the first.
    - Tests prove that the Claude request has the URL, the headers, and the body fields of the T3 Code request.
    - The Claude request obeys HTTP 429, and shows a refused login as `NeedsLogin`.
    - The log has the result of each redemption. It has no reset ID, no organization ID, and no token.
    - `AGENTS.md` has the rule that Lidget redeems a reset only after the user confirms.
    - No test redeems a real reset.
  - Execution skill: lean-build.
  - Parallel-safe: no.

- [x] **T5.6 Flyout: resets, redemption, and history**
  - Objective: show the **Resets** row, the confirmation dialog, and the history (D62, D63).
  - Touches: `src/Lidget.App/Views/FlyoutWindow.xaml`, `Views/RedeemDialog.xaml` (new), `ViewModels/ProviderViewModel.cs`, `ViewModels/ResetsViewModel.cs` (new), `docs/user-guide.md`.
  - Depends on: T5.2, T5.5.
  - Acceptance:
    - The row shows the count and the next expiry time, and it is hidden without reset data.
    - The dialog shows the title, the expiry time, and the session and weekly used share. **Cancel** is the default button.
    - Each redemption result shows a message in plain words.
    - The history list shows each event with its time.
    - The Debug build shows the row for the two providers at 100% and 150% scale, in light and dark themes.
  - Execution skill: lean-build.
  - Parallel-safe: yes, with T5.7.

- [ ] **T5.7 Expiry warnings**
  - Objective: warn before a reset expires (D64).
  - Touches: `src/Lidget.Core/Notifications/ResetExpiryEvaluator.cs` (new), `src/Lidget.Core/Models/LidgetSettings.cs`, `src/Lidget.App/Services/ToastService.cs`, `Views/SettingsWindow.xaml`, `docs/user-guide.md`, tests.
  - Depends on: T5.2.
  - Acceptance:
    - Tests prove one toast at 24 hours and one at 2 hours for each reset, with a fake clock.
    - Tests prove no repeat after a restart, and no toast for a reset that is redeemed or first seen after its warning time.
    - The setting stops the toasts.
    - A manual check shows a real toast, and a click opens the flyout.
  - Execution skill: lean-build.
  - Parallel-safe: yes, with T5.6.

- [x] **T5.8 Ring widget style and reset dot**
  - Objective: add the Rings style and the dot for available resets (D66).
  - Touches: `src/Lidget.App/Views/WidgetView.xaml`, `Shell/FallbackPillWindow.cs`, `ViewModels/ProviderViewModel.cs`, `src/Lidget.Core/Models/LidgetSettings.cs`, `Views/SettingsWindow.xaml`, `docs/user-guide.md`.
  - Depends on: T5.2.
  - Acceptance:
    - **Widget style** changes the widget at once, and the Bars style is the same as in 0.2.2.
    - The rings use the severity colors (D20) and the display mode (D44). A status that is not `Ok` shows gray rings.
    - The dot shows in the two styles, and **Show resets in the taskbar** removes it.
    - The widget width changes with the style, and the taskbar space check (D43) uses the new width.
    - The Debug build passes the display checks at 100%, 150%, and 200% scale, and the idle CPU check (D53).
  - Execution skill: lean-build.
  - Parallel-safe: yes, with T5.6 and T5.7.

- [x] **T5.9 Release candidate QA**
  - Objective: prove M5 on an installed build.
  - Touches: `docs/qa-checklist.md`, plan evidence log.
  - Depends on: T5.1 to T5.8.
  - Acceptance:
    - `docs/qa-checklist.md` has rows for the resets, the warnings, the history, and the Rings style, and each row passes.
    - One live Codex redemption passes. The maintainer approved it on 2026-11-10.
    - No live Claude redemption. The tests of T5.5 prove that the Claude request agrees with the T3 Code request.
    - Do not publish a release or push a tag until the user approves.
  - Execution skill: verify-and-stop.
  - Parallel-safe: no.

## Verification strategy

- **Unit tests** (`dotnet test`) cover these items with recorded fixtures and fake clocks:
  - mappers
  - the guarded refresh
  - the settings editor
  - the scheduler
  - threshold logic
  - history queries
  - log scanners
  - pricing
- No unit test calls a live endpoint or the real CLI.
- No test redeems a real banked reset. T5.9 has one live Codex redemption, and no live Claude redemption.
- **Manual live checks** prove each provider against the real logins of the developer (T0.2, T0.3, T1.5, T1.6).
- **Manual shell QA** uses `docs/qa-checklist.md`:
  - Explorer restart
  - 100%, 150%, and 200% scale
  - light and dark themes, and an accent color change
  - left and centered alignment, and auto-hide
  - a full-screen app
  - sleep and resume
  - the forced fallback pill
  - the CLI login after one week of use
- **CI** builds and runs unit tests on each push.
- **Final gate:** T4.3 passes on an installed Velopack build, and each success criterion in [Goals and success criteria](#goals-and-success-criteria) has a recorded check.

## Risks and mitigations

| Risk | Likelihood / impact | Mitigation or early signal |
| --- | --- | --- |
| Anthropic changes or removes the OAuth usage endpoint | Medium / high | All endpoint code is in `ClaudeUsageClient` and `ClaudeUsageMapper`. The statusline feed gives a second source. The status shows `Error` with a clear message. |
| Guarded refresh races with a Claude Code refresh and logs the CLI out | Low / high | Read the file again before and after refresh, write atomically, retry one time. The one-week CLI login check in QA. |
| Windows update changes the taskbar structure and embedding fails | Medium / high | Fallback pill and toast (D17). All taskbar code is in `TaskbarHost`. |
| `codex app-server` protocol changes between Codex versions | Medium / medium | Tolerant parsing, recorded tested version, `Error` status with the Codex version in the log. |
| Codex CLI is not installed for a user who has a ChatGPT plan | Medium / low | `NotInstalled` status with an install instruction. A direct endpoint fallback was dropped (D56). |
| Unsigned installer triggers SmartScreen and stops installs | High / medium | README explains the warning. Signing is listed in [Later](#later). |
| Session log formats change and cost estimates become wrong | Medium / low | Tolerant parsing, an "estimate" label, and a list of unpriced models under the cost tiles. |
| A rename after the first public release breaks automatic updates, because the Velopack package ID changes | Medium / high | Choose the final name before the first public release (D33). |
| Explorer sends messages to the embedded widget window and waits while the Lidget UI thread is busy, so the taskbar freezes | Low / high | Keep work off the UI thread. FluentFlyout reports freezes with some shell mods and filters such messages. If QA sees a freeze, add a message filter to `TaskbarWidgetWindow` (do not copy FluentFlyout code). |
| Anthropic renames or removes the `cedar_ember` block or the reset endpoint | Medium / medium | A missing block hides the **Resets** row for Claude (D58). All the code is in `ClaudeResetMapper` and `ClaudeResetClient`. |
| A lost response during a redemption spends a second reset | Low / high | The saved idempotency key (D61), and tests for a timeout and a restart. |
| The Claude redemption fails for users, because no live check ran before the release | Low / medium | The request agrees with the T3 Code request (T5.5). Each failure shows a message, and the reset stays available. |
| Old reset data offers a reset that another app used | Medium / low | The provider answers `already_used` or `noCredit`. Lidget shows the message and refreshes. |

## Assumptions to confirm

- **Final app name.** Confirmed on 2026-10-22: the name stays "Lidget" (D42).
- **Repository.** Confirmed on 2026-10-22: `https://github.com/Stebulous/lidget` exists and is public. It is the update feed in `AppInfo.RepositoryUrl`.
- **Claude endpoint.** The plan assumes the endpoint and refresh URL in [Claude data sources](#claude-data-sources). Confirm in T0.2, before T1.3.
- **Codex app-server.** The plan assumes `account/rateLimits/read` gives the 5-hour and weekly windows. Confirm in T0.3, before T1.5.
- **Toast library.** `Microsoft.Toolkit.Uwp.Notifications` works in the Debug build and in a Velopack install (T3.4 and T4.1 evidence).

- **Claude reset block.** Confirmed on 2026-11-10 in T5.1: the block has the fields in [Banked resets](#banked-resets-d57-to-d66), but only for the Claude Code user agent (D67).
- **Claude reset data age.** Confirmed on 2026-11-10: the maintainer accepts the 6-hour rule of D59.
- **Claude grant order.** The plan assumes that only the grant in `next_grant_id` can be redeemed, as in T3 Code. Lidget shows **Use reset** only for that grant.
- **Reset dot.** Confirmed on 2026-11-10: the dot is on by default (D66).
- **Claude redemption.** The plan assumes that the T3 Code request works for Lidget, because T3 Code uses it with the same login. No live check proves it before the release.

## Later

D56 and D57 sort these candidates. Record a new decision before you start one.

Next:

- Usage trends and forecasts from history across limit windows. D50 gives the run-out time in the current window only.
- Automatic redemption of a reset shortly before it expires, as [reset-reaper](https://github.com/Stebulous/reset-reaper) does for Codex.
  It is an optional feature, and it needs its own plan. Lidget does not run while the computer is off or asleep.

Parked:

- Code signing with Azure Trusted Signing.
- winget publication, after code signing.
- `win-arm64` builds. Arm64 devices can run the `win-x64` build with emulation.
- More providers: Cursor, GitHub Copilot, Gemini or Antigravity, OpenRouter, Z.ai. Each one needs an account for the live checks.
- Account switching and multiple accounts.
- A CLI and a local HTTP API for limit data, like OpenUsage.
- Widgets on secondary monitors and support for a vertical taskbar.
- An optional tray icon.

## Evidence log

Each entry has a date, a revision, the commands, the results, and the open gates.

### 2026-10-22 — T0.2 Claude usage endpoint spike (revision `f784c92`)

- Command: a temporary Node.js script outside the repository read `~/.claude/.credentials.json` and sent one `GET https://api.anthropic.com/api/oauth/usage`. The script did not refresh tokens.
- Request headers: `Authorization: Bearer <access token>`, `Accept: application/json`, `anthropic-beta: oauth-2025-04-20`, `User-Agent: claude-cli/2.1.308 (external, cli)`.
- Result: HTTP 200. Fixture: `tests/Lidget.Tests/fixtures/claude/usage-pro.json` (Pro plan). The response has no account identifiers.
- The response gives each limit in two forms:
  - Legacy keys `five_hour` and `seven_day`, each with `utilization` (0 to 100) and `resets_at` (ISO 8601).
  - A `limits` array. Each entry has `kind` (`session`, `weekly_all`, `weekly_scoped`), `group`, `percent`, `severity`, `resets_at`, `scope`, and `is_active`.
- OpenUsage reads the `limits` array for model-scoped weekly limits, because the legacy `seven_day_<model>` keys are now `null`. The mapper must prefer `limits` and use the legacy keys as a fallback.
- Credentials file shape: top-level keys `claudeAiOauth` and `mcpOAuth`. `claudeAiOauth` has `accessToken`, `refreshToken`, `expiresAt` (Unix milliseconds), `refreshTokenExpiresAt`, `scopes`, `subscriptionType`, `subscriptionTypeSource`, and `rateLimitTier`.
- Refresh, from OpenUsage `ClaudeAuthStore.swift` and `ClaudeUsageClient.swift`: `POST https://platform.claude.com/v1/oauth/token` with a JSON body. The body has `grant_type: refresh_token`, `refresh_token`, `client_id: 9d1c250a-e61b-44d9-88ed-5944d1962f5e`, and `scope: user:profile user:inference user:sessions:claude_code user:mcp_servers user:file_upload`. The response has `access_token`, `refresh_token`, and `expires_in` (seconds). OpenUsage refreshes when the token expires within 5 minutes.
- Open gates: the refresh request is not tested live. T1.3 tests it with a fake HTTP handler, and the one-week QA check tests it live.

### 2026-10-22 — T0.3 Codex app-server spike (revision `f784c92`)

- Codex version: `codex-cli 0.163.0`, installed through npm (`%APPDATA%\npm\codex.cmd`).
- Command: `codex app-server generate-json-schema --out <dir>`. The relevant schema files are in `tests/Lidget.Tests/fixtures/codex/schema-0.163.0/`.
- Command: a temporary Node.js script started `codex.cmd app-server` and exchanged messages over stdio. The sanitized transcript is `tests/Lidget.Tests/fixtures/codex/app-server-transcript-0.163.0.json`.
- Framing: one JSON object on each line (JSONL). Messages have no `jsonrpc` field. Server notifications include `emittedAtMs`.
- Handshake: request `initialize` with `clientInfo` (`name`, `title`, `version`), then the notification `initialized`.
- `account/rateLimits/read` with `{ "excludeResetCreditDetails": true }` returned `rateLimits` with these fields:
  - `primary`: `usedPercent` 86, `windowDurationMins` 300, `resetsAt` in Unix seconds.
  - `secondary`: `usedPercent` 47, `windowDurationMins` 10080.
  - `planType` `plus`, plus `rateLimitsByLimitId` keyed by `codex`.
- `account/read` with `{ "refreshToken": false }` returned the auth mode and the plan. Use it to detect a missing login.
- `account/rateLimits/updated` is a sparse update. Merge its values into the last full read.
- The server also sends unrelated notifications, for example `remoteControl/status/changed` and `account/updated`. The client must ignore unknown methods.
- Map windows by `windowDurationMins`: 300 is the session window, and 10080 is the weekly window.
- Open gates: none for M1.

### 2026-10-22 — T0.4 taskbar embedding spike (revision after `85700c2`)

- Environment: Windows 11 build 26200, 2560 × 1440 display at 125% scale, centered taskbar alignment. FluentFlyout was running with its own taskbar widget.
- Taskbar children found: `TrayNotifyWnd`, `ReBarWindow32`, `Windows.UI.Composition.DesktopWindowContentBridge`, and FluentFlyout's `HwndWrapper`. FluentFlyout's window covers the full taskbar width.
- Code: `src/Lidget.App/Shell/TaskbarHost.cs` changes the window style from `WS_POPUP` to `WS_CHILD`, calls `SetParent` into `Shell_TrayWnd`, and positions the window left of `TrayNotifyWnd` with `SetWindowPos(HWND_TOP)`.
- Result: a transparent WPF window with `AllowsTransparency` showed the placeholder left of the tray chevron. The placeholder did not cover task buttons.
- Explorer restart: `Stop-Process -Name explorer -Force`. Explorer restarted automatically. Lidget embedded a new window in less than 10 seconds, and its position followed the changed tray width.
- Finding: Explorer destroys the child window with the taskbar. A hidden top-level `HwndSource` receives `TaskbarCreated`, and a 2-second timer embeds again.
- Open gates for T2.1: 150% and 200% scale, left alignment, auto-hide, mouse input and context menus in the child window, and the fallback pill.

### 2026-10-22 — T1.4 and T1.5 live provider check

- Command: a temporary console program outside the repository called `ClaudeProvider.RefreshAsync` and `CodexProvider.RefreshAsync` (from `CodexProvider.CreateDefault`) one time each, then refreshed Codex again and disposed it.
- Claude result: `Ok`, plan `Pro`, session 64%, weekly 54%. The token was valid, so no refresh request was sent.
- Codex result: `Ok`, plan `Plus`, session 86%, weekly 47%. The second refresh reused the running app-server.
- Process check after dispose: no `codex app-server` process from the npm installation remained.
- The usage endpoint accepted the `Lidget/0.1.0` User-Agent. Lidget does not send a Claude Code User-Agent.

### 2026-10-22 — T1.6 Claude statusline feed

- Source: [Claude Code statusline documentation](https://code.claude.com/docs/en/statusline).
  - On Windows, Claude Code runs the statusline command in Git Bash when Git Bash is installed, or else in PowerShell. Paths in the command must use forward slashes. `~` works in both shells.
  - `rate_limits.five_hour` and `rate_limits.seven_day` have `used_percentage` (0 to 100) and `resets_at` (Unix seconds). Claude Code drops a window after its `resets_at` time.
  - A custom statusline hides most footer keyboard hints in Claude Code. The Settings toggle (T2.4) must tell the user.
- Implementation: the installer edits only the `statusLine` key and keeps display options such as `padding`. The wrapper runs the original command in the same shell that Claude Code uses.
- Tests: `dotnet test` passed 76 tests. They include an end-to-end run of `lidget-statusline.exe` with the `cat` command in Git Bash.
- NativeAOT publish: `dotnet publish src/Lidget.StatusLine -c Release -r win-x64` gave a 1.9 MB executable. A run without an original command took 12 ms after the first start. The publish needs `vswhere.exe` on `PATH` (`C:\Program Files (x86)\Microsoft Visual Studio\Installer`).
- Open gates: a live check in Claude Code. It changes the user's real Claude Code settings, so it is part of T4.3 QA.

### 2026-10-22 — M2 widget, flyout, and settings (revision after `e40c21c`)

- Environment: the same machine as T0.4 (125% scale, centered taskbar, dark taskbar, dark gray system accent).
- Command: `dotnet build Lidget.sln` gave 0 warnings, and `dotnet test` passed 98 tests.
- Run: the Debug build of `Lidget.exe`, with synthetic clicks from a per-monitor DPI-aware test thread. A DPI-unaware thread sends scaled cursor positions and clicks the wrong place.
- Widget: live data for Claude (Pro) and Codex (Plus). The bar colors changed at the D20 thresholds (95% red, 86% amber). A failed Codex start showed a gray bar and the status glyph. The tooltip showed the plan and the reset countdowns.
- Finding: the widget window is a layered window, and Windows sends clicks through pixels with zero alpha. `TaskbarWidgetWindow` uses a background with alpha 1, so that the full widget receives clicks.
- Finding: Lidget inherited a `PATH` without `node`, so the npm `codex.cmd` shim failed. D37 resolves the native `codex.exe` from the npm package.
- Flyout: a click opened it above the widget, and a second click or Esc closed it. The refresh button showed the progress ring. The settings button opened Settings.
- Context menu: Settings opened the settings window. Quit stopped Lidget and the Codex app-server.
- Settings: turning Codex off removed it from the widget at once, and `settings.json` changed. Start with Windows added and removed the `Run` value. The statusline toggle in a build without `lidget-statusline.exe` showed an error and did not change `~/.claude/settings.json`.
- Fallback: with `LIDGET_FORCE_FALLBACK=1`, the pill appeared in the bottom-right corner of the work area. A click opened the flyout above the pill.
- Open gates for T4.3:
  - Explorer restart with the M2 host.
  - 150% and 200% scale, left alignment, auto-hide, and a light taskbar.
  - The statusline toggle in an installed build.

### 2026-10-22 — T3.3 local cost estimates (revision after `d6b527d`)

- Source: the OpenUsage scanners `ClaudeLogUsageScanner.swift` and the Codex log scanner, and their pricing rules (MIT). `assets/pricing.json` comes from the OpenUsage LiteLLM snapshot (retrieved 2026-07-02) and the OpenUsage pricing supplement (2026-10-16).
- Command: `dotnet build Lidget.sln` gave 0 warnings, and `dotnet test` passed 155 tests.
- Scan time on this machine, with 218 MB of Claude Code logs:
  - Claude: 764 ms for the first scan and 93 ms for the next scan.
  - Codex: 93 ms for the first scan and 23 ms for the next scan.
- Flyout: the Debug build showed Claude at 28.28 USD today, 117.34 USD for 7 days, and 353.01 USD for 30 days. Codex showed 1.47 USD, 7.61 USD, and 22.69 USD. The tiles show the label "API-equivalent estimate from local session logs".
- Finding: GPT models have long-context rates above 272,000 prompt tokens. Above the threshold, the input rate of `gpt-6-sol` is two times higher and the output rate is 1.5 times higher.
- Quit stopped Lidget. The `codex` processes that continued to run belong to the Codex desktop app.

### 2026-10-22 — T3.4 threshold notifications (revision after `4be3218`)

- Command: `dotnet build Lidget.sln` gave 0 warnings, and `dotnet test` passed 165 tests.
- Library: `Microsoft.Toolkit.Uwp.Notifications` 7.1.3 in the unpackaged Debug build. The toast shows the name "Lidget" and a generic icon, because the app has no icon yet.
- Threshold: Codex was at 100% of the 5-hour limit. At start, Lidget showed "Codex: Session (5h) limit reached" with the reset countdown. `data/notifications.json` recorded the threshold.
- Restart: the next start did not show the toast again.
- Click: a click on the toast opened the flyout.
- Fallback: with `LIDGET_FORCE_FALLBACK=1`, Lidget showed the toast "Lidget could not join the taskbar" one time, and the pill. Quit from the pill menu stopped Lidget and its Codex app-server.
- Open gates: the reset notice in a real limit reset, and toasts from a Velopack install (T4.3).

### 2026-10-22 — T4.1 Velopack install, update, and uninstall (revision after `3022f22`)

- Tools: Velopack and `vpk` 1.2.161 (local tool in `dotnet-tools.json`), actionlint 1.7.7.
- Command: `./scripts/pack.ps1 -Version 0.1.0` made `Lidget-win-Setup.exe` (90 MB) and a full package (83 MB). The publish folder has `Lidget.exe` and `lidget-statusline.exe`.
- Finding: `Lidget-win-Setup.exe --silent` deleted the existing `%LOCALAPPDATA%\Lidget\data` folder. A backup restored the data. D40 moves user data to `%LOCALAPPDATA%\LidgetData`.
- Install: the silent install of 0.1.0 added a Start menu shortcut and no desktop shortcut. `LidgetData` stayed unchanged. At the first start, Lidget wrote the `Run` value for `%LOCALAPPDATA%\Lidget\current\Lidget.exe`.
- Toast: the installed app showed "Claude: Session (5h) at 86%" with the app ID `velopack.Lidget`.
- Update: with `LIDGET_UPDATE_FEED` set to the local release folder, 0.1.0 downloaded 0.1.1 in 7 seconds. The next start from the Start menu stub ran 0.1.1.
- Without the variable, the update check failed with HTTP 404, because the GitHub repository does not exist yet. Lidget logged a warning and continued.
- Uninstall: `Update.exe uninstall --silent` ran the uninstall hook in 283 ms. The `Run` value, the toast registration, the install folder, and the shortcut were removed. `LidgetData` stayed.
- Workflow: `actionlint` passed on `release.yml` and `ci.yml`. The workflow did not run, because no remote exists.
- Open gates for T4.3:
  - The statusline restore in the uninstall hook, with the feed on. This test changes `~/.claude/settings.json`.
  - An update from a published GitHub release.

### 2026-10-22 — T4.2 documentation (revision after `b25aafe`)

- Pages: `README.md`, `docs/qa-checklist.md`, and `THIRD-PARTY-NOTICES.md`. The screenshots in `docs/images/` show live data from the Debug build.
- Check: the `repo-docs` audit script found 0 errors and 0 warnings in the changed pages.
- Commands: `dotnet build Lidget.sln`, `dotnet test Lidget.sln`, and `./scripts/pack.ps1` ran during T4.1 and T4.2.

### 2026-10-22 — T4.3 release candidate QA (revisions `d618420` and `5f6b81c`)

- Environment: the same machine as T0.4 (2560 × 1440, 125% scale, centered taskbar, dark mode). `dotnet test` passed 165 tests.
- Builds: the shell checks used the Debug build of `d618420`. The installer checks used a local `0.1.0` package of `d618420` and a `0.1.1` package of `5f6b81c`.
- Install: Lidget started from the installer and embedded the widget within 1 second. The `Run` value and the Start menu shortcut were present, and there was no desktop shortcut. The tooltip showed the plan, the limits, and the reset countdowns.
- Finding: after an Explorer restart, the widget did not come back, and the log showed a WPF error at each timer tick. Windows destroyed the child window without a `Closed` event. `d618420` checks the native handle. Two restarts after the fix embedded the widget again within 2 seconds.
- Finding: at 200% scale, the widget covered app buttons, and the pill showed outside the screen. With left alignment, the widget covered the Widgets button. D43 (`d618420`) and the pill placement in `0bbb709` correct this. After the fix:
  - 100% and 150%: the widget stayed next to the tray.
  - 200%: the pill showed in the bottom-right corner of the screen, with the toast.
  - Back to 125%: the widget went back into the taskbar.
  - Left alignment: the widget stayed left of the Widgets button.
- Auto-hide: the widget hid and showed with the taskbar. The taskbar hides only when a window other than the taskbar has the focus.
- Light mode: the icons, the text, and the bars changed to the light taskbar colors, and stayed readable.
- Flyout: a click opened it above the widget, and Esc closed it. The refresh button showed the progress ring. The cost tiles showed the estimate label. The **24 h** and **7 d** tabs changed the chart range.
- Settings: Codex off removed Codex from the widget at once. **Start with Windows** removed and added the `Run` value. **Open data folder** opened `%LOCALAPPDATA%\LidgetData`. **Quit Lidget** stopped Lidget and its Codex app-server.
- Statusline feed: the toggle wrote `~/AppData/Local/Lidget/current/lidget-statusline.exe` as the `statusLine` command. The original settings had no `statusLine`. A simulated Claude Code call, with JSON sent to the command from Git Bash, changed the Claude value in the widget within 10 seconds. The interactive Claude Code TUI was not available to the test.
- Finding: with `LIDGET_FORCE_FALLBACK=1`, the toast showed, but the pill grew past the right edge of the screen when data arrived. WPF raises `SizeChanged` before it resizes the native window. `5f6b81c` places the pill after the resize, and the Debug build showed the full pill in the corner.
- Notifications: a real Claude session reset (96% to 4%) showed the reset notice. T3.4 and T4.1 record the threshold toasts.
- Update: with `LIDGET_UPDATE_FEED` set to the local release folder, `0.1.0` downloaded `0.1.1` in 7 seconds. After **Quit Lidget**, the Start menu shortcut started `0.1.1`.
- Uninstall: with the statusline feed on, `Update.exe --uninstall --silent` removed the install folder, the shortcut, the `Run` value, and the uninstall entry. `~/.claude/settings.json` was the same as the backup from before the test. `LidgetData` stayed.
- System settings: the scale, alignment, auto-hide, and color mode are back to their values from before the test.
- Not checked: a full-screen app, sleep and resume, and an accent color change.
- Open gates:
  - The one-week check.
  - An update from a published GitHub release.

### 2026-10-23 — Remaining display, T3 Code feed, and history (revisions `182cd7e` to `8ced0ab`)

- Report: the flyout showed Claude at 0% with "Reset time unknown" and "Anthropic is limiting usage requests". The chart had steep lines near 6 AM.
- Chart finding: the chart was correct. `history.db` had rows from 4:51 AM to 6:47 AM (QA) and from 10:57 PM, and the computer was off between them.
  The steep lines were limit resets. At 6:06 AM, the Claude session went from 96% to 4%, and Claude weekly from 65% to 0%.
  At 6:12 AM, the Codex session went from 100% to 0%.
  `14a022c` draws steps and dots, and `182cd7e` adds a "% left" or "% used" caption.
- Statusline finding: `claude-statusline.json` did not change during a long T3 Code session. T3 Code uses the Claude Agent SDK, which does not run the statusline command.
- T3 Code logs: each line is `[<ISO time>] NTIVE: <json>`, and the files rotate at about 10 MB to `.log.1`.
  A `rate_limit_event` has `rate_limit_info.unifiedWindows.five_hour` and `seven_day`, each with `utilization` (0 to 1) and `resetsAt` (Unix seconds). Older lines have one window, with `rateLimitType` and `utilization`.
- Endpoint finding: the usage endpoint answered HTTP 429 with a `Retry-After` of about 54 minutes.
- Live source check: a temporary .NET file-based app ran `ClaudeT3CodeSource` on the real logs. It read session 37% and weekly 3%. The first scan took 44 ms.
- Debug build, with `LIDGET_DATA_DIR` set to a copy of the data folder:
  - The widget showed 62% and 94% left. The flyout showed the Pro plan, "Updated just now", and "61% left".
  - The endpoint answered HTTP 429. Lidget logged the next request time, and showed the feed values without a warning.
  - **Show limits as** changed the widget, the flyout, and the chart caption at once.
  - Feed pushes wrote a history row every 10 to 40 seconds. `8ced0ab` keeps repeated values out of history for 10 minutes.
- Commands: `dotnet build Lidget.sln` gave 0 warnings, and `dotnet test Lidget.sln` passed 185 tests.
- The installed `0.1.0` was quit for the Debug build checks, and started again from the Start menu shortcut.
- Open gates:
  - A release that includes these changes, and the update from `0.1.0`.
  - The QA checklist rows for **Show limits as** and the T3 Code feed on an installed build.

### 2026-10-23 — Claude Code saved response (revision after `be34a99`)

- Question: how does T3 Code get its Claude limits, and can Lidget use the same source?
- T3 Code source (`pingdotgg/t3code`, `main`):
  - `apps/server/src/provider/Drivers/claudeUsage.ts` reads token counts from transcripts, for costs. It has no limits.
  - `ClaudeProvider.ts` starts the Claude Code CLI through the Agent SDK, with no prompt, and sends the `get_usage` control request (`usage_EXPERIMENTAL_MAY_CHANGE_DO_NOT_RELY_ON_THIS_API_YET`). `ClaudeDriver.ts` keeps the result for 5 minutes.
  - `claudeUsageLimits.ts` maps the `get_usage` response and the streamed `rate_limit_event`.
  - `claudeResetCredits.ts` requests `/api/oauth/usage?cedar_ember=1` directly.
- Claude Code 2.1.309 (strings in the installed `claude.exe`):
  - `get_usage` answers from the saved response if it is less than 60 seconds old. Otherwise it requests `GET /api/oauth/usage` with the same login.
  - A successful response is saved as `cachedUsageUtilization` (`fetchedAtMs`, `accountUuid`, `utilization`) in the global configuration, at most one time each minute. Claude Code uses the copy for up to 1 hour, and ignores it if `accountUuid` is not the signed-in account.
  - After HTTP 429 or 403, the CLI sends no request with the same token until the `Retry-After` time.
- This computer: `cachedUsageUtilization` was from 11:00 PM and 2.5 hours old at 1:30 AM, while T3 Code was running. The installed Lidget logged HTTP 429 at 12:01 AM and 1:31 AM.
  Finding: the CLI that T3 Code starts and Lidget use the same login.
  The requests of one client can make the endpoint refuse the others.
- Live check: a temporary .NET file-based app ran `ClaudeCodeUsageCache` on the real `~/.claude.json`. With the system clock, it gave no reading, because the copy was older than 1 hour. With a clock 1 minute after `fetchedAtMs`, it read session 0% and weekly 0% in 4 ms.
- Commands: `dotnet build Lidget.sln` gave 0 warnings, and `dotnet test Lidget.sln` passed 202 tests.

### 2026-10-23 — Installed local build and the saved wait (revisions `1f7441a` and after)

- Install: `./scripts/pack.ps1 -Version 0.1.1-local.1` with a temporary output folder, then `Lidget-win-Setup.exe --silent` over the installed `0.1.0`.
  The data folder was copied first. Settings and history stayed. Velopack orders `0.1.1-local.1` before `0.1.1`, so a published `0.1.1` updates this install.
- Run: the installed build, with `LIDGET_DEBUG_LOG=1`, from 1:48 AM to after 4:10 AM.
  - Lidget requested the endpoint at 1:48 AM, 2:31 AM, and 3:36 AM: one request at start, and one after each `Retry-After` time. Each answer was HTTP 429.
  - The 1:48 AM answer kept the earlier end time (2:31 AM). The 2:31 AM and 3:36 AM answers each started a new 1-hour wait.
  - `cachedUsageUtilization` stayed at 11:00 PM for the full run, so the Claude Code saved response was not checked live.
  - The Claude values came from the T3 Code feed.
- Finding: the request at 1:48 AM came from the restart, because the wait was only in memory. D49 saves it.
- Commands: `dotnet build Lidget.sln` gave 0 warnings, and `dotnet test Lidget.sln` passed 208 tests.
- Open gates: the Claude Code saved response on a live run, after the endpoint answers again.

### 2026-10-23 — Release 0.1.1 and the update from GitHub (revision `25fa0e7`)

- CI passed on `25fa0e7`. The tag `v0.1.1` started the **Release** workflow, which passed.
  The draft had the full package, a delta package from `0.1.0`, the installer, the portable zip, `RELEASES`, and `releases.win.json`.
- Draft check: `Lidget-0.1.1-full.nupkg` has `Lidget.exe` with the version `0.1.1+25fa0e7` and `lidget-statusline.exe`. The draft installer was not installed, because the update check below installs the same package.
- The release was published at 4:27 AM as the latest release.
- Update: the installed `0.1.1-local.2` started from the Start menu shortcut, and downloaded `0.1.1` from GitHub in 5 seconds.
  It logged "Update 0.1.1 is ready for the next start".
  The next start ran `0.1.1`, embedded the widget, and restored the saved Claude usage wait. The `Run` value points to `current\Lidget.exe`.
- This closes the open gate "An update from a published GitHub release".

### 2026-10-26 — Pace (D50 and D51, revision after `605ff4e`)

- Commands: `dotnet build Lidget.sln` gave 0 warnings, and `dotnet test Lidget.sln` passed 224 tests.
- Debug build with a copy of the data folder, at 100% scale with the dark taskbar:
  - The widget bars showed the pace marker. The markers went away at once when **Show pace in the taskbar** was turned off.
  - The flyout showed "13% in deficit" for a Claude session 8 minutes into its window, with no run-out time.
    It showed "26% in reserve" for the Claude weekly limit, "On pace" for the Codex session, and "9% in reserve" for the Codex weekly limit.
- Not checked live: the amber "Runs out in" text, and the markers on a light taskbar. Unit tests cover the run-out text.
- Open gates: the QA checklist rows for the pace in the next release candidate.

### 2026-10-26 — 0.2.0 release candidate QA (revisions `97ae0b0` and `6e1cd91`)

- Install: `./scripts/pack.ps1 -Version 0.2.0-local.1` with a temporary output folder, then `Lidget-win-Setup.exe --silent` over the installed `0.1.1`.
  The data folder was copied first. Settings and history stayed. The `Run` value and the Start menu shortcut stayed, and the desktop has no shortcut.
- Passed on `0.2.0-local.1`, at 100% scale:
  - Widget: the values and the pace markers showed within 10 seconds of the start from the Start menu. The menu, the tooltip, the light taskbar, and the pill with `LIDGET_FORCE_FALLBACK=1` were correct.
  - Flyout: open and close by click and Esc, refresh, 24 h and 7 d, cost tiles, and the pace rows. The amber "Runs out in" text showed live.
  - Settings: a provider off and on, **Show limits as** Used and back, **Show pace in the taskbar**, **Start with Windows**, and **Open data folder**.
  - T3 Code feed: the Claude values changed while this session sent messages, with "Updated just now".
- Findings, corrected in `0fa3112` and `6e1cd91`:
  - The tooltip wrapped the pace text inside a limit line.
  - Screen readers read the combo box items as record text, and the **Open data folder** button had no name.
- `0.2.0-local.2` showed the corrected tooltip and names. `dotnet build Lidget.sln` gave 0 warnings, and `dotnet test Lidget.sln` passed 226 tests.
- Not run, because this release does not change them: the Explorer restart, the display scales, the taskbar alignment, and auto-hide.
  Also not run: the statusline feed, the saved response, and the uninstall.
- Open gates: the notification checks and the one-week check, which need time. The update from the published GitHub release.

### 2026-10-26 — Release 0.2.0 and the update from GitHub (revision `7c70c63`)

- CI passed on `7c70c63`. The tag `v0.2.0` started the **Release** workflow, which passed.
  The draft had the full package, a delta package from `0.1.1`, the installer, the portable zip, `RELEASES`, and `releases.win.json`.
- Draft check: `Lidget-0.2.0-full.nupkg` has `Lidget.exe` with the version `0.2.0+7c70c63` and `lidget-statusline.exe`. The draft installer was not installed, because the update check below installs the same package.
- The maintainer published the release at 2:49 AM as the latest release.
- Update: the installed `0.2.0-local.2` started from the Start menu shortcut at 2:49 AM, and downloaded `0.2.0` from GitHub in 6 seconds.
  It logged "Update 0.2.0 is ready for the next start".
  The next start, at 2:54 AM, ran `0.2.0+7c70c63`, embedded the widget, and restored the saved Claude usage wait. The `Run` value points to `current\Lidget.exe`.
- Screenshots: `docs/images/widget.png` and `docs/images/flyout.png` come from the installed `0.2.0`, with the dark theme.
  The flyout shows a deficit with a run-out time, a reserve, and "On pace".
- Display scale: 125% (120 DPI). The two earlier entries of 2026-10-26 say 100%, but no check measured the scale. It was probably 125% also.
- This closes the open gate "The update from the published GitHub release".
- Open gates: the notification checks and the one-week check, which need time.

### 2026-10-28 — Idle CPU of the widget (D53, revision after `8090885`)

- Profile of the installed `0.2.0`, 12.5 hours after the start, with the flyout closed:
  - CPU: 1.5% of one core all the time. The UI thread used 781 ms in each minute, and 64% of it was kernel time.
  - Memory: 241 to 265 MB working set, and 234 MB private. The managed heap had 13 MB of live objects. The NVIDIA Direct3D driver and the Windows SDK projection were the largest modules.
  - Not causes: garbage collection, JIT compilation, exceptions, handles, and the thread pool.
- Causes, from a heap dump of the running process:
  - `CompositionTarget.Rendering` had a LiveCharts `CompositionTargetTicker` handler. LiveCharts 2.0.5 adds it when the chart loads and removes it when the chart unloads.
  - The WPF-UI 4.3.0 `ProgressRing` storyboard (`RepeatBehavior="Forever"`) was active. Its template starts it when the ring shows, and only pauses it when the ring hides.
- A/B check: Debug builds with a copy of the data folder. The UI thread time was measured for 60 seconds, after the flyout closed.

  | Build and steps | UI thread in 60 s | Process in 60 s |
  | --- | --- | --- |
  | `8090885`, flyout opened and closed | 844 ms | 1,562 ms |
  | `8090885`, flyout opened, refresh button, flyout closed | 1,125 ms | 1,641 ms |
  | Chart change only, refresh button | 1,188 ms | Not measured |
  | Both changes, refresh button | 16 ms | 297 ms |

- With both changes, the dump had no `Rendering` handler, and the only active clock was the root clock of the WPF time manager.
- The progress ring showed during the refresh. The chart drew correctly when the flyout opened again.
- Not a cause: `TaskbarButtonsProbe`. The same UI Automation queries from another process every 2 seconds did not change the UI thread time of Lidget.
- Commands: `dotnet build Lidget.sln` gave 0 warnings, and `dotnet test Lidget.sln` passed 226 tests.
- The installed `0.2.0` was quit for the Debug build checks, and started again from the Start menu shortcut.
- Open gates: the QA checklist row for idle CPU on the next release candidate.

### 2026-10-29 — 0.2.1 release candidate QA (revision `3b75b9d`)

- Install: `./scripts/pack.ps1 -Version 0.2.1-local.1` with a temporary output folder, then `Lidget-win-Setup.exe --silent` over the installed `0.2.0`.
  The data folder was copied first. The copy started from the Start menu shortcut ran `0.2.1-local.1+3b75b9d`, and embedded the widget.
- Passed on `0.2.1-local.1`, at 125% scale:
  - Flyout: open by a click and close by Esc, the chart in 24 h and 7 d, and the cost tiles.
  - The refresh button showed the progress ring, and the **Updated** time changed to "just now". The ring went away after the refresh.
  - Idle CPU: the flyout was opened, refreshed, and closed. After 1 minute, the process used 0.11 seconds of CPU time in 60 seconds. This passes the QA checklist row.
- `dotnet build Lidget.sln` gave 0 warnings, and `dotnet test Lidget.sln` passed 226 tests.
- Not run, because this release does not change them: the widget, settings, notification, and uninstall checks.
- This closes the open gate "the QA checklist row for idle CPU on the next release candidate".

### 2026-10-29 — Release 0.2.1 and the update from GitHub (revision `2694632`)

- CI passed on `2694632`. The tag `v0.2.1` started the **Release** workflow, which passed.
  The draft had the full package, a delta package from `0.2.0`, the installer, the portable zip, `RELEASES`, and `releases.win.json`.
- Draft check: `Lidget-0.2.1-full.nupkg` has `Lidget.exe` with the version `0.2.1+2694632` and `lidget-statusline.exe`.
- The agent published the release at 6:13 AM as the latest release, with permission from the maintainer.
- Update: the installed `0.2.1-local.1` started from the Start menu shortcut at 6:14 AM, and downloaded `0.2.1` from GitHub in 5 seconds.
  It logged "Update 0.2.1 is ready for the next start".
  The next start, at 6:14 AM, ran `0.2.1+2694632` and embedded the widget. The `Run` value points to `current\Lidget.exe`.
- Open gates: the notification checks and the one-week check, which need time.

### 2026-10-31 — Claude values after HTTP 429 (D54 and D55, revision after `8ab8d91`)

- Symptom: the flyout showed no session row, 85% weekly, "Updated 4 h ago", and the rate-limit warning. The T3 Code usage page showed 97% session and 84% weekly.
- History and log of the installed `0.2.1` (EDT):
  - 1:24 AM: the last T3 Code feed reading before the gap. 3:00 AM: that session window reset.
  - 2:56 AM to 5:11 AM: endpoint requests every 15 minutes passed. The 5:11 AM response had 3% session and 16% weekly, which are the T3 Code page values.
  - 5:26 AM: HTTP 429, with a wait to 6:14 AM. `_lastEndpoint` became a failure with no limits.
  - 5:56 AM: the saved response from 4:56 AM passed 1 hour. Only the feed reading from 1:24 AM stayed.
- Finding: Lidget had the same values as T3 Code, and removed them at the 429. T3 Code keeps its last values when a probe fails (`resolveUsageLimitsAfterProbe`, in the installed `server.asar`).
- The night before had the same pattern: requests every 15 minutes passed from 2:54 AM, and HTTP 429 came at 5:19 AM. T3 Code probes use the same login, so the exact share of Lidget in that limit is not known.
- Not found: which T3 Code probe gave the 3% value. `cachedUsageUtilization` stayed at 4:56 AM during probes at 5:14, 5:42, and 5:56 AM.
- A `rate_limit_event` can differ from the endpoint by 1 point: at 5:57 AM the event had 15% weekly, and the endpoint had 16% at 5:11 AM. The newest reading still wins.
- Measure after the release: the number of "Anthropic rate-limited the usage request" log lines each night, with the 30-minute interval. The log had 12 such lines from October 28 to October 31.

### 2026-10-31 — 0.2.2 release candidate QA (revision `f0e3adf`)

- Install: `./scripts/pack.ps1 -Version 0.2.2-local.1` with a temporary output folder, then `Lidget-win-Setup.exe --silent` over the installed `0.2.1`.
  The data folder was copied first. The copy started from the Start menu shortcut ran `0.2.2-local.1+f0e3adf`, embedded the widget, and showed Claude session and weekly rows. The `Run` value points to `current\Lidget.exe`.
- Rate-limit state, on the installed `0.2.2-local.1`, at 125% scale:
  - Setup: `LIDGET_DATA_DIR` pointed to a copy of the data folder, with a wait file 45 minutes in the future and the T3 Code feed off. `CLAUDE_CONFIG_DIR` pointed to a temporary folder with only the saved response and the account ID, and with no credentials.
  - A saved response with an age of 2 hours showed 99% session and 82% weekly, "Updated 2 h ago", and the rate-limit warning.
  - A saved response with an age of 20 minutes showed the same values, "Updated 20 min ago", and no warning.
  - Each start with the wait file sent no endpoint request. In the debug log run, the log had no "Requesting Claude usage from the endpoint" message.
  - The plan name and the cost tiles were not shown, because the temporary folder had no login and no session logs.
- `~/.claude/settings.json` did not change. The `codex app-server` of each test copy stopped with the copy. The installed copy was started again from the Start menu shortcut.
- `dotnet build Lidget.sln` gave 0 warnings, and `dotnet test Lidget.sln` passed 231 tests.
- Not run, because this release does not change them: the settings, notification, update, uninstall, display-scale, and idle CPU checks. A real HTTP 429 did not occur during the run, so `ClaudeProviderTests` covers the change from a good response to a 429.
- Open gates: the nightly count of 429 log lines after the release (D55).

### 2026-10-31 — Release 0.2.2 and the update from GitHub (revision `6f7bbd9`)

- CI passed on `6f7bbd9`. The tag `v0.2.2` started the **Release** workflow, which passed.
  The draft had the full package, a delta package from `0.2.1`, the installer, the portable zip, `RELEASES`, and `releases.win.json`.
- Draft check: `Lidget-0.2.2-full.nupkg` has the ID `Lidget`, `Lidget.exe` with the version `0.2.2+6f7bbd9`, and `lidget-statusline.exe`.
  The draft installer was not run. The QA ran on the local installer from `f0e3adf`, and the only later code change is the version number.
- The agent published the release at 11:35 PM EDT as the latest release, with permission from the maintainer.
- Update: the installed `0.2.2-local.1` started from the Start menu shortcut at 11:36 PM, and downloaded `0.2.2` from GitHub in 5 seconds.
  It logged "Update 0.2.2 is ready for the next start".
  The next start, at 11:36 PM, ran `0.2.2+6f7bbd9` and embedded the widget. The `Run` value points to `current\Lidget.exe`.
- Open gates: the nightly count of 429 log lines after the release (D55), and the notification and one-week checks from `0.2.1`.

### 2026-11-05 — Claude 429 lines and token refreshes after 0.2.2 (revision `6f7bbd9`)

- Source: the logs of the installed copy in `%LOCALAPPDATA%\LidgetData\logs`, from 2026-10-29 to 2026-11-04.
  The installed copy ran `0.2.1+2694632` until 11:36 PM on October 31, and `0.2.2+6f7bbd9` after that.
- Count: new "Anthropic rate-limited the usage request" lines, for each night in local time.
  Lines with "before the restart" are not counted, because they restore a saved wait and do not come from a new request.

  | Night | Version | New 429 lines | Times |
  | --- | --- | --- | --- |
  | October 29 to 30 | `0.2.1` | 5 | 11:15 PM to 5:19 AM |
  | October 30 to 31 | `0.2.1` | 5 | 12:11 AM to 6:16 AM |
  | October 31 to November 1 | `0.2.2` | 2 | 11:51 PM and 12:21 AM |
  | November 1 to 2 | `0.2.2` | 4 | 11:42 PM to 2:50 AM |
  | November 2 to 3 | `0.2.2` | 4 | 6:38 PM to 2:59 AM |
  | November 3 to 4 | `0.2.2` | 0 | — |
  | November 4 to 5 | `0.2.2` | 0 | — |

- After the first 429 of a night, the next requests came about 1 hour apart, and most of them also got HTTP 429.
- The first 429 on October 31 came 15 minutes after the update to `0.2.2`.
- Lidget did not run from 11:13 AM to 3:14 PM on November 3.
  It ran for the two nights with no 429 lines.
- The log does not show which requests passed, and T3 Code probes use the same login.
  Thus, the share of Lidget in each 429 is not known.
- Token refresh: Lidget refreshed the Claude access token 8 times in the 7 days.
  Two refreshes timed out, on November 1 and November 4. Each time, the next try 5 minutes later passed.
  This closes the open gate "the refresh request is not tested live" from the T0.2 entry.
  This entry does not check that the Claude Code login stayed valid.
- Open gates:
  - The nightly count of 429 lines (D55) continues. Two nights with no 429 lines do not yet prove that 30 minutes is enough.
  - The notification checks and the one-week check of the Claude Code login.

### 2026-11-10 — Banked reset sources (D57 to D66, no code change)

- Codex, CLI `0.163.0`: `codex app-server generate-json-schema` gives the reset fields and the method `account/rateLimitResetCredit/consume`.
  - `GetAccountRateLimitsResponse` has `rateLimitResetCredits`, with `availableCount` and `credits`.
  - The parameter `excludeResetCreditDetails` skips the detail lookup "for background usage polls". The response still has the count.
  - The consume results are `reset`, `nothingToReset`, `noCredit`, and `alreadyRedeemed`.
- Codex live read on 2026-11-05, through a temporary app-server that stopped after the read:
  - With details: 3 credits with the title "Full reset (Weekly + 5 hr)", the status `available`, and `grantedAt` and `expiresAt` times.
  - Each credit expires 30 days after its grant. The 3 expiry times agreed with the Codex usage page to the minute.
  - With `excludeResetCreditDetails`: `availableCount` 3, and `credits` `null`.
- Claude, from the T3 Code source (MIT, revision `e4d86abc`, `apps/server/src/provider/claudeResetCredits.ts`):
  - Read: `GET /api/oauth/usage?cedar_ember=1&skip_spend=1`, and the `cedar_ember` block of the response.
  - Redeem: `POST /api/organizations/{organization}/reset_rate_limits` with `program: cedar_ember`, `grant_id`, and `request_id`.
  - T3 Code reads the organization from `oauthAccount.organizationUuid` in `~/.claude.json`.
  - T3 Code sends a separate usage request for the resets. Lidget does not (D58).
- Other Claude sources have no reset data. The saved response has a `cedar_ember` key with the value `null`.
  The Claude Code program has no text for reset grants.
- The T3 Code limits page showed 4 Claude resets and 2 Codex resets on the maintainer's account on 2026-11-10.
- [reset-reaper](https://github.com/Stebulous/reset-reaper) redeemed a Codex reset 30 minutes before its expiry on 2026-10-29, with the same app-server methods.
- Not done: no request to the Claude usage endpoint, and no redemption. T5.1 gets the Claude fixture.
- The maintainer confirmed D59 and the reset dot default on 2026-11-10.
  The maintainer approved one live Codex redemption for T5.9, and no live Claude redemption.
- Open gates: none for the plan.

### 2026-11-10 — M5 implementation and live checks (commits after `3d0e4ea`, local only)

- Build and tests: `dotnet build Lidget.sln` gave 0 warnings. `dotnet test Lidget.sln` passed 366 tests.
- The checks used the Debug build with `LIDGET_DATA_DIR` set to a copy of the data folder, at 150% scale, with a dark taskbar.
- T5.1, Claude: the Debug build sent one usage request with `cedar_ember=1` and the `Lidget/0.2.2` user agent. The response was HTTP 200, and Lidget found no reset data.
  - The agent then sent one request with the T3 Code user agent `claude-cli/2.1.322 (external, cli)`, from a script that printed only the block structure.
  - The response had `eligible: true`, 4 grants with 5 resets, and `next_grant_id` on the grant that expires first.
  - Block fields: `eligible`, `ineligible_reason`, `at_limit`, `exhausted`, `grants`, `next_grant_id`, `weekly_resets_at`, `cooldown_until`, `event_props`, `paused_held`.
  - Grant fields: `id`, `label`, `resets_total`, `resets_left`, `starts_at`, `ends_at`, `clears`, `paused`, `usable_now`, `use_requires_limit`, `percent_used`, `blocking`, `arm`, `type`, `unavailable_reason`, `gives_back_weekly`.
  - Result: D67. After the change, the Debug build read the 5 resets with their labels, and showed **Use reset** only for the next grant.
  - Deviations: the fixture `usage-resets.json` stays synthetic, with the live field list. The count was not compared with the Claude usage page. The limit values were not compared with a response without the parameter.
- Live Codex redemption (approved for T5.9): at 6:31 PM, **Use reset** on "Full reset (Weekly + 5 hr)", with the weekly limit at 4% left.
  - The log says `Redemption of a codex reset: "Reset"`. The weekly limit went to 100% left, with a reset in 7 days. The count went from 2 to 1.
  - The history shows "Used in Lidget". `reset-redemptions.json` is empty after the result.
  - The real data folder has no record of this redemption, because the Debug build used a copy.
- Flyout: the **Resets** rows of the two providers, the list, the confirmation, the result message, and the history show as planned.
  - Deviation from T5.6: the confirmation is a panel in the flyout, not `RedeemDialog.xaml`. A separate window takes the focus, and the flyout closes when it loses the focus.
  - At 150% scale, an open **Resets** row made the flyout taller than the screen. The flyout now stops 12 px below the top of the work area, and the provider cards scroll. The confirmation and the open list scroll into view.
- Widget: the Bars style with the reset dot, and the Rings style, show as planned.
  A change of **Widget style** in Settings changed the widget width at once.
  - Idle CPU with the flyout closed: 16 ms in 20 seconds.
- Not done: 100% and 200% scale, a light taskbar, the expiry toasts, and the installed-build QA of T5.9.
  The first Claude expiry warning is due on November 16.
- Observation, not from this change: the installed `0.2.2` logged "Claude token refresh was rejected (HTTP 400 invalid_grant)" from 5:54 PM to 6:14 PM. The later requests passed with the token that Claude Code saved.
- Open gates: the checks in "Not done", and the maintainer's review of D67.

### 2026-11-14 — 0.3.0 release candidate QA (revisions `e0f15a8` and `f578934`)

- The maintainer accepted D67 on 2026-11-14.
  The maintainer also accepted a release without a live check of the expiry toasts.
- Environment: 2560 × 1440, 125% scale, centered taskbar, dark mode.
  `dotnet build Lidget.sln` gave 0 warnings, and `dotnet test Lidget.sln` passed 366 tests.
- Builds: local packages `0.3.0-rc.1` of `e0f15a8` and `0.3.0-rc.2` of `f578934`.
  A prerelease version lets the published `0.3.0` update these copies.
- Install: `Lidget-win-Setup.exe --silent` replaced the installed `0.2.2`, and kept the data folder.
  The Start menu shortcut started `0.3.0-rc.1`, and the widget joined the taskbar within 1 second.
  The `Run` value came back at the first start.
- Widget, Bars style: the Codex logo had the blue reset dot.
  The Claude logo had no dot, because no Claude reset data was read (see "Not done").
- Widget, Rings style: a change in Settings changed the widget at once.
  The rings stayed next to the tray at 100%, 125%, and 200% scale.
  The Bars style was not checked at 100% and 200% in this QA.
- Light taskbar: the bars, the rings, the pace ticks, and the dots changed to the light colors, and stayed readable.
  Light app mode: the flyout, the **Resets** list, and the confirmation stayed readable.
- Flyout, with the real data folder:
  - The Codex **Resets** row showed "2 available · next expires in 17d 14h", the 2 resets, and 2 "Received" history events.
  - **Use reset** opened the confirmation, and **Cancel** closed it.
    The log had no "Redemption of" message, and `reset-redemptions.json` did not exist.
  - The flyout stayed below the top of the screen at 200%, and the provider cards scrolled.
- Finding: the confirmation said "Used now: Session 77% left", which mixes used and left.
  `f578934` changes the label to "Now:".
- Finding: the flyout opened with the scroll position of the last open.
  `f578934` scrolls the provider cards to the top at each open.
  The check of `0.3.0-rc.2` showed the fix at 125% scale. It was not checked again at 200%.
- Update: with `LIDGET_UPDATE_FEED` set to the local release folder, `0.3.0-rc.1` downloaded the `0.3.0-rc.2` delta package in 8 seconds.
  After a restart from the Start menu shortcut, `0.3.0-rc.2` ran.
  The Claude `Retry-After` wait stayed in effect after each restart.
- Idle CPU with the flyout closed: 0.047 seconds in 60 seconds.
- Not done:
  - Claude banked resets on the installed build.
    The usage endpoint gave HTTP 429 at 2:27 AM and at 3:22 AM, and the next request is after 4:22 AM.
    The live read of 2026-11-10 used the same code in the Debug build.
  - The expiry toasts (T5.7). The first Claude warning is due on November 16.
  - The uninstall check. M5 did not change the uninstall code.
- System settings: the scale, and the taskbar and app color modes, are back to their values from before the test.
  The installed `0.3.0-rc.2` runs from the Start menu shortcut, with the widget style back to Bars.
- Open gates: the push of `main`, the tag `v0.3.0`, and the release, with the maintainer's permission.

### 2026-11-14 — Release 0.3.0 and the Claude 429 cause (revision `1db5c95`)

- The maintainer approved the release on 2026-11-14.
- CI passed on `1db5c95`. The tag `v0.3.0` started the **Release** workflow, which passed.
  The draft had the full package, a delta package from `0.2.2`, the installer, the portable zip, `RELEASES`, and `releases.win.json`.
- Draft check: `Lidget-0.3.0-full.nupkg` has the ID `Lidget`, `Lidget.exe` with the version `0.3.0+1db5c95`, and `lidget-statusline.exe`.
  The draft installer was not run. The QA ran on `0.3.0-rc.2`, and the later changes are the version number and the docs.
- The agent published the release at 4:40 AM EST as the latest release.
- Update: the installed `0.3.0-rc.2` started from the Start menu shortcut at 4:40 AM, and downloaded `0.3.0` from GitHub in 6 seconds.
  The next start ran `0.3.0+1db5c95`. The `Run` value points to `current\Lidget.exe`.
- Claude 429 cause, from the Lidget log and the T3 Code server traces (`~/.t3/userdata/logs/server.trace.ndjson*`):
  - T3 Code `0.1.8` reads the banked resets with `GET /api/oauth/usage?cedar_ember=1&skip_spend=1`.
    The traces show 200 at 2:14 AM, then 429 at 2:19, 2:24, and 2:34 AM. T3 Code does not wait for the `Retry-After` time.
  - The Lidget request at 2:27 AM got a wait until 3:19:42 AM, 1 hour after the first T3 Code 429.
    The Lidget request at 3:22 AM got a new wait of 1 hour, and the request at 4:26 AM got another.
  - Thus, the endpoint blocks the login for 1 hour, and requests during the block seem to start a new block.
  - T3 Code started 28 Claude queries from November 2 to 14, so Claude Code process starts are not the main load.
  - Not known: the number of Lidget requests that passed, because the log does not record them. The traces are sampled.
- T3 Code issues: #27772 (open) asks for a back-off on the Claude capability probes. #19807 (open) covers hub reads.
  PR #19474, which limited the reset reads to one in 10 minutes, was closed without a merge on 2026-11-12.
  No issue covers the reset read. The agent drafted one, and did not post it.
- Observation: during the block, the Claude card shows the rate-limit warning although the T3 Code feed is current.
  `Combine` keeps the status `Ok` only if all limits are current, and the feed has no Weekly (Fable) limit. This behavior is from before 0.3.0.
- Open gates:
  - The expiry toasts (T5.7). The first Claude warning is due on November 16.
  - Claude banked resets on the installed build, after the next Claude request that passes.
  - The T3 Code issue, if the maintainer posts it.

### 2026-11-15 — Claude resets on 0.3.0, the T3 Code issue, and the 0.3.0 screenshots (revision `94177a2`)

- Claude banked resets on the installed `0.3.0`: at 12:35 AM, the Claude card was current and the **Resets** row showed 5 resets.
  Only the next reset showed **Use reset**. No reset was used.
- T3 Code issue: a new search found no duplicate. `readClaudeResetCredits` on T3 Code `main` (`e2afd2546e`) still has no 429 branch.
  Open PR #33979 limits the reset read to one a minute, and does not read `Retry-After`.
  The agent posted the issue as pingdotgg/t3code#37053 with the maintainer's approval.
- Screenshots from the installed `0.3.0`, with the dark theme at 125% scale:
  - `docs/images/widget.png` (Bars, with the reset dots) and `docs/images/resets.png` (the Claude **Resets** row open).
  - `docs/images/flyout.png`, from the maintainer.
  - `docs/images/widget-rings.png` comes from the `0.3.0-rc.1` QA on 2026-11-14. The widget code did not change after `0.3.0-rc.1`.
- Correction to the 2026-11-14 reading of the 429 block, from `lidget-20261114.log`:
  - Each 1-hour wait ends exactly 1 hour after the first refused request: T3 Code at 2:19:43 AM, Lidget at 3:22:30 AM and 4:26:34 AM.
  - Requests inside a block did not move its end. The Lidget request at 2:27:51 AM and the T3 Code retries at 2:24 and 2:34 AM left the end at 3:19:42 AM.
  - Thus, a request inside a block does not start a new block. The first request after a block ends can start a new one.
    A quota that the earlier requests keep full is one possible cause. It is not proved.
  - The Lidget log has no 429 on November 14 before 2:27:51 AM. Lidget requests that passed before 2:19 AM are not known, because the log does not record them.
  - The Lidget request at 2:27:51 AM was the first start of `0.3.0-rc.1`. No wait was saved, so it requested at once. The later restarts obeyed the saved wait and sent no request.
- Open gates: the expiry toasts (T5.7). The first Claude warning is due on November 16.
