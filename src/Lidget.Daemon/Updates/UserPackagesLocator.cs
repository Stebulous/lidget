using System.Runtime.Versioning;
using Velopack.Locators;
using Velopack.Logging;

namespace Lidget.Daemon.Updates;

/// <summary>
/// Keeps the downloaded updates in the cache folder of the user (Linux plan decision L20). The Velopack default is
/// <c>/var/tmp/velopack/Lidget</c>, which all users of the computer share: only its first user can write there,
/// and a user who makes the folder first can put a package there that another user's Lidget then installs.
/// </summary>
[SupportedOSPlatform("linux")]
public sealed class UserPackagesLocator() : LinuxVelopackLocator(new DefaultProcessImpl(Logger), Logger)
{
    // The update service writes the useful events to the Lidget log.
    private static readonly IVelopackLogger Logger = new NullVelopackLogger();

    private static readonly string Folder = CreateFolder(CacheHome());

    public override string PackagesDir => Folder;

    /// <summary>Makes <c>Lidget/packages</c> in the cache folder. Only the user can open the new folders.</summary>
    internal static string CreateFolder(string cacheHome)
    {
        // The mode applies only to the last folder of a path, so make the two folders separately.
        const UnixFileMode userOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
        var parent = Path.Combine(cacheHome, "Lidget");
        Directory.CreateDirectory(parent, userOnly);
        return Directory.CreateDirectory(Path.Combine(parent, "packages"), userOnly).FullName;
    }

    private static string CacheHome() =>
        Environment.GetEnvironmentVariable("XDG_CACHE_HOME") is { Length: > 0 } cache && Path.IsPathRooted(cache)
            ? cache
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".cache");
}
