namespace Lidget.Core.Updates;

/// <summary>
/// The times of the update checks, for the Windows app and the Linux service.
/// After a good check, the next one is 24 hours later. After a failed check, for example when the network is not
/// ready at sign-in, the next one is 5 minutes later. Each more failure doubles that delay, up to 24 hours.
/// </summary>
public static class UpdateSchedule
{
    public static readonly TimeSpan CheckInterval = TimeSpan.FromHours(24);
    public static readonly TimeSpan FirstRetryDelay = TimeSpan.FromMinutes(5);

    /// <summary>The delay before the next check, after this number of failed checks in a row.</summary>
    public static TimeSpan DelayAfter(int failedChecks)
    {
        if (failedChecks <= 0)
        {
            return CheckInterval;
        }

        // Math.Min keeps a very long series of failures from an overflow.
        var delay = FirstRetryDelay * Math.Pow(2, Math.Min(failedChecks - 1, 16));
        return delay < CheckInterval ? delay : CheckInterval;
    }

    /// <summary>Runs <paramref name="check"/> now and then on the schedule, until the token stops it.</summary>
    /// <param name="check">Does one check. Returns false when the check failed and needs a retry.</param>
    /// <param name="time">The clock for the delays.</param>
    /// <param name="ct">Stops the schedule. The method then returns without an exception.</param>
    public static async Task RunAsync(Func<Task<bool>> check, TimeProvider time, CancellationToken ct)
    {
        var failedChecks = 0;
        try
        {
            while (!ct.IsCancellationRequested)
            {
                failedChecks = await check().ConfigureAwait(false) ? 0 : failedChecks + 1;
                await Task.Delay(DelayAfter(failedChecks), time, ct).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
    }
}
