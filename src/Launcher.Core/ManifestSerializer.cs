using System.Text.Json;

namespace Launcher.Core;

/// <summary>
/// Reads and writes <see cref="Manifest"/> as JSON, so the generator and the
/// launcher always agree on the wire format.
/// </summary>
public static class ManifestSerializer
{
    /// <summary>Writes the manifest as JSON (camelCase), as published on the patch host.</summary>
    public static string Serialize(Manifest manifest) =>
        JsonSerializer.Serialize(manifest, JsonDefaults.Options);

    /// <summary>Parses a manifest; null when the JSON is the literal null.</summary>
    public static Manifest? Deserialize(string json) =>
        JsonSerializer.Deserialize<Manifest>(json, JsonDefaults.Options);
}
