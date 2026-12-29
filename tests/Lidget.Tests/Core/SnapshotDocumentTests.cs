using System.Text.Json;
using Lidget.Core.Formatting;
using Lidget.Core.Models;
using Lidget.Core.Resets;
using Lidget.Core.Storage;

namespace Lidget.Tests.Core;

public class SnapshotDocumentTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 26, 12, 0, 0, TimeSpan.Zero);

    private static readonly (string, string)[] Providers = [(ProviderIds.Claude, "Claude"), (ProviderIds.Codex, "Codex")];

    /// <summary>A 5-hour session with 2 hours passed: an even pace is 40% used.</summary>
    private static LimitWindow Session(double used) =>
        new("claude.session", LimitKind.Session, "Session (5h)", used, Now + TimeSpan.FromHours(3), "endpoint", Now)
        {
            Duration = LimitWindow.SessionDuration,
        };

    private static LimitWindow Weekly(double used) =>
        new("claude.weekly", LimitKind.Weekly, "Weekly", used, Now + TimeSpan.FromDays(2), "endpoint", Now);

    private static ProviderSnapshot Claude(params LimitWindow[] limits) =>
        new(ProviderIds.Claude, ProviderStatus.Ok, limits, null, Now - TimeSpan.FromMinutes(2)) { PlanName = "Max" };

    private static JsonElement Build(LidgetSettings settings, params ProviderSnapshot[] snapshots)
    {
        var json = SnapshotDocument.Build(Providers, snapshots.ToDictionary(s => s.ProviderId), settings, Now, TimeZoneInfo.Utc).ToJson();
        return JsonDocument.Parse(json).RootElement;
    }

    [Fact]
    public void HasTheSchemaVersionAndTheProvidersInOrder()
    {
        var root = Build(new LidgetSettings(), Claude(Session(30)));

        Assert.Equal(1, root.GetProperty("schemaVersion").GetInt32());
        Assert.Equal("remaining", root.GetProperty("display").GetString());
        Assert.Equal("bars", root.GetProperty("widgetStyle").GetString());
        Assert.Equal(["claude", "codex"], root.GetProperty("providers").EnumerateArray().Select(p => p.GetProperty("id").GetString()));
    }

    [Theory]
    [InlineData(ProviderIds.Claude, "Claude", "Max", "Claude Max")]
    [InlineData(ProviderIds.Codex, "Codex", "Plus", "ChatGPT Plus")]
    [InlineData(ProviderIds.Codex, "Codex", null, "Codex")]
    public void NamesThePlanOfTheProvider(string id, string name, string? plan, string title)
    {
        var snapshot = new ProviderSnapshot(id, ProviderStatus.Ok, [Session(30)], null, Now) { PlanName = plan };

        var entry = Build(new LidgetSettings(), snapshot).GetProperty("providers").EnumerateArray().Single(p => p.GetProperty("id").GetString() == id);

        Assert.Equal(title, entry.GetProperty("title").GetString());
        Assert.StartsWith(title + "\n", entry.GetProperty("tooltip").GetString());
        Assert.Equal(name, entry.GetProperty("name").GetString());
    }

    [Fact]
    public void LeavesOutDisabledProviders()
    {
        var root = Build(new LidgetSettings { CodexEnabled = false }, Claude(Session(30)));

        Assert.Equal(["claude"], root.GetProperty("providers").EnumerateArray().Select(p => p.GetProperty("id").GetString()));
    }

    [Fact]
    public void ShowsAProviderWithoutASnapshotAsLoading()
    {
        var codex = Build(new LidgetSettings(), Claude(Session(30))).GetProperty("providers")[1];

        Assert.Equal("stale", codex.GetProperty("status").GetString());
        Assert.Equal(SnapshotDocument.LoadingMessage, codex.GetProperty("statusMessage").GetString());
        Assert.True(codex.GetProperty("hasProblem").GetBoolean());
        Assert.False(codex.GetProperty("widget").GetProperty("hasLimit").GetBoolean());
        Assert.Equal("–", codex.GetProperty("widget").GetProperty("text").GetString());
        Assert.Equal(0, codex.GetProperty("limits").GetArrayLength());
        Assert.Equal(string.Empty, codex.GetProperty("updatedText").GetString());
    }

    [Theory]
    [InlineData(UsageDisplay.Remaining, 70, "70% left", 60)]
    [InlineData(UsageDisplay.Used, 30, "30% used", 40)]
    public void UsesTheDisplayMode(UsageDisplay display, double percent, string text, double pacePercent)
    {
        var limit = Build(new LidgetSettings { UsageDisplay = display }, Claude(Session(30))).GetProperty("providers")[0].GetProperty("limits")[0];

        Assert.Equal(30, limit.GetProperty("usedPercent").GetDouble());
        Assert.Equal(percent, limit.GetProperty("percent").GetDouble());
        Assert.Equal(text, limit.GetProperty("text").GetString());
        Assert.Equal(pacePercent, limit.GetProperty("pace").GetProperty("percent").GetDouble(), 6);
    }

    [Fact]
    public void HasTheResetAndThePaceTexts()
    {
        var claude = Build(new LidgetSettings(), Claude(Session(60), Weekly(10))).GetProperty("providers")[0];
        var session = claude.GetProperty("limits")[0];
        var weekly = claude.GetProperty("limits")[1];

        Assert.Equal("session", session.GetProperty("kind").GetString());
        Assert.Equal("Resets in 3h 0m", session.GetProperty("resetText").GetString());
        Assert.Equal("deficit", session.GetProperty("pace").GetProperty("status").GetString());
        Assert.Equal("20% in deficit · Runs out in 1h 20m", session.GetProperty("pace").GetProperty("text").GetString());
        Assert.True(session.GetProperty("pace").GetProperty("runsOutBeforeReset").GetBoolean());

        // The weekly window has no length, so it has no pace.
        Assert.Equal(JsonValueKind.Null, weekly.GetProperty("pace").ValueKind);
        Assert.Equal("Updated 2 min ago", claude.GetProperty("updatedText").GetString());
    }

    [Fact]
    public void ShowsNotStartedForAnUnusedWindowWithoutResetTime()
    {
        var limit = Session(0) with { ResetsAt = null };

        var row = Build(new LidgetSettings(), Claude(limit)).GetProperty("providers")[0].GetProperty("limits")[0];

        Assert.Equal("Not started", row.GetProperty("resetText").GetString());
    }

    [Fact]
    public void SeverityUsesTheUsedShare()
    {
        var root = Build(new LidgetSettings { UsageDisplay = UsageDisplay.Remaining }, Claude(Session(92)));

        Assert.Equal("critical", root.GetProperty("providers")[0].GetProperty("limits")[0].GetProperty("severity").GetString());
        Assert.Equal("critical", root.GetProperty("providers")[0].GetProperty("widget").GetProperty("severity").GetString());
    }

    [Fact]
    public void TheWidgetFollowsTheMetricAndThePaceSetting()
    {
        var settings = new LidgetSettings { WidgetMetric = WidgetMetric.Weekly, ShowPaceInTaskbar = false };

        var widget = Build(settings, Claude(Session(60), Weekly(10))).GetProperty("providers")[0].GetProperty("widget");

        Assert.Equal("90%", widget.GetProperty("text").GetString());
        Assert.Equal(JsonValueKind.Null, widget.GetProperty("pacePercent").ValueKind);

        var tightest = Build(new LidgetSettings(), Claude(Session(60), Weekly(10))).GetProperty("providers")[0].GetProperty("widget");
        Assert.Equal("40%", tightest.GetProperty("text").GetString());
        Assert.Equal(60, tightest.GetProperty("pacePercent").GetDouble(), 6);
    }

    [Fact]
    public void HasBothRingsForTheRingsStyle()
    {
        var claude = Build(new LidgetSettings { WidgetStyle = WidgetStyle.Rings }, Claude(Session(60), Weekly(80))).GetProperty("providers")[0];

        Assert.Equal(40, claude.GetProperty("sessionRing").GetProperty("percent").GetDouble());
        Assert.Equal(20, claude.GetProperty("weeklyRing").GetProperty("percent").GetDouble());
        Assert.Equal("warning", claude.GetProperty("weeklyRing").GetProperty("severity").GetString());

        var noWeekly = Build(new LidgetSettings(), Claude(Session(60))).GetProperty("providers")[0];
        Assert.Equal(JsonValueKind.Null, noWeekly.GetProperty("weeklyRing").ValueKind);
    }

    [Fact]
    public void TheTooltipHasALineForEachLimitAndProblem()
    {
        var failed = Claude(Session(60)) with { Status = ProviderStatus.RateLimited, StatusMessage = "Claude is limiting requests." };

        var tooltip = Build(new LidgetSettings(), failed).GetProperty("providers")[0].GetProperty("tooltip").GetString();

        Assert.Equal(
            "Claude Max\nSession (5h): 40% left · Resets in 3h 0m\n    20% in deficit · Runs out in 1h 20m\nClaude is limiting requests.",
            tooltip);
    }

    [Fact]
    public void HasTheBankedResetsInTheOrderOfTheirExpiry()
    {
        var resets = new ResetSummary(4, [
            new BankedReset("late", "Weekly reset", 2, null, Now + TimeSpan.FromDays(4)),
            new BankedReset("gone", null, 1, null, Now - TimeSpan.FromMinutes(1)),
            new BankedReset("soon", null, 1, null, Now + TimeSpan.FromHours(5)),
            new BankedReset("paused", "Paused", 1, null, null) { IsUsable = false },
        ], Now);

        var entry = Build(new LidgetSettings(), Claude(Session(30)) with { Resets = resets }).GetProperty("providers")[0].GetProperty("resets");

        // The expired reset does not count.
        Assert.Equal("3 available · next expires in 5h 0m", entry.GetProperty("text").GetString());
        Assert.True(entry.GetProperty("expiringSoon").GetBoolean());
        Assert.Equal(
            ["Limit reset|Expires in 5h 0m|True", "Weekly reset × 2|Expires Nov 30, 12:00 PM|False", "Paused|Not usable now · No expiry time|False"],
            entry.GetProperty("items").EnumerateArray().Select(i =>
                $"{i.GetProperty("title").GetString()}|{i.GetProperty("expiryText").GetString()}|{i.GetProperty("expiringSoon").GetBoolean()}"));
    }

    [Fact]
    public void ShowsOnlyTheCountWhenTheProviderGaveNoList()
    {
        var entry = Build(new LidgetSettings(), Claude(Session(30)) with { Resets = new ResetSummary(2, null, Now) })
            .GetProperty("providers")[0].GetProperty("resets");

        Assert.Equal("2 available", entry.GetProperty("text").GetString());
        Assert.Equal(0, entry.GetProperty("items").GetArrayLength());
    }

    [Fact]
    public void HasNoResetsEntryWithoutAnAvailableReset()
    {
        var expired = new ResetSummary(1, [new BankedReset("gone", null, 1, null, Now - TimeSpan.FromMinutes(1))], Now);

        foreach (var resets in new[] { null, new ResetSummary(0, [], Now), expired })
        {
            var claude = Build(new LidgetSettings(), Claude(Session(30)) with { Resets = resets }).GetProperty("providers")[0];
            Assert.Equal(JsonValueKind.Null, claude.GetProperty("resets").ValueKind);
        }
    }

    [Fact]
    public void LetsTheUserUseOnlyAResetThatTheProviderPermitsNow()
    {
        var resets = Resets(
            new BankedReset("next", null, 2, null, Now + TimeSpan.FromHours(5)),
            new BankedReset("later", null, 1, null, Now + TimeSpan.FromDays(4)) { CanRedeemNow = false },
            new BankedReset("paused", null, 1, null, null) { IsUsable = false });

        var entry = BuildResets(resets, new ResetActivity(false, null), Session(60), Weekly(30));

        Assert.Equal(["next|True", "later|False", "paused|False"], Usable(entry));
        Assert.Equal("Use Limit reset now?", entry.GetProperty("items")[0].GetProperty("question").GetString());
        Assert.Equal("Session 40% left · Weekly 70% left", entry.GetProperty("usageText").GetString());
        Assert.False(entry.GetProperty("isRedeeming").GetBoolean());
        Assert.Equal(JsonValueKind.Null, entry.GetProperty("message").ValueKind);
    }

    [Fact]
    public void LetsTheUserUseNoResetDuringARedemptionOrWithoutARedeemer()
    {
        var resets = Resets(new BankedReset("a", null, 1, null, null));

        var running = BuildResets(resets, new ResetActivity(true, null), Session(60));
        Assert.Equal(["a|False"], Usable(running));
        Assert.True(running.GetProperty("isRedeeming").GetBoolean());

        Assert.Equal(["a|False"], Usable(BuildResets(resets, null, Session(60))));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ShowsTheResultWhenTheLastResetIsGone(bool hasSummary)
    {
        var entry = BuildResets(hasSummary ? Resets() : null, new ResetActivity(false, "The limits were reset."), Session(0));

        Assert.Equal("None available", entry.GetProperty("text").GetString());
        Assert.Equal("The limits were reset.", entry.GetProperty("message").GetString());
    }

    [Fact]
    public void HasTheCostEstimate()
    {
        var costs = new CostSummary(1.25m, 20m, 1234.5m, "USD");
        var claude = BuildWith(new LidgetSettings(), null, new ProviderExtras(Costs: costs));

        Assert.Equal(
            ["$1.25", "$20.00", "$1,235", "API-equivalent estimate from local session logs"],
            new[] { "today", "last7Days", "last30Days", "note" }.Select(k => claude.GetProperty("costs").GetProperty(k).GetString()));

        claude = BuildWith(new LidgetSettings(), null, new ProviderExtras(Costs: costs with { UnpricedModels = ["new-model"] }));
        Assert.Equal("API-equivalent estimate. Some models are not priced: new-model.", claude.GetProperty("costs").GetProperty("note").GetString());

        Assert.Equal(JsonValueKind.Null, BuildWith(new LidgetSettings(), null, new ProviderExtras()).GetProperty("costs").ValueKind);
    }

    [Fact]
    public void HasTheNewestResetEventsWithoutAnAvailableReset()
    {
        var events = Enumerable.Range(0, 10)
            .Select(i => new ResetEvent(ProviderIds.Claude, "a", i == 0 ? ResetEventKind.Expired : ResetEventKind.Seen, null, null, Now - TimeSpan.FromDays(i)))
            .ToArray();

        var resets = BuildWith(new LidgetSettings(), null, new ProviderExtras(ResetEvents: events)).GetProperty("resets");

        Assert.Equal("None available", resets.GetProperty("text").GetString());
        Assert.Equal(ResetsEntry.HistoryLength, resets.GetProperty("history").GetArrayLength());
        var first = resets.GetProperty("history")[0];
        Assert.Equal("Nov 26, 12:00 PM|Expired|Limit reset", $"{first.GetProperty("timeText")}|{first.GetProperty("text")}|{first.GetProperty("title")}");
    }

    [Theory]
    [InlineData(1, 48, true, "available")]
    [InlineData(1, 5, true, "expiringSoon")]
    [InlineData(1, 5, false, "none")]
    [InlineData(0, 5, true, "none")]
    public void MarksAnAvailableResetInThePanel(int count, int hours, bool show, string dot)
    {
        var resets = Resets(new BankedReset("a", null, count, null, Now + TimeSpan.FromHours(hours)));

        Assert.Equal(dot, BuildWith(new LidgetSettings { ShowResetsInTaskbar = show }, resets, new ProviderExtras()).GetProperty("resetDot").GetString());
    }

    private static JsonElement BuildWith(LidgetSettings settings, ResetSummary? resets, ProviderExtras extras)
    {
        var latest = new Dictionary<string, ProviderSnapshot> { [ProviderIds.Claude] = Claude(Session(30)) with { Resets = resets } };
        return JsonDocument.Parse(SnapshotDocument.Build(Providers, latest, settings, Now, TimeZoneInfo.Utc, _ => extras).ToJson())
            .RootElement.GetProperty("providers")[0];
    }

    private static ResetSummary Resets(params BankedReset[] resets) => new(resets.Where(r => r.IsUsable).Sum(r => r.Count), resets, Now);

    private static JsonElement BuildResets(ResetSummary? resets, ResetActivity? activity, params LimitWindow[] limits)
    {
        var latest = new Dictionary<string, ProviderSnapshot> { [ProviderIds.Claude] = Claude(limits) with { Resets = resets } };
        var json = SnapshotDocument.Build(Providers, latest, new LidgetSettings(), Now, TimeZoneInfo.Utc, _ => new ProviderExtras(activity)).ToJson();
        return JsonDocument.Parse(json).RootElement.GetProperty("providers")[0].GetProperty("resets");
    }

    private static IEnumerable<string> Usable(JsonElement entry) => entry.GetProperty("items").EnumerateArray()
        .Select(i => $"{i.GetProperty("id").GetString()}|{i.GetProperty("canUse").GetBoolean()}");

    [Fact]
    public void TheSameInputGivesTheSameJson()
    {
        var latest = new Dictionary<string, ProviderSnapshot> { [ProviderIds.Claude] = Claude(Session(30)) };

        Assert.Equal(
            SnapshotDocument.Build(Providers, latest, new LidgetSettings(), Now, TimeZoneInfo.Utc).ToJson(),
            SnapshotDocument.Build(Providers, latest, new LidgetSettings(), Now, TimeZoneInfo.Utc).ToJson());
    }
}
