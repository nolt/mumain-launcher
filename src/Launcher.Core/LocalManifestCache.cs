using System.Text.Json;

namespace Launcher.Core;

/// <summary>
/// Remembers the hash of each local file together with the size and last-write
/// time it had when hashed. If those still match, the cached hash can be trusted
/// without re-reading the whole file - the slow part when checking 700+ MB.
///
/// For hashing, the cache is an optimization only: a missing, stale or corrupt
/// entry simply causes the file to be hashed again. Its keys also record which
/// files the launcher installed, which <see cref="ObsoleteFilePruner"/> uses to
/// delete files a newer manifest dropped; a lost cache only means no clean-up.
/// </summary>
public sealed class LocalManifestCache
{
    /// <summary>One cached file: the hash, plus the size and timestamp it was hashed at.</summary>
    public sealed record Entry(long Size, DateTime LastWriteUtc, string Hash);

    private const string CacheFileName = "local-state.json";

    private readonly string _cacheFilePath;
    private readonly Dictionary<string, Entry> _entries;

    /// <summary>Wraps the entries read from (and later saved to) <paramref name="cacheFilePath"/>.</summary>
    private LocalManifestCache(string cacheFilePath, Dictionary<string, Entry> entries)
    {
        _cacheFilePath = cacheFilePath;
        _entries = entries;
    }

    /// <summary>Reads local-state.json from the client directory; missing or corrupt means an empty cache.</summary>
    public static LocalManifestCache Load(string clientDirectory)
    {
        var path = Path.Combine(clientDirectory, CacheFileName);
        return new LocalManifestCache(path, ReadEntries(path));
    }

    /// <summary>Looks up the cached hash of a client-relative path.</summary>
    public bool TryGet(string relativePath, out Entry entry) =>
        _entries.TryGetValue(relativePath, out entry!);

    /// <summary>Records (or replaces) the hash of a file.</summary>
    public void Set(string relativePath, Entry entry) => _entries[relativePath] = entry;

    /// <summary>Forgets a file, e.g. after <see cref="ObsoleteFilePruner"/> deleted it.</summary>
    public void Remove(string relativePath) => _entries.Remove(relativePath);

    /// <summary>
    /// Every client-relative path the launcher has tracked, including paths from
    /// older manifests - the candidates for <see cref="ObsoleteFilePruner"/>.
    /// </summary>
    public IReadOnlyCollection<string> Paths => _entries.Keys;

    /// <summary>Writes the cache back to local-state.json.</summary>
    public async Task SaveAsync(CancellationToken cancellationToken = default)
    {
        var json = JsonSerializer.Serialize(_entries);
        await File.WriteAllTextAsync(_cacheFilePath, json, cancellationToken);
    }

    /// <summary>Parses the cache file, tolerating a missing or corrupt one.</summary>
    private static Dictionary<string, Entry> ReadEntries(string path)
    {
        if (!File.Exists(path))
        {
            return Empty();
        }

        try
        {
            var json = File.ReadAllText(path);
            var entries = JsonSerializer.Deserialize<Dictionary<string, Entry>>(json);
            return entries is null ? Empty() : new Dictionary<string, Entry>(entries, StringComparer.Ordinal);
        }
        catch (JsonException)
        {
            // A corrupt cache is harmless: treat it as empty and rebuild.
            return Empty();
        }
    }

    /// <summary>Paths are case-sensitive keys, exactly as written in the manifest.</summary>
    private static Dictionary<string, Entry> Empty() => new(StringComparer.Ordinal);
}
