using Lidget.Core;
using Microsoft.Extensions.Logging;
using Velopack;
using Velopack.Sources;

namespace Lidget.Daemon.Updates;

/// <summary>
/// Checks for updates at startup and every 24 hours, and downloads them in the background.
/// Velopack applies a downloaded update at the next start (plan task T4.1, Linux plan decision L11).
/// The Linux copy reads only the <c>linux</c> channel, so that it never gets a Windows package.
/// A copy that does not run from a Velopack AppImage, such as a Debug build, does not check.
/// </summary>
public sealed class UpdateService(ILogger logger, TimeProvider time) : IAsyncDisposable
{
    public static readonly TimeSpan CheckInterval = TimeSpan.FromHours(24);

    private readonly CancellationTokenSource _stopping = new();
    private Task? _loop;

    public void Start()
    {
        var manager = CreateManager();
        if (!manager.IsInstalled)
        {
            logger.LogInformation("Update checks are off, because Velopack did not install this copy of Lidget");
            return;
        }

        _loop = Task.Run(() => RunAsync(manager, _stopping.Token));
    }

    public const string Channel = "linux";

    /// <summary>The exit code after the service gave a downloaded update to the updater. The unit restarts on it.</summary>
    public const int UpdateExitCode = 75;

    /// <summary>
    /// Gives a downloaded update to the Velopack updater, which replaces the AppImage after this process stops.
    /// Returns true when this process must stop with <see cref="UpdateExitCode"/>. The systemd unit has
    /// <c>ExitType=cgroup</c>, so it waits for the updater, and then starts the new AppImage. The updater does not
    /// start it, because a copy that the updater starts keeps the old AppImage mounted.
    /// </summary>
    public static bool ApplyPendingUpdate(ILogger logger)
    {
        try
        {
            var manager = CreateManager();
            if (!manager.IsInstalled || manager.UpdatePendingRestart is not { } pending)
            {
                return false;
            }

            logger.LogInformation("Installing update {Version}", pending.Version);
            manager.WaitExitThenApplyUpdates(pending, silent: true, restart: false);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not install the downloaded update");
            return false;
        }
    }

    private static UpdateManager CreateManager()
    {
        var options = new UpdateOptions { ExplicitChannel = Channel };
        var locator = OperatingSystem.IsLinux() ? new UserPackagesLocator() : null;
        var feed = Environment.GetEnvironmentVariable(AppInfo.UpdateFeedVariable);
        return string.IsNullOrWhiteSpace(feed)
            ? new UpdateManager(new GithubSource(AppInfo.RepositoryUrl, accessToken: null, prerelease: false), options, locator)
            : new UpdateManager(feed, options, locator);
    }

    private async Task RunAsync(UpdateManager manager, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await CheckAsync(manager).ConfigureAwait(false);
                await Task.Delay(CheckInterval, time, ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return;
            }
        }
    }

    private async Task CheckAsync(UpdateManager manager)
    {
        try
        {
            if (manager.UpdatePendingRestart is { } pending)
            {
                logger.LogDebug("Update {Version} is ready for the next start", pending.Version);
                return;
            }

            var update = await manager.CheckForUpdatesAsync().ConfigureAwait(false);
            if (update is null)
            {
                logger.LogDebug("Lidget {Version} is up to date", manager.CurrentVersion);
                return;
            }

            logger.LogInformation("Downloading update {Version}", update.TargetFullRelease.Version);
            await manager.DownloadUpdatesAsync(update).ConfigureAwait(false);
            logger.LogInformation("Update {Version} is ready for the next start", update.TargetFullRelease.Version);
        }
        catch (HttpRequestException ex)
        {
            // No network, a rate limit, or no release yet. The next check tries again.
            logger.LogWarning("Could not check for updates: {Message}", ex.Message);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Could not check for updates");
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _stopping.CancelAsync().ConfigureAwait(false);
        if (_loop is not null)
        {
            // A check or a download cannot be cancelled. Do not let it delay the exit.
            try
            {
                await _loop.WaitAsync(TimeSpan.FromSeconds(2)).ConfigureAwait(false);
            }
            catch (TimeoutException)
            {
            }
        }

        _stopping.Dispose();
    }
}
