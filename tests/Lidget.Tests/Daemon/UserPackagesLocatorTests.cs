using Lidget.Daemon.Updates;

namespace Lidget.Tests.Daemon;

public class UserPackagesLocatorTests
{
    [Fact]
    public void OnlyTheUserCanOpenTheUpdateFolder()
    {
        // The folder has Unix permissions, so Windows has nothing to test.
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var dir = new TempDirectory();

        var folder = UserPackagesLocator.CreateFolder(dir.File("cache"));

        Assert.Equal(Path.Combine(dir.File("cache"), "Lidget", "packages"), folder);
        const UnixFileMode userOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
        Assert.Equal(userOnly, File.GetUnixFileMode(folder));
        Assert.Equal(userOnly, File.GetUnixFileMode(Path.GetDirectoryName(folder)!));
    }
}
