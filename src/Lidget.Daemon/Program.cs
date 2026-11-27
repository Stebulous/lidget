using System.Reflection;
using System.Runtime.InteropServices;
using Lidget.Core;
using Lidget.Daemon.Bus;
using Lidget.Daemon.Notifications;
using Lidget.Daemon.Service;
using Lidget.Daemon.Updates;
using Microsoft.Extensions.Logging;
using Serilog;
using Tmds.DBus.Protocol;

// Velopack must run first: it handles the install and update hooks, and applies a downloaded update.
Velopack.VelopackApp.Build().Run();

var version = typeof(LidgetService).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "0.0.0";

return args switch
{
    ["serve"] => await ServeAsync(version),
    ["--version"] => PrintVersion(version),
    _ => PrintUsage(),
};

static int PrintVersion(string version)
{
    Console.WriteLine($"{AppInfo.Name} {version}");
    return 0;
}

static int PrintUsage()
{
    Console.Error.WriteLine("""
        Usage: lidget <command>

          serve       Run the Lidget service. systemd starts it as lidget.service.
          --version   Show the version.
        """);
    return 2;
}

static async Task<int> ServeAsync(string version)
{
    Directory.CreateDirectory(AppInfo.DataDirectory);
    using var loggers = CreateLoggerFactory();
    var logger = loggers.CreateLogger("Lidget");

    using var stop = new CancellationTokenSource();
    using var sigterm = PosixSignalRegistration.Create(PosixSignal.SIGTERM, context =>
    {
        context.Cancel = true;
        stop.Cancel();
    });
    using var sigint = PosixSignalRegistration.Create(PosixSignal.SIGINT, context =>
    {
        context.Cancel = true;
        stop.Cancel();
    });

    if (DBusAddress.Session is not { } address)
    {
        logger.LogError("There is no D-Bus session bus. Start Lidget in a desktop session.");
        return 1;
    }

    using var connection = new DBusConnection(address);
    await connection.ConnectAsync();

    await using var service = new LidgetService(loggers, TimeProvider.System);
    var bus = new LidgetBusObject(connection, version, service);
    service.Attach(bus, new DesktopNotifier(connection, loggers.CreateLogger<DesktopNotifier>()));
    connection.AddMethodHandler(bus);

    // The bus name replaces the Windows mutex: only one copy can own it.
    if (!await connection.TryRequestNameAsync(LidgetBusObject.BusName, RequestNameOptions.None))
    {
        logger.LogWarning("Another copy of Lidget owns {Name}. This copy stops.", LidgetBusObject.BusName);
        return 1;
    }

    logger.LogInformation("Starting {App} {Version}. The data folder is {Folder}.", AppInfo.Name, version, AppInfo.DataDirectory);
    service.Start();

    await using var updates = new UpdateService(loggers.CreateLogger<UpdateService>(), TimeProvider.System);
    updates.Start();

    var disconnected = connection.DisconnectedAsync();
    var finished = await Task.WhenAny(Task.Delay(Timeout.Infinite, stop.Token).ContinueWith(_ => { }, TaskScheduler.Default), disconnected);
    if (finished == disconnected)
    {
        logger.LogWarning("The session bus closed. Lidget stops.");
    }

    logger.LogInformation("Stopping");
    return 0;
}

static ILoggerFactory CreateLoggerFactory()
{
    var serilog = new LoggerConfiguration()
        .MinimumLevel.Is(Environment.GetEnvironmentVariable("LIDGET_DEBUG_LOG") == "1"
            ? Serilog.Events.LogEventLevel.Debug
            : Serilog.Events.LogEventLevel.Information)
        .WriteTo.File(
            Path.Combine(AppInfo.DataDirectory, "logs", "lidget-.log"),
            rollingInterval: RollingInterval.Day,
            retainedFileCountLimit: 7)

        // systemd sends standard error to the journal, which adds the time.
        .WriteTo.Console(
            outputTemplate: "{Level:u3} {SourceContext}: {Message:lj}{NewLine}{Exception}",
            standardErrorFromLevel: Serilog.Events.LogEventLevel.Verbose)
        .CreateLogger();

    return LoggerFactory.Create(builder => builder.SetMinimumLevel(Microsoft.Extensions.Logging.LogLevel.Debug).AddSerilog(serilog, dispose: true));
}
