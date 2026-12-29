using Lidget.Core.Updates;
using Microsoft.Extensions.Time.Testing;

namespace Lidget.Tests.Core;

public sealed class UpdateScheduleTests
{
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 29, 6, 46, 0, TimeSpan.Zero));

    [Theory]
    [InlineData(0, 1440)]
    [InlineData(1, 5)]
    [InlineData(2, 10)]
    [InlineData(3, 20)]
    [InlineData(9, 1280)]
    [InlineData(10, 1440)]
    [InlineData(int.MaxValue, 1440)]
    public void DelayAfter_DoublesFromFiveMinutesUpToOneDay(int failedChecks, int minutes)
    {
        Assert.Equal(TimeSpan.FromMinutes(minutes), UpdateSchedule.DelayAfter(failedChecks));
    }

    [Fact]
    public async Task RunAsync_RetriesAfterFailures_AndThenReturnsToTheDailyCheck()
    {
        // Two failures, a good check, and one more failure: a good check must reset the retry delay.
        var results = new Queue<bool>([false, false, true, false, true]);
        using var checks = new SemaphoreSlim(0);
        using var stop = new CancellationTokenSource();
        var run = UpdateSchedule.RunAsync(
            () =>
            {
                checks.Release();
                return Task.FromResult(results.Dequeue());
            },
            _time,
            stop.Token);

        Assert.True(checks.Wait(0));
        foreach (var delay in new[]
                 {
                     TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(10), TimeSpan.FromHours(24), TimeSpan.FromMinutes(5),
                 })
        {
            _time.Advance(delay - TimeSpan.FromSeconds(1));
            Assert.False(await checks.WaitAsync(TimeSpan.FromMilliseconds(50)));

            _time.Advance(TimeSpan.FromSeconds(1));
            Assert.True(await checks.WaitAsync(TimeSpan.FromSeconds(5)));

            // The loop starts the next delay on another thread. Wait for it before the clock moves again.
            await Task.Delay(50);
        }

        await stop.CancelAsync();
        await run.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Empty(results);
    }
}
