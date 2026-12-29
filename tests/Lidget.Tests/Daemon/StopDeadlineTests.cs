using Lidget.Daemon.Service;
using Microsoft.Extensions.Logging;

namespace Lidget.Tests.Daemon;

public class StopDeadlineTests
{
    private static readonly TimeSpan TestLimit = TimeSpan.FromSeconds(10);

    private sealed class TestLogger(Action<string> write) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            write(formatter(state, exception));
    }

    [Fact]
    public void NamesTheStepThatHangsAndThenExits()
    {
        using var exited = new ManualResetEventSlim();
        var text = string.Empty;
        var deadline = new StopDeadline(new TestLogger(t => text = t), TimeSpan.FromMilliseconds(20), exited.Set);

        deadline.Enter("history");
        deadline.Start();

        Assert.True(exited.Wait(TestLimit));
        Assert.Contains("The step was: history.", text);
    }

    [Fact]
    public void ExitsWhenTheLoggerHangs()
    {
        using var exited = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var deadline = new StopDeadline(new TestLogger(_ => release.Wait()), TimeSpan.FromMilliseconds(20), exited.Set);

        deadline.Start();

        Assert.True(exited.Wait(TestLimit));
        release.Set();
    }
}
