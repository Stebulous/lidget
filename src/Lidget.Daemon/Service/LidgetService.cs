using System.Collections.Concurrent;
using Lidget.Core;
using Lidget.Core.Costs;
using Lidget.Core.Formatting;
using Lidget.Core.Models;
using Lidget.Core.Notifications;
using Lidget.Core.Providers;
using Lidget.Core.Refresh;
using Lidget.Core.Resets;
using Lidget.Core.Storage;
using Lidget.Daemon.Bus;
using Lidget.Daemon.Notifications;
using Lidget.Providers;
using Lidget.Providers.Claude;
using Lidget.Providers.Codex;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace Lidget.Daemon.Service;

/// <summary>
/// The Linux host of the providers (Linux plan task T-L1.2). It creates the same objects as <c>App.xaml.cs</c> on
/// Windows, without the views and the statusline feed. It publishes the <see cref="SnapshotDocument"/> and the
/// settings on the bus.
/// </summary>
public sealed class LidgetService : ILidgetBusHandler, IAsyncDisposable
{
    /// <summary>The countdowns and the pace change with time, so the snapshot is built again at this interval.</summary>
    public static readonly TimeSpan RebuildInterval = TimeSpan.FromSeconds(60);

    /// <summary>A refresh when the popup opens reads only data that is older than this (plan decision D23).</summary>
    public static readonly TimeSpan StaleAge = TimeSpan.FromSeconds(60);

    private readonly ILoggerFactory _loggers;
    private readonly ILogger _logger;
    private readonly TimeProvider _time;
    private readonly Action<string> _enterStopStep;
    private readonly HttpClient _http;
    private readonly SettingsStore _settings;
    private readonly ClaudeT3CodeSource _t3CodeSource;
    private readonly IUsageProvider[] _providers;
    private readonly RefreshScheduler _scheduler;
    private readonly HistoryStore _history;
    private readonly ThresholdEvaluator _thresholds;
    private readonly ResetUse _resetUse;
    private readonly ConcurrentDictionary<string, IReadOnlyList<ResetEvent>> _resetEvents = new(StringComparer.Ordinal);
    private readonly CostTracker? _costs;
    private CostCache? _costCache;
    private readonly Lock _publishGate = new();
    private readonly CancellationTokenSource _stopping = new();

    // The token stays usable after the source is disposed, for a late call on the bus.
    private readonly CancellationToken _stopToken;
    private LidgetBusObject? _bus;
    private DesktopNotifier? _notifier;
    private Task? _rebuildLoop;
    private bool _t3CodeWatching;
    private int _refreshes;

    /// <param name="enterStopStep">Gets the name of each step of the stop, for <see cref="StopDeadline"/>.</param>
    public LidgetService(ILoggerFactory loggers, TimeProvider time, Action<string> enterStopStep)
    {
        _enterStopStep = enterStopStep;
        _stopToken = _stopping.Token;
        _loggers = loggers;
        _logger = loggers.CreateLogger("Lidget");
        _time = time;
        Directory.CreateDirectory(AppInfo.DataDirectory);

        _settings = SettingsStore.CreateDefault();
        _http = LidgetHttp.Create();
        _t3CodeSource = new ClaudeT3CodeSource(ClaudeT3CodeSource.DefaultDirectory, time);

        var claude = new ClaudeProvider(
            new ClaudeCredentialStore(_http, time, loggers.CreateLogger<ClaudeCredentialStore>()),
            new ClaudeUsageClient(_http, time, ClaudeCodeUsageCache.DefaultPath),
            time,
            loggers.CreateLogger<ClaudeProvider>(),
            [new ClaudeLimitFeed(_t3CodeSource, () => _settings.Current.ClaudeT3CodeFeed)],
            new ClaudeCodeUsageCache(ClaudeCodeUsageCache.DefaultPath, time),
            Path.Combine(AppInfo.DataDirectory, ClaudeProvider.WaitFileName),
            Path.Combine(AppInfo.DataDirectory, ClaudeProvider.ResetsFileName),
            new ClaudeResetClient(_http, ClaudeCodeUsageCache.DefaultPath));
        _providers = [claude, CodexProvider.CreateDefault(time, loggers)];

        _scheduler = new RefreshScheduler(_providers, () => _settings.Current, time, loggers.CreateLogger<RefreshScheduler>());

        _history = HistoryStore.CreateDefault();
        var recorder = new HistoryRecorder(_history, () => _settings.Current, time, loggers.CreateLogger<HistoryRecorder>());
        _scheduler.SnapshotPublished += (_, snapshot) => recorder.Record(snapshot);

        _thresholds = new ThresholdEvaluator(
            ThresholdEvaluator.DefaultStatePath,
            () => _settings.Current,
            DisplayName,
            time,
            loggers.CreateLogger<ThresholdEvaluator>());
        _scheduler.SnapshotPublished += (_, snapshot) => Notify(_thresholds.Evaluate(snapshot));

        // The reset history and the expiry warnings (plan decision L4).
        var resetTracker = new ResetTracker(_history, time, loggers.CreateLogger<ResetTracker>());
        _scheduler.SnapshotPublished += (_, snapshot) => resetTracker.Apply(snapshot);
        resetTracker.Changed += (_, _) =>
        {
            LoadResetEvents();
            PublishSnapshot();
        };
        LoadResetEvents();
        var resetWarnings = new ResetExpiryEvaluator(
            ResetExpiryEvaluator.DefaultStatePath,
            () => _settings.Current,
            DisplayName,
            time,
            loggers.CreateLogger<ResetExpiryEvaluator>());
        _scheduler.SnapshotPublished += (_, snapshot) => Notify(resetWarnings.Evaluate(snapshot));

        // Read the limits again after a redemption, so that the popup shows the new usage and the new count.
        var redemptions = new ResetRedemptionService(
            _providers,
            new RedeemKeyStore(RedeemKeyStore.DefaultPath, loggers.CreateLogger<RedeemKeyStore>()),
            resetTracker,
            loggers.CreateLogger<ResetRedemptionService>());
        redemptions.Completed += (_, _) => Refresh();
        _resetUse = new ResetUse(
            redemptions,
            id => _scheduler.Latest.GetValueOrDefault(id),
            () => _settings.Current,
            DisplayName,
            time,
            _stopToken);
        _resetUse.Changed += (_, _) => PublishSnapshot();

        _costs = CreateCostTracker();
        if (_costs is not null)
        {
            _costs.CostsUpdated += (_, _) => PublishSnapshot();
        }

        _scheduler.SnapshotPublished += (_, _) => PublishSnapshot();
        _settings.Changed += (_, settings) => OnSettingsChanged(settings);
    }

    /// <summary>Connects the service to the bus object and the notifications. Call before <see cref="Start"/>.</summary>
    public void Attach(LidgetBusObject bus, DesktopNotifier notifier)
    {
        _bus = bus;
        _notifier = notifier;
        notifier.Clicked += (_, _) => bus.RequestPopup();
        _ = notifier.ListenAsync();
        bus.SetProperty("Settings", SettingsPatch.ToJson(_settings.Current));
        PublishSnapshot();
    }

    public void Start()
    {
        SyncT3CodeFeed(_settings.Current);
        _scheduler.Start();
        _costs?.Start();
        _rebuildLoop = Task.Run(() => RebuildLoopAsync(_stopping.Token));
    }

    public void Refresh() => _ = RunAsync(ShowActivityAsync(_scheduler.RefreshNowAsync()), "refresh");

    public void RefreshIfStale()
    {
        // The user looks at the resets, so a provider whose details cost a separate lookup can read them again.
        foreach (var source in _providers.OfType<IResetDetailSource>())
        {
            source.RequestResetDetails();
        }

        _ = RunAsync(ShowActivityAsync(_scheduler.RefreshStaleAsync(StaleAge)), "refresh of old data");
        if (_costs is not null)
        {
            _ = RunAsync(_costs.ScanIfStaleAsync(StaleAge, _stopToken), "cost scan");
        }
    }

    public string RedeemReset(string providerId, string resetId) => _resetUse.Start(providerId, resetId);

    public string UpdateSettings(string patchJson)
    {
        var (settings, error) = SettingsPatch.Apply(_settings.Current, patchJson);
        if (settings is null)
        {
            _logger.LogInformation("Rejected a settings change: {Error}", error);
            return error!;
        }

        try
        {
            _settings.Save(settings);
        }
        catch (IOException ex)
        {
            _logger.LogWarning(ex, "Could not save the settings");
            return "Could not save the settings. See the Lidget log.";
        }

        _logger.LogInformation("Settings changed");
        return string.Empty;
    }

    public string GetHistory(string range)
    {
        if (HistoryDocument.Range(range) is not { } span)
        {
            return string.Empty;
        }

        var now = _time.GetUtcNow();
        try
        {
            return HistoryDocument.Build(_history.QueryLast(span, now), DisplayName, _settings.Current, now, span, _time.LocalTimeZone).ToJson();
        }
        catch (SqliteException ex)
        {
            _logger.LogWarning(ex, "Could not read the history");
            return string.Empty;
        }
    }

    /// <summary>Creates the local cost estimates, or returns null when the cache or the pricing table cannot load.</summary>
    private CostTracker? CreateCostTracker()
    {
        PricingTable pricing;
        try
        {
            pricing = PricingTable.LoadDefault();
            _costCache = CostCache.CreateDefault();
        }
        catch (Exception ex) when (ex is SqliteException or IOException or System.Text.Json.JsonException or InvalidOperationException)
        {
            _logger.LogWarning(ex, "Cost estimates are off: could not load the pricing table or the cost cache");
            return null;
        }

        ICostSource[] sources =
        [
            new ClaudeLogScanner(_costCache, pricing, logger: _loggers.CreateLogger<ClaudeLogScanner>()),
            new CodexLogScanner(_costCache, pricing, logger: _loggers.CreateLogger<CodexLogScanner>()),
        ];
        return new CostTracker(sources, () => _settings.Current, _time, _loggers.CreateLogger<CostTracker>());
    }

    private void LoadResetEvents()
    {
        try
        {
            foreach (var provider in _providers)
            {
                _resetEvents[provider.Id] = _history.QueryResetEvents(provider.Id, ResetsEntry.HistoryLength);
            }
        }
        catch (SqliteException ex)
        {
            _logger.LogWarning(ex, "Could not read the reset history");
        }
    }

    private string DisplayName(string providerId) => _providers.FirstOrDefault(p => p.Id == providerId)?.DisplayName ?? providerId;

    private void Notify(IReadOnlyList<UsageNotification> notifications)
    {
        foreach (var notification in notifications)
        {
            _notifier?.Show(notification);
        }
    }

    private void OnSettingsChanged(LidgetSettings settings)
    {
        _bus?.SetProperty("Settings", SettingsPatch.ToJson(settings));
        SyncT3CodeFeed(settings);
        PublishSnapshot();

        // A new threshold can be below the current used share. Do not wait for the next refresh to notify.
        foreach (var snapshot in _scheduler.Latest.Values.Where(s => settings.IsProviderEnabled(s.ProviderId)))
        {
            Notify(_thresholds.Evaluate(snapshot));
        }
    }

    private void SyncT3CodeFeed(LidgetSettings settings)
    {
        lock (_publishGate)
        {
            if (settings.ClaudeT3CodeFeed == _t3CodeWatching)
            {
                return;
            }

            _t3CodeWatching = settings.ClaudeT3CodeFeed;
        }

        if (settings.ClaudeT3CodeFeed)
        {
            _t3CodeSource.StartWatching();
        }
        else
        {
            _t3CodeSource.StopWatching();
        }
    }

    /// <summary>Builds the snapshot document. The bus object sends a change only when the JSON is different.</summary>
    private void PublishSnapshot()
    {
        if (_bus is null)
        {
            return;
        }

        lock (_publishGate)
        {
            var document = SnapshotDocument.Build(
                _providers.Select(p => (p.Id, p.DisplayName)),
                _scheduler.Latest,
                _settings.Current,
                _time.GetUtcNow(),
                _time.LocalTimeZone,
                id => new ProviderExtras(_resetUse.Activity(id), _costs?.Latest.GetValueOrDefault(id), _resetEvents.GetValueOrDefault(id)));
            _bus.SetProperty("Snapshot", document.ToJson());
        }
    }

    private async Task RebuildLoopAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(RebuildInterval, _time);
        try
        {
            while (await timer.WaitForNextTickAsync(ct).ConfigureAwait(false))
            {
                PublishSnapshot();
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
    }

    /// <summary>Sets the <c>Activity</c> property while a refresh that the user started runs.</summary>
    private async Task ShowActivityAsync(Task refresh)
    {
        if (refresh.IsCompleted)
        {
            await refresh.ConfigureAwait(false);
            return;
        }

        SetActivity(1);
        try
        {
            await refresh.ConfigureAwait(false);
        }
        finally
        {
            SetActivity(-1);
        }
    }

    private void SetActivity(int change)
    {
        lock (_publishGate)
        {
            _refreshes += change;
            _bus?.SetProperty("Activity", _refreshes > 0 ? "refreshing" : string.Empty);
        }
    }

    private async Task RunAsync(Task task, string what)
    {
        try
        {
            await task.ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "The {What} failed", what);
        }
    }

    public async ValueTask DisposeAsync()
    {
        _enterStopStep("snapshot loop");
        await _stopping.CancelAsync().ConfigureAwait(false);
        if (_rebuildLoop is not null)
        {
            await _rebuildLoop.ConfigureAwait(false);
        }

        if (_costs is not null)
        {
            _enterStopStep("cost scan");
            await _costs.DisposeAsync().ConfigureAwait(false);
        }

        try
        {
            _enterStopStep("refresh loop");
            await _scheduler.DisposeAsync().ConfigureAwait(false);

            // The Codex provider stops the codex app-server process tree.
            foreach (var provider in _providers)
            {
                _enterStopStep(provider.Id + " provider");
                await provider.DisposeAsync().ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error while stopping providers");
        }

        _enterStopStep("T3 Code feed");
        _t3CodeSource.Dispose();
        _enterStopStep("cost cache");
        _costCache?.Dispose();
        _enterStopStep("history");
        _history.Dispose();
        _enterStopStep("HTTP client");
        _http.Dispose();
        _stopping.Dispose();
        _enterStopStep("D-Bus connection and process exit");
    }
}
