using System.Text.Json;
using Lidget.Core.Formatting;
using Lidget.Core.Models;
using Lidget.Core.Storage;

namespace Lidget.Tests.Core;

public class HistoryDocumentTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 29, 15, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Day = TimeSpan.FromHours(24);

    private static HistoryPoint Point(double hoursAgo, double used, string provider = ProviderIds.Claude, LimitKind kind = LimitKind.Session) =>
        new(provider, $"{provider}.{kind}", kind, kind == LimitKind.Session ? "Session (5h)" : "Weekly", used, null, Now - TimeSpan.FromHours(hoursAgo));

    private static HistoryDocument Build(IEnumerable<HistoryPoint> points, LidgetSettings? settings = null, TimeSpan? range = null, TimeZoneInfo? zone = null) =>
        HistoryDocument.Build(points, id => id == ProviderIds.Claude ? "Claude" : "Codex", settings ?? new LidgetSettings(), Now, range ?? Day, zone ?? TimeZoneInfo.Utc);

    private static string Text(HistorySeries series) =>
        string.Join(" | ", series.Lines.Select(line => string.Join(" ", line.Select(p => FormattableString.Invariant($"{p[0]},{p[1]}")))));

    [Fact]
    public void DrawsAChangeAsAStepAndLeavesOutEqualReadings()
    {
        var document = Build([Point(12, 10), Point(11.75, 10), Point(11.5, 10), Point(11.4, 40), Point(11.04, 40)]);

        Assert.Equal("0.5,90 0.525,90 0.525,60 0.54,60", Text(Assert.Single(document.Series)));
        Assert.Equal("% left", document.ValueCaption);
    }

    [Fact]
    public void BreaksTheLineAfterAGapAndKeepsASingleReading()
    {
        var document = Build(
            [Point(12, 10), Point(11.4, 20), Point(6, 30), Point(3, 30), Point(2.4, 30)],
            new LidgetSettings { UsageDisplay = UsageDisplay.Used });

        Assert.Equal("0.5,10 0.525,10 0.525,20 | 0.75,30 | 0.875,30 0.9,30", Text(Assert.Single(document.Series)));
        Assert.Equal("% used", document.ValueCaption);
    }

    [Fact]
    public void AGapStartsAfter45Minutes()
    {
        Assert.Single(Build([Point(1.75, 10), Point(1, 10)]).Series[0].Lines);
        Assert.Equal(2, Build([Point(1.76, 10), Point(1, 10)]).Series[0].Lines.Count);
    }

    [Fact]
    public void ShowsTheEnabledProvidersWithTheSessionFirst()
    {
        HistoryPoint[] points =
        [
            Point(3, 1, ProviderIds.Codex, LimitKind.Weekly), Point(3, 1, ProviderIds.Codex),
            Point(3, 1, ProviderIds.Claude, LimitKind.Weekly), Point(3, 1),
        ];

        Assert.Equal(
            ["Claude session (5h)|False", "Claude weekly|True", "Codex session (5h)|False", "Codex weekly|True"],
            Build(points).Series.Select(s => $"{s.Name}|{s.Dashed}"));
        Assert.All(Build(points, new LidgetSettings { CodexEnabled = false }).Series, s => Assert.Equal(ProviderIds.Claude, s.ProviderId));
    }

    [Fact]
    public void LabelsTheTimeAxisInTheLocalZone()
    {
        // 15:00 UTC is 10 AM in New York.
        var zone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");

        Assert.Equal(["12 PM", "6 PM", "12 AM", "6 AM"], Build([], zone: zone).Ticks.Select(t => t.Text));
        Assert.Equal(["Wed", "Thu", "Fri", "Sat", "Sun", "Mon", "Tue"], Build([], range: TimeSpan.FromDays(7), zone: zone).Ticks.Select(t => t.Text));
        Assert.Equal(2 / 24.0, Build([], zone: zone).Ticks[0].X, 5);
    }

    [Fact]
    public void AWeekOfReadingsStaysSmall()
    {
        // One reading each 5 minutes with a slow change, for 4 limits.
        var points = Enumerable.Range(0, 2016).Reverse().SelectMany(i => new[]
        {
            Point(i / 12.0, i % 60), Point(i / 12.0, i / 21, kind: LimitKind.Weekly),
            Point(i / 12.0, i % 60, ProviderIds.Codex), Point(i / 12.0, i / 21, ProviderIds.Codex, LimitKind.Weekly),
        });

        var json = Build(points, range: TimeSpan.FromDays(7)).ToJson();

        Assert.InRange(json.Length, 1000, 200_000);
        Assert.Equal(4, JsonDocument.Parse(json).RootElement.GetProperty("series").GetArrayLength());
    }

    [Fact]
    public void KnowsTheRangeNames()
    {
        Assert.Equal(Day, HistoryDocument.Range("day"));
        Assert.Equal(TimeSpan.FromDays(7), HistoryDocument.Range("week"));
        Assert.Null(HistoryDocument.Range("month"));
    }
}
