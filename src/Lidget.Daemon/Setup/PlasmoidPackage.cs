using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Lidget.Daemon.Setup;

/// <summary>
/// The Plasma widget files in the binary. The build embeds <c>linux/plasmoid</c> with the prefix <c>plasmoid/</c>.
/// The version in <c>metadata.json</c> is the version of the binary, so that the widget and the service always match.
/// </summary>
public static class PlasmoidPackage
{
    private const string Prefix = "plasmoid/";

    /// <summary>Each file of the widget: the path in the package, with <c>/</c>, and the content.</summary>
    public static IReadOnlyList<(string Path, byte[] Content)> Files(Assembly? assembly = null)
    {
        assembly ??= typeof(PlasmoidPackage).Assembly;
        var files = new List<(string, byte[])>();
        foreach (var name in assembly.GetManifestResourceNames())
        {
            var normalized = name.Replace('\\', '/');
            if (!normalized.StartsWith(Prefix, StringComparison.Ordinal))
            {
                continue;
            }

            using var stream = assembly.GetManifestResourceStream(name)!;
            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            var path = normalized[Prefix.Length..];
            files.Add((path, path == "metadata.json" ? StampVersion(buffer.ToArray(), Version(assembly)) : buffer.ToArray()));
        }

        return files;
    }

    /// <summary>The Lidget icon, an SVG document.</summary>
    public static string Icon()
    {
        using var stream = typeof(PlasmoidPackage).Assembly.GetManifestResourceStream("lidget.svg")!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    /// <summary>The version of the binary without the build metadata, for example <c>0.3.0</c>.</summary>
    public static string Version(Assembly assembly) =>
        assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0]
            ?? assembly.GetName().Version?.ToString(3)
            ?? "0.0.0";

    internal static byte[] StampVersion(byte[] metadata, string version)
    {
        var root = JsonNode.Parse(metadata)!.AsObject();
        root["KPlugin"]!["Version"] = version;
        return JsonSerializer.SerializeToUtf8Bytes(root, new JsonSerializerOptions { WriteIndented = true });
    }

    /// <summary>Writes the files to a new folder under <paramref name="parent"/>, and returns the folder.</summary>
    public static string Extract(IEnumerable<(string Path, byte[] Content)> files, string parent)
    {
        var folder = Path.Combine(parent, "lidget-plasmoid-" + Guid.NewGuid().ToString("N"));
        foreach (var (path, content) in files)
        {
            var target = Path.Combine(folder, path);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.WriteAllBytes(target, content);
        }

        return folder;
    }

    /// <summary>Whether <paramref name="installed"/> has the same files as the package, and no other files.</summary>
    public static bool IsInstalled(IEnumerable<(string Path, byte[] Content)> files, string installed)
    {
        if (!Directory.Exists(installed))
        {
            return false;
        }

        var expected = files.ToDictionary(f => f.Path, f => f.Content, StringComparer.Ordinal);
        var actual = Directory.EnumerateFiles(installed, "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(installed, f).Replace('\\', '/'))
            .ToArray();
        return actual.Length == expected.Count
            && actual.All(path => expected.TryGetValue(path, out var content) && File.ReadAllBytes(Path.Combine(installed, path)).AsSpan().SequenceEqual(content));
    }
}
