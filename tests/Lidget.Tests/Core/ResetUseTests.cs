using System.Collections.Concurrent;
using Lidget.Core.Models;
using Lidget.Core.Providers;
using Lidget.Core.Resets;
using Microsoft.Extensions.Time.Testing;

namespace Lidget.Tests.Core;

public sealed class ResetUseTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 29, 12, 0, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider _time = new(Now);
    private readonly Redeemer _claude = new();
    private readonly CancellationTokenSource _stopping = new();
    private readonly SemaphoreSlim _changed = new(0);
    private readonly ResetUse _use;
    private LidgetSettings _settings = new();
    private ProviderSnapshot? _snapshot = Snapshot(new BankedReset("a", null, 2, null, Now + TimeSpan.FromDays(1)));

    public ResetUseTests()
    {
        var service = new ResetRedemptionService([_claude], new RedeemKeyStore(null));
        _use = new ResetUse(service, _ => _snapshot, () => _settings, _ => "Claude", _time, _stopping.Token);
        _use.Changed += (_, _) => _changed.Release();
    }

    public void Dispose()
    {
        _stopping.Dispose();
        _changed.Dispose();
    }

    private static ProviderSnapshot Snapshot(params BankedReset[] resets) =>
        new(ProviderIds.Claude, ProviderStatus.Ok, [], null, Now) { Resets = new ResetSummary(resets.Length, resets, Now) };

    private async Task NextChangeAsync() => Assert.True(await _changed.WaitAsync(TimeSpan.FromSeconds(5)));

    [Fact]
    public async Task ShowsTheProgressAndThenTheResultForTwoMinutes()
    {
        Assert.Equal(new ResetActivity(false, null), _use.Activity(ProviderIds.Claude));

        Assert.Equal(string.Empty, _use.Start(ProviderIds.Claude, "a"));
        await NextChangeAsync();
        Assert.Equal(new ResetActivity(true, null), _use.Activity(ProviderIds.Claude));

        _claude.Result.SetResult(RedeemOutcome.Reset);
        await NextChangeAsync();
        Assert.Equal(new ResetActivity(false, "The limits were reset."), _use.Activity(ProviderIds.Claude));

        _time.Advance(ResetUse.MessageTime);
        Assert.Equal(new ResetActivity(false, null), _use.Activity(ProviderIds.Claude));
    }

    [Fact]
    public async Task ASecondCallDuringARedemptionSpendsNoSecondReset()
    {
        // The entry has 2 resets, so a queued second call would spend both.
        var answers = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => Task.Run(() => _use.Start(ProviderIds.Claude, "a"))));

        Assert.Single(answers, string.Empty);
        Assert.Equal(19, answers.Count(a => a == ResetUse.BusyMessage));

        await NextChangeAsync();
        _claude.Result.SetResult(RedeemOutcome.Reset);
        await NextChangeAsync();
        Assert.Equal(["a"], _claude.Calls);
    }

    [Fact]
    public void RefusesAResetThatTheSnapshotDoesNotShowAsUsable()
    {
        _snapshot = Snapshot(
            new BankedReset("later", null, 1, null, null) { CanRedeemNow = false },
            new BankedReset("paused", null, 1, null, null) { IsUsable = false },
            new BankedReset("expired", null, 1, null, Now),
            new BankedReset("empty", null, 0, null, null));

        foreach (var id in new[] { "later", "paused", "expired", "empty", "unknown", "" })
        {
            Assert.Equal(ResetUse.NotAvailableMessage, _use.Start(ProviderIds.Claude, id));
        }

        _snapshot = null;
        Assert.Equal(ResetUse.NotAvailableMessage, _use.Start(ProviderIds.Claude, "a"));
        Assert.Empty(_claude.Calls);
    }

    [Fact]
    public void RefusesAProviderThatIsOffOrCannotRedeem()
    {
        Assert.Equal(ResetUse.NotAvailableMessage, _use.Start("other", "a"));
        Assert.Null(_use.Activity("other"));

        _settings = _settings with { ClaudeEnabled = false };
        Assert.Equal(ResetUse.NotAvailableMessage, _use.Start(ProviderIds.Claude, "a"));
        Assert.Empty(_claude.Calls);
    }

    [Fact]
    public async Task AStopEndsTheRedemptionWithoutAClearResult()
    {
        _use.Start(ProviderIds.Claude, "a");
        await NextChangeAsync();

        await _stopping.CancelAsync();
        await NextChangeAsync();

        Assert.StartsWith("Could not confirm the reset.", _use.Activity(ProviderIds.Claude)!.Message);
    }

    private sealed class Redeemer : IUsageProvider, IResetRedeemer
    {
        public ConcurrentQueue<string> Calls { get; } = new();

        public TaskCompletionSource<RedeemOutcome> Result { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public string Id => ProviderIds.Claude;

        public string DisplayName => "Claude";

        public event EventHandler<ProviderSnapshot>? SnapshotPushed
        {
            add { }
            remove { }
        }

        public Task<ProviderSnapshot> RefreshAsync(CancellationToken ct) => throw new NotSupportedException();

        public Task<RedeemOutcome> RedeemAsync(string resetId, string idempotencyKey, CancellationToken ct)
        {
            Calls.Enqueue(resetId);
            return Result.Task.WaitAsync(ct);
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
