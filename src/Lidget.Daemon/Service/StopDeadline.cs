using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;

namespace Lidget.Daemon.Service;

/// <summary>
/// Ends the process when a stop takes too long (Linux plan decision L16). A stop that hangs delays the sign-out or
/// the shutdown until systemd kills the service, which takes 90 seconds with the systemd default.
/// The log then names the step that did not finish.
/// </summary>
public sealed class StopDeadline(ILogger logger, TimeSpan limit, Action exit)
{
    /// <summary>A normal stop takes less than 1 second. The updater wait in a stop is 2 seconds at most.</summary>
    public static readonly TimeSpan Limit = TimeSpan.FromSeconds(5);

    /// <summary>The time for the log entry. The logger can be the part that hangs.</summary>
    private static readonly TimeSpan LogLimit = TimeSpan.FromSeconds(1);

    private volatile string _step = "start of the stop";

    public StopDeadline(ILogger logger)
        : this(logger, Limit, () => ExitNow(0))
    {
    }

    /// <summary>Records the step that runs now, for the log entry.</summary>
    public void Enter(string step) => _step = step;

    /// <summary>
    /// Starts the countdown. It has its own thread, because a full thread pool can be the cause of the hang.
    /// The thread is a background thread, so it does not keep the process alive after a normal stop.
    /// </summary>
    public void Start() => StartThread(() =>
    {
        Thread.Sleep(limit);
        var step = _step;
        StartThread(() => logger.LogWarning("The stop did not finish in {Seconds} seconds. The step was: {Step}. Lidget exits now.", limit.TotalSeconds, step))
            .Join(LogLimit);
        exit();
    });

    private static Thread StartThread(ThreadStart action)
    {
        var thread = new Thread(action) { IsBackground = true, Name = "Lidget stop deadline" };
        thread.Start();
        return thread;
    }

    /// <summary>
    /// Ends the process without the .NET exit steps, because they can wait for the part that hangs.
    /// SQLite and the settings writes are safe against it, as against a crash.
    /// </summary>
    [DllImport("libc", EntryPoint = "_exit")]
    private static extern void ExitNow(int status);
}
