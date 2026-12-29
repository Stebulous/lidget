using System.Net.Http;
using Lidget.Core;
using Lidget.Core.Updates;
using Microsoft.Extensions.Logging;
using Velopack;
using Velopack.Sources;

namespace Lidget.App.Services;

/// <summary>
/// Checks for updates at startup and on the <see cref="UpdateSchedule"/>, and downloads them in the background.
/// Velopack applies a downloaded update at the next start (plan task T4.1).
/// An app that Velopack did not install, such as a Debug build, does not check.
/// </summary>
public sealed class UpdateService(ILogger logger, TimeProvider time) : IAsyncDisposable
{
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

        _loop = Task.Run(() => UpdateSchedule.RunAsync(() => CheckAsync(manager), time, _stopping.Token));
    }

    private static UpdateManager CreateManager()
    {
        var feed = Environment.GetEnvironmentVariable(AppInfo.UpdateFeedVariable);
        return string.IsNullOrWhiteSpace(feed)
            ? new UpdateManager(new GithubSource(AppInfo.RepositoryUrl, accessToken: null, prerelease: false))
            : new UpdateManager(feed);
    }

    /// <summary>Returns false when the check or the download failed, so that the schedule tries again soon.</summary>
    private async Task<bool> CheckAsync(UpdateManager manager)
    {
        try
        {
            if (manager.UpdatePendingRestart is { } pending)
            {
                logger.LogDebug("Update {Version} is ready for the next start", pending.Version);
                return true;
            }

            var update = await manager.CheckForUpdatesAsync().ConfigureAwait(false);
            if (update is null)
            {
                logger.LogDebug("Lidget {Version} is up to date", manager.CurrentVersion);
                return true;
            }

            logger.LogInformation("Downloading update {Version}", update.TargetFullRelease.Version);
            await manager.DownloadUpdatesAsync(update).ConfigureAwait(false);
            logger.LogInformation("Update {Version} is ready for the next start", update.TargetFullRelease.Version);
            return true;
        }
        catch (HttpRequestException ex)
        {
            // No network, a rate limit, or no release yet. The schedule tries again.
            logger.LogWarning("Could not check for updates: {Message}", ex.Message);
            return false;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Could not check for updates");
            return false;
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
