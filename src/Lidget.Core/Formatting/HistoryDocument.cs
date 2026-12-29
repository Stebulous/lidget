using System.Globalization;
using System.Text.Json;
using Lidget.Core.Models;
using Lidget.Core.Storage;

namespace Lidget.Core.Formatting;

/// <summary>
/// The usage history chart of the Linux popup, as JSON (Linux plan decision L22). The service makes the points, so
/// that the Plasma widget only draws them.
/// </summary>
/// <param name="ValueCaption">The meaning of the values: "% left" or "% used".</param>
public sealed record HistoryDocument(string ValueCaption, IReadOnlyList<HistorySeries> Series, IReadOnlyList<HistoryTick> Ticks)
{
    /// <summary>A longer pause between readings breaks the line, so that missing data is visible.</summary>
    public static readonly TimeSpan GapThreshold = TimeSpan.FromMinutes(45);

    /// <summary>Returns the time range for its name in <c>GetHistory</c>, or null for an unknown name.</summary>
    public static TimeSpan? Range(string name) => name switch
    {
        "day" => TimeSpan.FromHours(24),
        "week" => TimeSpan.FromDays(7),
        _ => null,
    };

    /// <summary>Builds the chart of the last <paramref name="range"/> for the enabled providers.</summary>
    /// <param name="points">The readings, in the order of their time.</param>
    /// <param name="zone">The time zone of the labels on the time axis.</param>
    public static HistoryDocument Build(
        IEnumerable<HistoryPoint> points,
        Func<string, string> providerName,
        LidgetSettings settings,
        DateTimeOffset now,
        TimeSpan range,
        TimeZoneInfo zone)
    {
        var start = now - range;
        var series = points
            .Where(p => settings.IsProviderEnabled(p.ProviderId) && p.ObservedAt >= start && p.ObservedAt <= now)
            .GroupBy(p => (p.ProviderId, p.LimitId))
            .OrderBy(g => g.Key.ProviderId, StringComparer.Ordinal)
            .ThenBy(g => g.First().Kind)
            .Select(g => new HistorySeries(
                g.Key.ProviderId,
                $"{providerName(g.Key.ProviderId)} {g.First().Label.ToLowerInvariant()}",
                g.First().Kind != LimitKind.Session,
                Lines(g, start, range, settings.UsageDisplay)))
            .ToArray();
        return new HistoryDocument(
            settings.UsageDisplay == UsageDisplay.Remaining ? "% left" : "% used",
            series,
            TimeTicks(start, now, range, zone));
    }

    public string ToJson() => JsonSerializer.Serialize(this, JsonSerializerOptions.Web);

    /// <summary>
    /// Makes one line for each period without a gap. A reading holds until the next one, so a change is a vertical
    /// step. A line has only the points where the value changes, which keeps a week of readings small.
    /// </summary>
    private static List<IReadOnlyList<double[]>> Lines(IEnumerable<HistoryPoint> points, DateTimeOffset start, TimeSpan range, UsageDisplay display)
    {
        var lines = new List<IReadOnlyList<double[]>>();
        List<double[]> line = [];
        DateTimeOffset? previous = null;
        double lastX = 0, lastY = 0;
        foreach (var point in points)
        {
            var x = Math.Round((point.ObservedAt - start) / range, 5);
            var y = Math.Round(UsageFormat.DisplayPercent(point.UsedPercent, display), 1);
            if (previous is { } p && point.ObservedAt - p > GapThreshold)
            {
                End();
                line = [];
            }

            if (line.Count == 0)
            {
                lines.Add(line);
                line.Add([x, y]);
            }
            else if (y != lastY)
            {
                line.Add([x, lastY]);
                line.Add([x, y]);
            }

            (lastX, lastY, previous) = (x, y, point.ObservedAt);
        }

        End();
        return lines;

        // The line holds its value until its last reading.
        void End()
        {
            if (line.Count > 0 && line[^1][0] < lastX)
            {
                line.Add([lastX, lastY]);
            }
        }
    }

    /// <summary>A label at each local midnight for a week, and at each sixth local hour for a day.</summary>
    private static List<HistoryTick> TimeTicks(DateTimeOffset start, DateTimeOffset now, TimeSpan range, TimeZoneInfo zone)
    {
        var isWeek = range > TimeSpan.FromDays(1);
        var ticks = new List<HistoryTick>();
        for (var local = TimeZoneInfo.ConvertTime(start, zone).Date; ; local = local.AddHours(isWeek ? 24 : 6))
        {
            // A change to daylight saving time can skip a local time.
            if (zone.IsInvalidTime(local))
            {
                continue;
            }

            var time = new DateTimeOffset(local, zone.GetUtcOffset(local));
            if (time > now)
            {
                return ticks;
            }

            if (time >= start)
            {
                ticks.Add(new HistoryTick(
                    Math.Round((time - start) / range, 5),
                    local.ToString(isWeek ? "ddd" : "h tt", CultureInfo.InvariantCulture)));
            }
        }
    }
}

/// <summary>One limit in the chart.</summary>
/// <param name="Dashed">False for the session limit, so that the lines of one provider look different.</param>
/// <param name="Lines">
/// The lines. Each point has the time from 0 to 1, and the percentage in the display mode. A line with one point is a
/// single reading between two gaps, which the chart shows as a dot.
/// </param>
public sealed record HistorySeries(string ProviderId, string Name, bool Dashed, IReadOnlyList<IReadOnlyList<double[]>> Lines);

/// <summary>One label of the time axis, at a time from 0 to 1.</summary>
public sealed record HistoryTick(double X, string Text);
