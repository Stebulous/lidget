using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using Lidget.Daemon.Bus;
using Tmds.DBus.Protocol;

// T-L0.2 spike (docs/plans/linux-plan.md): a service that publishes a fake snapshot over D-Bus.
// The real host (T-L1.2) replaces the fake source with the refresh scheduler and the providers.

var version = typeof(LidgetBusObject).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "0.0.0";

if (args is ["status", "--json"])
{
    // Fallback measurement: one process start that prints the snapshot and stops.
    Console.WriteLine(FakeSnapshot.Create(0));
    return 0;
}

var interval = TimeSpan.FromSeconds(args is ["serve", "--interval", var seconds] ? int.Parse(seconds) : 10);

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

using var connection = new DBusConnection(DBusAddress.Session ?? throw new InvalidOperationException("No session bus"));
await connection.ConnectAsync();

var settings = new JsonObject { ["refreshIntervalMinutes"] = 5, ["widgetStyle"] = "Bars" };
var sequence = 0;
LidgetBusObject? bus = null;

void Publish()
{
    var snapshot = FakeSnapshot.Create(Interlocked.Increment(ref sequence));
    bus!.SetProperty("Snapshot", snapshot);
    Log($"Snapshot {sequence} sent");
}

string UpdateSettings(string patchJson)
{
    if (SpikeSettings.Apply(settings, patchJson) is { } error)
    {
        Log($"Settings patch rejected: {error}");
        return error;
    }

    bus!.SetProperty("Settings", settings.ToJsonString());
    Log("Settings changed");
    return string.Empty;
}

bus = new LidgetBusObject(connection, version, Publish, UpdateSettings);
bus.SetProperty("Settings", settings.ToJsonString());
connection.AddMethodHandler(bus);

if (!await connection.TryRequestNameAsync(LidgetBusObject.BusName, RequestNameOptions.None))
{
    Log($"Another copy owns {LidgetBusObject.BusName}. This copy stops.");
    return 1;
}

Log($"Lidget {version} owns {LidgetBusObject.BusName}. Sending a snapshot every {interval.TotalSeconds:0} s.");
Publish();

using var timer = new PeriodicTimer(interval);
try
{
    while (await timer.WaitForNextTickAsync(stop.Token))
    {
        Publish();
    }
}
catch (OperationCanceledException)
{
}

Log("Stopping");
return 0;

static void Log(string message) => Console.Error.WriteLine($"{DateTimeOffset.Now:HH:mm:ss.fff} {message}");

internal static class FakeSnapshot
{
    /// <summary>Makes a snapshot that changes with <paramref name="sequence"/>. <c>sentAtMs</c> lets the widget measure the delay.</summary>
    public static string Create(int sequence)
    {
        var session = 20 + (sequence * 7 % 75);
        var weekly = 40 + (sequence * 3 % 50);
        var codex = 10 + (sequence * 5 % 80);
        var document = new
        {
            schemaVersion = 1,
            sequence,
            sentAtMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            providers = new object[]
            {
                new
                {
                    id = "claude",
                    name = "Claude",
                    status = "ok",
                    limits = new object[]
                    {
                        new { id = "session", label = "Session", used = session, text = $"{100 - session}%" },
                        new { id = "weekly", label = "Weekly", used = weekly, text = $"{100 - weekly}%" },
                    },
                },
                new
                {
                    id = "codex",
                    name = "Codex",
                    status = "ok",
                    limits = new object[]
                    {
                        new { id = "session", label = "Session", used = codex, text = $"{100 - codex}%" },
                    },
                },
            },
        };
        return JsonSerializer.Serialize(document);
    }
}

internal static class SpikeSettings
{
    /// <summary>Merges a JSON patch into the settings. Returns an error message, or null on success.</summary>
    public static string? Apply(JsonObject settings, string patchJson)
    {
        JsonObject? patch;
        try
        {
            patch = JsonNode.Parse(patchJson) as JsonObject;
        }
        catch (JsonException ex)
        {
            return $"The patch is not valid JSON: {ex.Message}";
        }

        if (patch is null)
        {
            return "The patch must be a JSON object";
        }

        foreach (var (key, value) in patch)
        {
            switch (key)
            {
                case "refreshIntervalMinutes" when value is JsonValue v && v.TryGetValue<int>(out var minutes) && minutes is >= 1 and <= 60:
                case "widgetStyle" when value is JsonValue s && s.TryGetValue<string>(out var style) && style is "Bars" or "Rings":
                    break;
                case "refreshIntervalMinutes" or "widgetStyle":
                    return $"The value of {key} is not valid";
                default:
                    return $"Unknown setting {key}";
            }
        }

        foreach (var (key, value) in patch)
        {
            settings[key] = value?.DeepClone();
        }

        return null;
    }
}
