using Lidget.Daemon.Bus;
using Lidget.Daemon.Notifications;

namespace Lidget.Daemon.Setup;

/// <summary>The paths that <c>lidget setup</c> writes, from the XDG base directories (Linux plan decision L10).</summary>
public sealed record SetupPaths(string ConfigHome, string DataHome)
{
    public const string UnitName = "lidget.service";

    public const string PlasmoidId = "io.github.stebulous.lidget";

    public string Unit => Path.Combine(ConfigHome, "systemd", "user", UnitName);

    public string DBusService => Path.Combine(DataHome, "dbus-1", "services", LidgetBusObject.BusName + ".service");

    public string DesktopEntry => Path.Combine(DataHome, "applications", DesktopNotifier.DesktopEntry + ".desktop");

    /// <summary>The icon of the widget list, the notifications, and the desktop entry, in the user's icon theme folder.</summary>
    public string Icon => Path.Combine(DataHome, "icons", "hicolor", "scalable", "apps", DesktopNotifier.Icon + ".svg");

    public string Plasmoid => Path.Combine(DataHome, "plasma", "plasmoids", PlasmoidId);

    public static SetupPaths FromEnvironment()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return new SetupPaths(
            Environment.GetEnvironmentVariable("XDG_CONFIG_HOME") is { Length: > 0 } config ? config : Path.Combine(home, ".config"),
            Environment.GetEnvironmentVariable("XDG_DATA_HOME") is { Length: > 0 } data ? data : Path.Combine(home, ".local", "share"));
    }
}

/// <summary>The text of the files that <c>lidget setup</c> writes.</summary>
public static class SetupFiles
{
    /// <summary>
    /// The systemd user unit. <c>Restart=on-failure</c> starts the service again after a crash, not after a stop.
    /// For an update, the service stops with exit code 75. <c>ExitType=cgroup</c> keeps the unit active while the
    /// Velopack updater replaces the AppImage, and <c>RestartForceExitStatus</c> then starts the new version.
    /// <c>codex app-server</c> stops when its input closes, so a crash leaves no process in the group.
    /// <c>KillMode=mixed</c> sends the stop signal only to the service. The FUSE process of the AppImage must serve the
    /// files of the service until it stops, or the service crashes with SIGBUS. It stops itself after the service.
    /// <c>TimeoutStopSec</c> is the limit if <see cref="Service.StopDeadline"/> cannot end the service.
    /// </summary>
    public static string Unit(string executable) => $"""
        [Unit]
        Description=Lidget: AI subscription limits in the Plasma panel
        Documentation={Lidget.Core.AppInfo.RepositoryUrl}
        PartOf=graphical-session.target
        After=graphical-session.target

        [Service]
        Type=exec
        ExitType=cgroup
        KillMode=mixed
        ExecStart={Quote(executable)} serve
        Restart=on-failure
        RestartSec=10
        TimeoutStopSec=10
        SuccessExitStatus={Updates.UpdateService.UpdateExitCode}
        RestartForceExitStatus={Updates.UpdateService.UpdateExitCode}

        [Install]
        WantedBy=graphical-session.target

        """;

    /// <summary>The D-Bus activation file: a call to the bus name starts the systemd unit.</summary>
    public static string DBusService(string executable) => $"""
        [D-BUS Service]
        Name={LidgetBusObject.BusName}
        Exec={Quote(executable)} serve
        SystemdService={SetupPaths.UnitName}

        """;

    /// <summary>A hidden desktop entry, so that the Plasma notification settings show Lidget with its name.</summary>
    public static string DesktopEntry(string executable) => $"""
        [Desktop Entry]
        Type=Application
        Name=Lidget
        Comment=AI subscription limits in the Plasma panel
        Exec={Quote(executable)} serve
        Icon={DesktopNotifier.Icon}
        NoDisplay=true
        X-GNOME-UsesNotifications=true

        """;

    /// <summary>Quotes a path for systemd and desktop files, which split a command line at spaces.</summary>
    public static string Quote(string path) =>
        path.Any(c => char.IsWhiteSpace(c) || c is '"' or '\\' or '\'')
            ? "\"" + path.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\""
            : path;
}
