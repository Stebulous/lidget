using System.Text.Json;
using System.Text.Json.Serialization;
using Lidget.Core.Models;
using Lidget.Core.Resets;
using Lidget.Core.Storage;

namespace Lidget.Core.Formatting;

/// <summary>
/// The <c>Snapshot</c> JSON of the Linux service (Linux plan decisions L8 and L9). It has the display text of each
/// limit, so that the Plasma widget only shows the values. Build it again when a snapshot arrives, when the settings
/// change, and each minute, because the countdowns and the pace change with time.
/// </summary>
public sealed record SnapshotDocument(
    int SchemaVersion,
    UsageDisplay Display,
    WidgetStyle WidgetStyle,
    IReadOnlyList<ProviderEntry> Providers)
{
    public const int CurrentSchemaVersion = 1;

    /// <summary>The status message of a provider before its first snapshot.</summary>
    public const string LoadingMessage = "Loading…";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>Builds the document for the enabled providers, in the order of <paramref name="providers"/>.</summary>
    /// <param name="providers">The ID and the display name of each provider.</param>
    /// <param name="latest">The last snapshot of each provider. A provider without a snapshot shows as loading.</param>
    /// <param name="zone">The time zone of the expiry dates of banked resets.</param>
    /// <param name="extras">Returns the data of a provider ID that is not in its snapshot.</param>
    public static SnapshotDocument Build(
        IEnumerable<(string Id, string Name)> providers,
        IReadOnlyDictionary<string, ProviderSnapshot> latest,
        LidgetSettings settings,
        DateTimeOffset now,
        TimeZoneInfo zone,
        Func<string, ProviderExtras>? extras = null)
    {
        var entries = providers
            .Where(p => settings.IsProviderEnabled(p.Id))
            .Select(p => ProviderEntry.Create(p.Id, p.Name, latest.GetValueOrDefault(p.Id), settings, now, zone, extras?.Invoke(p.Id) ?? new ProviderExtras()))
            .ToArray();
        return new SnapshotDocument(CurrentSchemaVersion, settings.UsageDisplay, settings.WidgetStyle, entries);
    }

    public string ToJson() => JsonSerializer.Serialize(this, JsonOptions);
}

/// <summary>The data of one provider that is not in its <see cref="ProviderSnapshot"/>.</summary>
/// <param name="ResetActivity">
/// The progress of a redemption, or null when the caller cannot redeem the resets. Without it, no reset has
/// <see cref="ResetEntry.CanUse"/>.
/// </param>
/// <param name="Costs">The cost estimate, or null when there is none.</param>
/// <param name="ResetEvents">The newest reset events, the newest first.</param>
public sealed record ProviderExtras(ResetActivity? ResetActivity = null, CostSummary? Costs = null, IReadOnlyList<ResetEvent>? ResetEvents = null);

/// <summary>The mark for banked resets on the logo in the panel.</summary>
public enum ResetDot
{
    None,
    Available,

    /// <summary>A usable reset is in its last 24 hours.</summary>
    ExpiringSoon,
}

/// <summary>One provider in the <see cref="SnapshotDocument"/>.</summary>
/// <param name="HasProblem">Whether the popup shows <paramref name="StatusMessage"/> as a problem.</param>
/// <param name="Title">The name with the plan, for example "Claude Max" or "ChatGPT Plus".</param>
/// <param name="UpdatedText">For example "Updated 2 min ago", or empty when the provider has no limits.</param>
/// <param name="Widget">The limit that the Bars style shows, selected by the widget metric.</param>
/// <param name="Costs">The cost estimate, or null when there is none.</param>
/// <param name="Resets">The banked resets and their history, or null when there is nothing to show.</param>
/// <param name="Tooltip">The text of the panel tooltip, one line for each item.</param>
public sealed record ProviderEntry(
    string Id,
    string Name,
    ProviderStatus Status,
    string? StatusMessage,
    bool HasProblem,
    string? PlanName,
    string Title,
    DateTimeOffset? UpdatedAt,
    string UpdatedText,
    WidgetEntry Widget,
    RingEntry? SessionRing,
    RingEntry? WeeklyRing,
    IReadOnlyList<LimitEntry> Limits,
    CostsEntry? Costs,
    ResetsEntry? Resets,
    ResetDot ResetDot,
    string Tooltip)
{
    internal static ProviderEntry Create(string id, string name, ProviderSnapshot? snapshot, LidgetSettings settings, DateTimeOffset now, TimeZoneInfo zone, ProviderExtras extras)
    {
        var display = settings.UsageDisplay;
        var status = snapshot?.Status ?? ProviderStatus.Stale;
        var message = snapshot is null ? SnapshotDocument.LoadingMessage : snapshot.StatusMessage;
        var limits = snapshot?.Limits.Select(l => LimitEntry.Create(l, display, now)).ToArray() ?? [];
        var hasProblem = status is not ProviderStatus.Ok && message is not null;

        var selected = snapshot?.SelectLimit(settings.WidgetMetric);
        var widget = WidgetEntry.Create(selected, display, settings.ShowPaceInTaskbar, now);

        var title = UsageFormat.ProviderTitle(id, name, snapshot?.PlanName);
        var lines = new List<string> { title };
        foreach (var limit in limits)
        {
            lines.Add($"{limit.Label}: {limit.Text} · {limit.ResetText}");
            if (limit.Pace is { } pace)
            {
                lines.Add($"    {pace.Text}");
            }
        }

        if (hasProblem)
        {
            lines.Add(message!);
        }

        var resets = ResetsEntry.Create(snapshot, display, now, zone, extras);
        var dot = !settings.ShowResetsInTaskbar || resets is not { AvailableCount: > 0 } ? ResetDot.None
            : resets.ExpiringSoon ? ResetDot.ExpiringSoon
            : ResetDot.Available;

        return new ProviderEntry(
            id,
            name,
            status,
            message,
            hasProblem,
            snapshot?.PlanName,
            title,
            snapshot?.UpdatedAt,
            snapshot is not null && limits.Length > 0 ? $"Updated {UsageFormat.Ago(snapshot.UpdatedAt, now)}" : string.Empty,
            widget,
            RingEntry.Create(snapshot?.Limits.FirstOrDefault(l => l.Kind == LimitKind.Session), display),
            RingEntry.Create(snapshot?.Limits.FirstOrDefault(l => l.Kind == LimitKind.Weekly), display),
            limits,
            CostsEntry.Create(extras.Costs),
            resets,
            dot,
            string.Join('\n', lines));
    }
}

/// <summary>The Bars style of one provider. <paramref name="Percent"/> is in the display mode, from 0 to 100.</summary>
/// <param name="HasLimit">False when the provider has no limit to show. The widget then shows "–".</param>
/// <param name="PacePercent">The even-pace marker in the display mode, or null when the widget shows no marker.</param>
public sealed record WidgetEntry(bool HasLimit, double Percent, string Text, UsageSeverity Severity, double? PacePercent)
{
    internal static WidgetEntry Create(LimitWindow? limit, UsageDisplay display, bool showPace, DateTimeOffset now)
    {
        if (limit is null)
        {
            return new WidgetEntry(false, 0, "–", UsageSeverity.Normal, null);
        }

        var percent = UsageFormat.DisplayPercent(limit.UsedPercent, display);
        var pace = showPace ? UsagePace.Calculate(limit, now) : null;
        return new WidgetEntry(
            true,
            percent,
            UsageFormat.Percent(percent),
            UsageFormat.Severity(limit.UsedPercent),
            pace is null ? null : UsageFormat.DisplayPercent(pace.ExpectedPercent, display));
    }
}

/// <summary>One ring of the Rings style (plan decision D66). <paramref name="Percent"/> is in the display mode.</summary>
public sealed record RingEntry(double Percent, UsageSeverity Severity)
{
    internal static RingEntry? Create(LimitWindow? limit, UsageDisplay display) => limit is null
        ? null
        : new RingEntry(UsageFormat.DisplayPercent(limit.UsedPercent, display), UsageFormat.Severity(limit.UsedPercent));
}

/// <summary>One limit row of the popup.</summary>
/// <param name="UsedPercent">The used share, from 0 to 100, for each display mode.</param>
/// <param name="Percent">The bar length in the display mode, from 0 to 100.</param>
/// <param name="Text">For example "88% left" or "12% used".</param>
/// <param name="Pace">The pace, or null when the window length or the reset time is not known.</param>
public sealed record LimitEntry(
    string Id,
    LimitKind Kind,
    string Label,
    double UsedPercent,
    double Percent,
    string Text,
    UsageSeverity Severity,
    DateTimeOffset? ResetsAt,
    string ResetText,
    PaceEntry? Pace)
{
    internal static LimitEntry Create(LimitWindow window, UsageDisplay display, DateTimeOffset now)
    {
        var used = Math.Clamp(window.UsedPercent, 0, 100);
        var pace = UsagePace.Calculate(window, now);

        // Claude reports no reset time for a window that no request has started yet.
        var resetText = window.ResetsAt is null && window.UsedPercent <= 0 ? "Not started" : UsageFormat.ResetText(window.ResetsAt, now);

        return new LimitEntry(
            window.Id,
            window.Kind,
            window.Label,
            used,
            UsageFormat.DisplayPercent(used, display),
            UsageFormat.LimitText(used, display),
            UsageFormat.Severity(used),
            window.ResetsAt,
            resetText,
            pace is null ? null : PaceEntry.Create(pace, display, now));
    }
}

/// <summary>The cost estimate of one provider, for example "$1.25" for each period.</summary>
public sealed record CostsEntry(string Today, string Last7Days, string Last30Days, string Note)
{
    internal static CostsEntry? Create(CostSummary? costs) => costs is null
        ? null
        : new CostsEntry(UsageFormat.Usd(costs.Today), UsageFormat.Usd(costs.Last7Days), UsageFormat.Usd(costs.Last30Days), UsageFormat.CostNote(costs));
}

/// <summary>The banked resets of one provider, their history, and the progress of a redemption.</summary>
/// <param name="AvailableCount">The number of resets that the account can use now.</param>
/// <param name="Text">For example "2 available · next expires in 17d 14h".</param>
/// <param name="ExpiringSoon">Whether a usable reset is in its last 24 hours.</param>
/// <param name="Items">The resets, the next to expire first. Empty when the provider gave only the count.</param>
/// <param name="UsageText">The session and weekly limits for the confirmation, for example "Session 40% left · Weekly 70% left".</param>
/// <param name="IsRedeeming">Whether a redemption runs now.</param>
/// <param name="Message">The result of the last redemption, or null.</param>
/// <param name="History">The newest reset events, the newest first.</param>
public sealed record ResetsEntry(
    int AvailableCount,
    string Text,
    bool ExpiringSoon,
    IReadOnlyList<ResetEntry> Items,
    string UsageText,
    bool IsRedeeming,
    string? Message,
    IReadOnlyList<ResetEventEntry> History)
{
    /// <summary>The history list has this number of events at most, as on Windows.</summary>
    public const int HistoryLength = 8;

    /// <summary>Returns null when there is no reset, no redemption, no result, and no history to show.</summary>
    internal static ResetsEntry? Create(ProviderSnapshot? snapshot, UsageDisplay display, DateTimeOffset now, TimeZoneInfo zone, ProviderExtras extras)
    {
        var activity = extras.ResetActivity;
        var history = (extras.ResetEvents ?? []).Take(HistoryLength).Select(e => ResetEventEntry.Create(e, zone)).ToArray();
        var isRedeeming = activity?.IsRunning == true;

        // The last reset can be gone after its use, and the popup must still show the result.
        var hasActivity = isRedeeming || activity?.Message is not null || history.Length > 0;
        if (snapshot?.Resets is null && !hasActivity)
        {
            return null;
        }

        var summary = snapshot?.Resets ?? new ResetSummary(0, [], now);

        // A reset can expire between two refreshes, so the count follows the list, as in the Windows flyout.
        var current = (summary.Resets ?? [])
            .Where(r => r.Count > 0 && (r.ExpiresAt is not { } expires || expires > now))
            .OrderBy(r => r.ExpiresAt ?? DateTimeOffset.MaxValue)
            .ToArray();
        var available = summary.Resets is null
            ? summary.AvailableCount
            : Math.Min(summary.AvailableCount, current.Where(r => r.IsUsable).Sum(r => r.Count));
        if (available <= 0 && current.Length == 0 && !hasActivity)
        {
            return null;
        }

        var items = current.Select(r => ResetEntry.Create(r, now, zone, canRedeem: activity is { IsRunning: false })).ToArray();
        return new ResetsEntry(
            available,
            ResetFormat.SummaryText(summary with { AvailableCount = available }, now),
            items.Any(i => i.ExpiringSoon),
            items,
            ResetFormat.UsageText(snapshot?.Limits ?? [], display),
            isRedeeming,
            activity?.Message,
            history);
    }
}

/// <summary>One banked reset, for example "Limit reset × 2" and "Expires Nov 30, 2:08 PM".</summary>
/// <param name="Id">The value for the redemption. Do not log it.</param>
/// <param name="CanUse">Whether the popup shows the **Use reset** button.</param>
/// <param name="Question">The title of the confirmation, for example "Use Limit reset now?".</param>
public sealed record ResetEntry(string Id, string Title, string ExpiryText, bool ExpiringSoon, bool CanUse, string Question)
{
    internal static ResetEntry Create(BankedReset reset, DateTimeOffset now, TimeZoneInfo zone, bool canRedeem)
    {
        var title = ResetFormat.Title(reset.Title);
        var expiry = ResetFormat.ExpiryText(reset.ExpiresAt, now, zone);
        return new ResetEntry(
            reset.Id,
            reset.Count > 1 ? $"{title} × {reset.Count}" : title,
            reset.IsUsable ? expiry : $"Not usable now · {expiry}",
            reset.IsUsable && reset.ExpiresAt is { } expires && expires - now <= ResetFormat.ExpiringSoon,
            canRedeem && reset.CanUseAt(now),
            $"Use {title} now?");
    }
}

/// <summary>One line of the reset history, for example "Nov 6, 5:51 PM", "Expired", and "Limit reset".</summary>
public sealed record ResetEventEntry(string TimeText, string Text, string Title)
{
    internal static ResetEventEntry Create(ResetEvent item, TimeZoneInfo zone) =>
        new(ResetFormat.DateText(item.OccurredAt, zone), ResetFormat.EventText(item.Kind), ResetFormat.Title(item.Title));
}

/// <summary>The pace of one limit.</summary>
/// <param name="Percent">The even-pace marker on the bar, in the display mode, from 0 to 100.</param>
/// <param name="Text">For example "On pace" or "12% in deficit · Runs out in 1h 40m".</param>
/// <param name="RunsOutBeforeReset">Whether the limit runs out before it resets, at the average rate so far.</param>
public sealed record PaceEntry(PaceStatus Status, double Percent, string Text, bool RunsOutBeforeReset)
{
    internal static PaceEntry Create(UsagePace pace, UsageDisplay display, DateTimeOffset now) =>
        new(pace.Status, UsageFormat.DisplayPercent(pace.ExpectedPercent, display), UsageFormat.PaceText(pace, now), pace.RunsOutAt is not null);
}
