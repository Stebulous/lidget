using System.Diagnostics;

namespace Lidget.Daemon.Setup;

/// <summary>Runs a program and returns its exit code and its output.</summary>
public interface ICommandRunner
{
    (int ExitCode, string Output) Run(string program, params string[] args);
}

public sealed class ProcessCommandRunner : ICommandRunner
{
    public (int ExitCode, string Output) Run(string program, params string[] args)
    {
        var start = new ProcessStartInfo(program)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var arg in args)
        {
            start.ArgumentList.Add(arg);
        }

        try
        {
            using var process = Process.Start(start)!;
            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();
            process.WaitForExit();
            return (process.ExitCode, (output.Result + error.Result).Trim());
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            return (127, $"Could not start {program}: {ex.Message}");
        }
    }
}

/// <summary>
/// <c>lidget setup</c> and <c>lidget remove</c> (Linux plan decision L10). Setup installs the widget, writes the
/// systemd unit, the D-Bus activation file, and a hidden desktop entry, and starts the service. A second setup
/// changes only the files that are different, for example after the AppImage moved. Remove keeps the data folder.
/// </summary>
public sealed class Installer(SetupPaths paths, ICommandRunner commands, TextWriter output)
{
    /// <summary>The program that the unit starts: the AppImage when Lidget runs from one, or else this binary.</summary>
    public static string CurrentExecutable() =>
        Environment.GetEnvironmentVariable("APPIMAGE") is { Length: > 0 } appImage
            ? appImage
            : Environment.ProcessPath ?? throw new InvalidOperationException("The path of the Lidget binary is not known");

    public int Setup(string executable, IReadOnlyList<(string Path, byte[] Content)> plasmoid)
    {
        if (!SyncWidget(plasmoid, installIfMissing: true))
        {
            return 1;
        }

        SyncIcon(installIfMissing: true);

        var unitChanged = WriteIfChanged(paths.Unit, SetupFiles.Unit(executable), "systemd unit");
        if (WriteIfChanged(paths.DBusService, SetupFiles.DBusService(executable), "D-Bus activation file"))
        {
            ReloadBus();
        }

        WriteIfChanged(paths.DesktopEntry, SetupFiles.DesktopEntry(executable), "desktop entry");

        if (unitChanged && !Systemctl("daemon-reload"))
        {
            return 1;
        }

        if (commands.Run("systemctl", "--user", "is-enabled", "--quiet", SetupPaths.UnitName).ExitCode != 0)
        {
            if (!Systemctl("enable", SetupPaths.UnitName))
            {
                return 1;
            }

            output.WriteLine("Enabled lidget.service. It starts with the Plasma session.");
        }

        var active = commands.Run("systemctl", "--user", "is-active", "--quiet", SetupPaths.UnitName).ExitCode == 0;
        if (!active || unitChanged)
        {
            if (!Systemctl(active ? "restart" : "start", SetupPaths.UnitName))
            {
                return 1;
            }

            output.WriteLine(active ? "Restarted lidget.service." : "Started lidget.service.");
        }

        output.WriteLine();
        output.WriteLine("Lidget is set up. To show it in a panel: right-click the panel, select \"Add or Manage Widgets\", and drag Lidget to the panel.");
        return 0;
    }

    public int Remove()
    {
        if (File.Exists(paths.Unit))
        {
            Systemctl("disable", "--now", SetupPaths.UnitName);
        }

        var removed = false;
        foreach (var (path, what) in new[] { (paths.Unit, "systemd unit"), (paths.DBusService, "D-Bus activation file"), (paths.DesktopEntry, "desktop entry"), (paths.Icon, "icon") })
        {
            if (File.Exists(path))
            {
                File.Delete(path);
                output.WriteLine($"Removed the {what}: {path}");
                removed = true;
            }
        }

        if (removed)
        {
            Systemctl("daemon-reload");
            ReloadBus();
        }

        if (Directory.Exists(paths.Plasmoid))
        {
            RemoveWidgetsFromPanels();
            var (code, text) = commands.Run("kpackagetool6", "--type", "Plasma/Applet", "--remove", SetupPaths.PlasmoidId);
            output.WriteLine(code == 0 ? "Removed the Plasma widget." : $"Could not remove the Plasma widget: {text}");
        }

        output.WriteLine($"Lidget is removed. The data folder stays: {Lidget.Core.AppInfo.DataDirectory}");
        return 0;
    }

    /// <summary>
    /// Installs or upgrades the widget when the installed files are different from the files in the binary.
    /// The service calls it at start with <paramref name="installIfMissing"/> false, so that an update brings a new widget.
    /// </summary>
    public bool SyncWidget(IReadOnlyList<(string Path, byte[] Content)> plasmoid, bool installIfMissing)
    {
        var installed = Directory.Exists(paths.Plasmoid);
        if (PlasmoidPackage.IsInstalled(plasmoid, paths.Plasmoid) || (!installed && !installIfMissing))
        {
            return true;
        }

        var folder = PlasmoidPackage.Extract(plasmoid, Path.GetTempPath());
        try
        {
            var (code, text) = commands.Run("kpackagetool6", "--type", "Plasma/Applet", installed ? "--upgrade" : "--install", folder);
            if (code != 0)
            {
                output.WriteLine($"Could not install the Plasma widget with kpackagetool6: {text}");
                return false;
            }

            output.WriteLine(installed
                ? "Upgraded the Plasma widget. Plasma shows the new version after you sign in again."
                : "Installed the Plasma widget.");
            return true;
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>
    /// Writes the icon from the binary. The service calls it at start with <paramref name="installIfMissing"/> false:
    /// it then writes the icon only when the widget is installed, so that an update from a version without the icon adds it.
    /// </summary>
    public void SyncIcon(bool installIfMissing)
    {
        if (installIfMissing || Directory.Exists(paths.Plasmoid))
        {
            WriteIfChanged(paths.Icon, PlasmoidPackage.Icon(), "icon");
        }
    }

    private bool WriteIfChanged(string path, string content, string what)
    {
        if (File.Exists(path) && File.ReadAllText(path) == content)
        {
            return false;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
        output.WriteLine($"Wrote the {what}: {path}");
        return true;
    }

    private bool Systemctl(params string[] args)
    {
        var (code, text) = commands.Run("systemctl", ["--user", .. args]);
        if (code != 0)
        {
            output.WriteLine($"systemctl --user {string.Join(' ', args)} failed: {text}");
        }

        return code == 0;
    }

    /// <summary>Tells the session bus to read the activation files again. dbus-broker does not watch the folder.</summary>
    private void ReloadBus()
    {
        var (code, text) = commands.Run("busctl", "--user", "call", "org.freedesktop.DBus", "/org/freedesktop/DBus", "org.freedesktop.DBus", "ReloadConfig");
        if (code != 0)
        {
            output.WriteLine($"Could not reload the session bus. The bus starts Lidget on request after you sign in again: {text}");
        }
    }

    /// <summary>Removes the Lidget widget from each panel, so that Plasma does not show a broken item.</summary>
    private void RemoveWidgetsFromPanels()
    {
        const string script = $$"""
            panels().forEach(function (panel) {
                panel.widgets("{{SetupPaths.PlasmoidId}}").forEach(function (widget) { widget.remove(); });
            });
            """;
        commands.Run("qdbus6", "org.kde.plasmashell", "/PlasmaShell", "org.kde.PlasmaShell.evaluateScript", script);
    }
}
