using System.Text.Json;

namespace Launcher.Core.SelfUpdate;

/// <summary>Reads and writes <see cref="LauncherManifest"/> as JSON.</summary>
public static class LauncherManifestSerializer
{
    /// <summary>Writes launcher.json (used by build.sh publish).</summary>
    public static string Serialize(LauncherManifest manifest) =>
        JsonSerializer.Serialize(manifest, JsonDefaults.Options);

    /// <summary>Parses launcher.json; null when the JSON is the literal null.</summary>
    public static LauncherManifest? Deserialize(string json) =>
        JsonSerializer.Deserialize<LauncherManifest>(json, JsonDefaults.Options);
}
