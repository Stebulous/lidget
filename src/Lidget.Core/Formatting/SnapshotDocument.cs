using System.Text.Json;
using System.Text.Json.Serialization;
using Lidget.Core.Models;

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
    public static SnapshotDocument Build(
        IEnumerable<(string Id, string Name)> providers,
        IReadOnlyDictionary<string, ProviderSnapshot> latest,
        LidgetSettings settings,
        DateTimeOffset now,
        TimeZoneInfo zone)
    {
        var entries = providers
            .Where(p => settings.IsProviderEnabled(p.Id))
            .Select(p => ProviderEntry.Create(p.Id, p.Name, latest.GetValueOrDefault(p.Id), settings, now, zone))
            .ToArray();
        return new SnapshotDocument(CurrentSchemaVersion, settings.UsageDisplay, settings.WidgetStyle, entries);
    }

    public string ToJson() => JsonSerializer.Serialize(this, JsonOptions);
}

/// <summary>One provider in the <see cref="SnapshotDocument"/>.</summary>
/// <param name="HasProblem">Whether the popup shows <paramref name="StatusMessage"/> as a problem.</param>
/// <param name="UpdatedText">For example "Updated 2 min ago", or empty when the provider has no limits.</param>
/// <param name="Widget">The limit that the Bars style shows, selected by the widget metric.</param>
/// <param name="Resets">The banked resets, or null when the account has none.</param>
/// <param name="Tooltip">The text of the panel tooltip, one line for each item.</param>
public sealed record ProviderEntry(
    string Id,
    string Name,
    ProviderStatus Status,
    string? StatusMessage,
    bool HasProblem,
    string? PlanName,
    DateTimeOffset? UpdatedAt,
    string UpdatedText,
    WidgetEntry Widget,
    RingEntry? SessionRing,
    RingEntry? WeeklyRing,
    IReadOnlyList<LimitEntry> Limits,
    ResetsEntry? Resets,
    string Tooltip)
{
    internal static ProviderEntry Create(string id, string name, ProviderSnapshot? snapshot, LidgetSettings settings, DateTimeOffset now, TimeZoneInfo zone)
    {
        var display = settings.UsageDisplay;
        var status = snapshot?.Status ?? ProviderStatus.Stale;
        var message = snapshot is null ? SnapshotDocument.LoadingMessage : snapshot.StatusMessage;
        var limits = snapshot?.Limits.Select(l => LimitEntry.Create(l, display, now)).ToArray() ?? [];
        var hasProblem = status is not ProviderStatus.Ok && message is not null;

        var selected = snapshot?.SelectLimit(settings.WidgetMetric);
        var widget = WidgetEntry.Create(selected, display, settings.ShowPaceInTaskbar, now);

        var lines = new List<string> { snapshot?.PlanName is { } plan ? $"{name} {plan}" : name };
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

        return new ProviderEntry(
            id,
            name,
            status,
            message,
            hasProblem,
            snapshot?.PlanName,
            snapshot?.UpdatedAt,
            snapshot is not null && limits.Length > 0 ? $"Updated {UsageFormat.Ago(snapshot.UpdatedAt, now)}" : string.Empty,
            widget,
            RingEntry.Create(snapshot?.Limits.FirstOrDefault(l => l.Kind == LimitKind.Session), display),
            RingEntry.Create(snapshot?.Limits.FirstOrDefault(l => l.Kind == LimitKind.Weekly), display),
            limits,
            ResetsEntry.Create(snapshot?.Resets, now, zone),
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

/// <summary>The banked resets of one provider. The Linux version shows them, but it cannot redeem them.</summary>
/// <param name="Text">For example "2 available · next expires in 17d 14h".</param>
/// <param name="ExpiringSoon">Whether a usable reset is in its last 24 hours.</param>
/// <param name="Items">The resets, the next to expire first. Empty when the provider gave only the count.</param>
public sealed record ResetsEntry(string Text, bool ExpiringSoon, IReadOnlyList<ResetEntry> Items)
{
    /// <summary>Returns null when there is no reset to show.</summary>
    internal static ResetsEntry? Create(ResetSummary? summary, DateTimeOffset now, TimeZoneInfo zone)
    {
        if (summary is null)
        {
            return null;
        }

        // A reset can expire between two refreshes, so the count follows the list, as in the Windows flyout.
        var current = (summary.Resets ?? [])
            .Where(r => r.Count > 0 && (r.ExpiresAt is not { } expires || expires > now))
            .OrderBy(r => r.ExpiresAt ?? DateTimeOffset.MaxValue)
            .ToArray();
        var available = summary.Resets is null
            ? summary.AvailableCount
            : Math.Min(summary.AvailableCount, current.Where(r => r.IsUsable).Sum(r => r.Count));
        if (available <= 0 && current.Length == 0)
        {
            return null;
        }

        var items = current.Select(r => ResetEntry.Create(r, now, zone)).ToArray();
        return new ResetsEntry(ResetFormat.SummaryText(summary with { AvailableCount = available }, now), items.Any(i => i.ExpiringSoon), items);
    }
}

/// <summary>One banked reset, for example "Limit reset × 2" and "Expires Nov 30, 2:08 PM".</summary>
public sealed record ResetEntry(string Title, string ExpiryText, bool ExpiringSoon)
{
    internal static ResetEntry Create(BankedReset reset, DateTimeOffset now, TimeZoneInfo zone)
    {
        var title = ResetFormat.Title(reset.Title);
        var expiry = ResetFormat.ExpiryText(reset.ExpiresAt, now, zone);
        return new ResetEntry(
            reset.Count > 1 ? $"{title} × {reset.Count}" : title,
            reset.IsUsable ? expiry : $"Not usable now · {expiry}",
            reset.IsUsable && reset.ExpiresAt is { } expires && expires - now <= ResetFormat.ExpiringSoon);
    }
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
