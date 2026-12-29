using System.Text;
using System.Text.Json;
using Lidget.Core;
using Lidget.Daemon.Setup;

namespace Lidget.Tests.Daemon;

public class InstallerTests
{
    private static readonly (string Path, byte[] Content)[] Widget =
    [
        ("metadata.json", Encoding.UTF8.GetBytes("{}")),
        ("contents/ui/main.qml", Encoding.UTF8.GetBytes("Item {}")),
    ];

    /// <summary>A fake systemctl and kpackagetool6 that keep the state of the unit and copy the widget.</summary>
    private sealed class FakeCommands(SetupPaths paths) : ICommandRunner
    {
        public List<string> Calls { get; } = [];

        public bool Enabled { get; set; }

        public bool Active { get; set; }

        public (int ExitCode, string Output) Run(string program, params string[] args)
        {
            var line = program + " " + string.Join(' ', args);
            Calls.Add(line);
            switch (args)
            {
                case ["--user", "is-enabled", ..]:
                    return (Enabled ? 0 : 1, string.Empty);
                case ["--user", "is-active", ..]:
                    return (Active ? 0 : 3, string.Empty);
                case ["--user", "enable", ..]:
                    Enabled = true;
                    break;
                case ["--user", "start" or "restart", ..]:
                    Active = true;
                    break;
                case ["--user", "disable", "--now", ..]:
                    Enabled = Active = false;
                    break;
                case ["--type", "Plasma/Applet", "--install" or "--upgrade", var folder]:
                    if (Directory.Exists(paths.Plasmoid))
                    {
                        Directory.Delete(paths.Plasmoid, recursive: true);
                    }

                    CopyFolder(folder, paths.Plasmoid);
                    break;
                case ["--type", "Plasma/Applet", "--remove", _]:
                    Directory.Delete(paths.Plasmoid, recursive: true);
                    break;
            }

            return (0, string.Empty);
        }

        private static void CopyFolder(string from, string to)
        {
            foreach (var file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
            {
                var target = Path.Combine(to, Path.GetRelativePath(from, file));
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(file, target);
            }
        }
    }

    private static (Installer Installer, FakeCommands Commands, SetupPaths Paths) Create(TempDirectory dir)
    {
        var paths = new SetupPaths(dir.File("config"), dir.File("data"));
        var commands = new FakeCommands(paths);
        return (new Installer(paths, commands, TextWriter.Null), commands, paths);
    }

    [Fact]
    public void SetupInstallsTheWidgetWritesTheFilesAndStartsTheService()
    {
        using var dir = new TempDirectory();
        var (installer, commands, paths) = Create(dir);

        Assert.Equal(0, installer.Setup("/opt/Lidget.AppImage", Widget));

        Assert.Contains("ExecStart=/opt/Lidget.AppImage serve", File.ReadAllText(paths.Unit));
        Assert.Contains("ExitType=cgroup", File.ReadAllText(paths.Unit));
        Assert.Contains("KillMode=mixed", File.ReadAllText(paths.Unit));
        Assert.Contains("TimeoutStopSec=10", File.ReadAllText(paths.Unit));
        Assert.StartsWith("<svg", File.ReadAllText(paths.Icon));
        Assert.Contains("RestartForceExitStatus=75", File.ReadAllText(paths.Unit));
        Assert.Contains("SystemdService=lidget.service", File.ReadAllText(paths.DBusService));
        Assert.Contains("NoDisplay=true", File.ReadAllText(paths.DesktopEntry));
        Assert.True(PlasmoidPackage.IsInstalled(Widget, paths.Plasmoid));
        Assert.True(commands.Enabled);
        Assert.True(commands.Active);
        Assert.Contains("systemctl --user daemon-reload", commands.Calls);
        Assert.Contains(commands.Calls, c => c.StartsWith("busctl --user call org.freedesktop.DBus", StringComparison.Ordinal) && c.EndsWith("ReloadConfig", StringComparison.Ordinal));
    }

    [Fact]
    public void ASecondSetupChangesNothing()
    {
        using var dir = new TempDirectory();
        var (installer, commands, paths) = Create(dir);
        installer.Setup("/opt/Lidget.AppImage", Widget);
        var written = File.GetLastWriteTimeUtc(paths.Unit);
        commands.Calls.Clear();

        Assert.Equal(0, installer.Setup("/opt/Lidget.AppImage", Widget));

        Assert.Equal(written, File.GetLastWriteTimeUtc(paths.Unit));
        Assert.Equal(
            ["systemctl --user is-enabled --quiet lidget.service", "systemctl --user is-active --quiet lidget.service"],
            commands.Calls);
    }

    [Fact]
    public void SetupAfterAMoveCorrectsExecStartAndRestarts()
    {
        using var dir = new TempDirectory();
        var (installer, commands, paths) = Create(dir);
        installer.Setup("/opt/Lidget.AppImage", Widget);
        commands.Calls.Clear();

        installer.Setup("/home/user/Apps/My Apps/Lidget.AppImage", Widget);

        Assert.Contains("ExecStart=\"/home/user/Apps/My Apps/Lidget.AppImage\" serve", File.ReadAllText(paths.Unit));
        Assert.Contains("systemctl --user daemon-reload", commands.Calls);
        Assert.Contains("systemctl --user restart lidget.service", commands.Calls);
    }

    [Fact]
    public void SetupUpgradesAChangedWidget()
    {
        using var dir = new TempDirectory();
        var (installer, commands, paths) = Create(dir);
        installer.Setup("/opt/Lidget.AppImage", Widget);
        (string, byte[])[] changed = [Widget[0], ("contents/ui/main.qml", Encoding.UTF8.GetBytes("Item { id: v2 }"))];

        installer.Setup("/opt/Lidget.AppImage", changed);

        Assert.Contains(commands.Calls, c => c.Contains("--upgrade"));
        Assert.True(PlasmoidPackage.IsInstalled(changed, paths.Plasmoid));
    }

    [Fact]
    public void TheServiceDoesNotInstallARemovedWidget()
    {
        using var dir = new TempDirectory();
        var (installer, commands, paths) = Create(dir);

        Assert.True(installer.SyncWidget(Widget, installIfMissing: false));
        installer.SyncIcon(installIfMissing: false);

        Assert.Empty(commands.Calls);
        Assert.False(File.Exists(paths.Icon));
    }

    [Fact]
    public void TheServiceAddsTheIconAfterAnUpdateFromAVersionWithoutIt()
    {
        using var dir = new TempDirectory();
        var (installer, _, paths) = Create(dir);
        installer.Setup("/opt/Lidget.AppImage", Widget);
        File.Delete(paths.Icon);

        installer.SyncIcon(installIfMissing: false);

        Assert.Equal(PlasmoidPackage.Icon(), File.ReadAllText(paths.Icon));
    }

    [Fact]
    public void RemoveKeepsOnlyTheDataFolder()
    {
        using var dir = new TempDirectory();
        var (installer, commands, paths) = Create(dir);
        installer.Setup("/opt/Lidget.AppImage", Widget);
        var data = Directory.CreateDirectory(dir.File("data/LidgetData")).FullName;

        Assert.Equal(0, installer.Remove());

        Assert.False(File.Exists(paths.Unit));
        Assert.False(File.Exists(paths.DBusService));
        Assert.False(File.Exists(paths.DesktopEntry));
        Assert.False(File.Exists(paths.Icon));
        Assert.False(Directory.Exists(paths.Plasmoid));
        Assert.False(commands.Enabled || commands.Active);
        Assert.True(Directory.Exists(data));
    }

    [Theory]
    [InlineData("/opt/Lidget.AppImage", "/opt/Lidget.AppImage")]
    [InlineData("/home/a b/Lidget.AppImage", "\"/home/a b/Lidget.AppImage\"")]
    [InlineData("/home/a\"b/x", "\"/home/a\\\"b/x\"")]
    public void QuotesPathsWithSpaces(string path, string expected) => Assert.Equal(expected, SetupFiles.Quote(path));

    [Fact]
    public void TheBinaryHasTheWidgetWithTheSameVersion()
    {
        var files = PlasmoidPackage.Files(typeof(Installer).Assembly);

        Assert.Contains(files, f => f.Path == "contents/ui/main.qml");
        Assert.Contains(files, f => f.Path == "contents/images/lidget-claude.svg");
        var metadata = JsonDocument.Parse(files.Single(f => f.Path == "metadata.json").Content).RootElement;
        Assert.Equal(SetupPaths.PlasmoidId, metadata.GetProperty("KPlugin").GetProperty("Id").GetString());
        Assert.Equal(Lidget.Daemon.Notifications.DesktopNotifier.Icon, metadata.GetProperty("KPlugin").GetProperty("Icon").GetString());

        // The widget warns when its version and the service version are different, so the binary stamps its version.
        Assert.Equal(PlasmoidPackage.Version(typeof(Installer).Assembly), metadata.GetProperty("KPlugin").GetProperty("Version").GetString());
        Assert.Equal(AppInfoVersion(), PlasmoidPackage.Version(typeof(Installer).Assembly));
    }

    [Fact]
    public void StampsTheVersionAndKeepsTheOtherKeys()
    {
        var stamped = PlasmoidPackage.StampVersion(Encoding.UTF8.GetBytes("""{"KPlugin":{"Id":"x","Version":"0.1.0"},"X-Plasma-API-Minimum-Version":"6.0"}"""), "1.2.3");

        var root = JsonDocument.Parse(stamped).RootElement;
        Assert.Equal("1.2.3", root.GetProperty("KPlugin").GetProperty("Version").GetString());
        Assert.Equal("x", root.GetProperty("KPlugin").GetProperty("Id").GetString());
        Assert.Equal("6.0", root.GetProperty("X-Plasma-API-Minimum-Version").GetString());
    }

    private static string AppInfoVersion()
    {
        var version = typeof(AppInfo).Assembly.GetName().Version!;
        return $"{version.Major}.{version.Minor}.{version.Build}";
    }
}
