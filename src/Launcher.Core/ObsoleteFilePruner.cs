namespace Launcher.Core;

/// <summary>
/// Finds and deletes client files that an earlier manifest installed but the
/// current manifest no longer lists, so content dropped from the client does not
/// linger on players' disks.
/// </summary>
/// <remarks>
/// Leftovers are not always harmless: the client discovers some content by scanning
/// its folders (e.g. UI styles), so a file removed from a release would stay
/// selectable - and might break a newer client.
///
/// Only paths recorded in <see cref="LocalManifestCache"/> are candidates. The cache
/// only ever holds paths taken from a manifest, so files the player created
/// (<c>config.ini</c>, screenshots, logs, <c>launcher.local.json</c>) are never
/// touched. Because the cache is never trimmed, it still remembers paths from
/// older manifests, which is what makes the clean-up work for existing players.
///
/// Safety rules: paths that escape the client directory are ignored, a few
/// launcher/player files are protected by name, the running launcher is never
/// deleted, and the whole clean-up is skipped when the manifest looks wrong (empty,
/// or it would remove more files than it keeps). Manifest paths are compared
/// case-insensitively, so a file renamed only in case is never deleted on Windows,
/// where both names point at the same file.
/// </remarks>
public sealed class ObsoleteFilePruner
{
    // Files the launcher or the player owns at the client root. None of them should
    // ever be listed in a manifest, but if one was by mistake, it must survive.
    private static readonly HashSet<string> ProtectedPaths = new(StringComparer.OrdinalIgnoreCase)
    {
        "config.ini",
        "local-state.json",
        "launcher.local.json",
    };

    private readonly string _clientDirectory;
    private readonly string _clientRootWithSeparator;
    private readonly LocalManifestCache _cache;
    private readonly string? _protectedExecutable;

    /// <param name="clientDirectory">Root of the client installation.</param>
    /// <param name="cache">Local cache whose entries are the deletion candidates; deleted files are removed from it.</param>
    /// <param name="protectedExecutable">
    /// Absolute path of a file that must never be deleted - the running launcher.
    /// Defaults to the current process executable.
    /// </param>
    public ObsoleteFilePruner(string clientDirectory, LocalManifestCache cache, string? protectedExecutable = null)
    {
        _clientDirectory = Path.GetFullPath(clientDirectory);
        _clientRootWithSeparator = Path.TrimEndingDirectorySeparator(_clientDirectory) + Path.DirectorySeparatorChar;
        _cache = cache;
        _protectedExecutable = protectedExecutable ?? Environment.ProcessPath;
    }

    /// <summary>
    /// Returns the client-relative paths (with '/' separators) that are safe to
    /// delete: tracked in the cache, absent from <paramref name="manifest"/>, inside
    /// the client directory and not protected. Empty when the manifest looks wrong.
    /// </summary>
    public IReadOnlyList<string> FindObsoleteFiles(Manifest manifest)
    {
        // An empty manifest is a broken release, not "delete the whole client".
        if (manifest.Files.Count == 0)
        {
            return [];
        }

        var current = new HashSet<string>(manifest.Files.Select(f => f.Path), StringComparer.OrdinalIgnoreCase);
        var obsolete = _cache.Paths
            .Where(path => !current.Contains(path) && IsSafeToDelete(path))
            .Order(StringComparer.Ordinal)
            .ToList();

        // Removing more than the release keeps points at a wrong or truncated
        // manifest; leaving leftovers is the safe failure.
        return obsolete.Count > manifest.Files.Count ? [] : obsolete;
    }

    /// <summary>
    /// Deletes one file returned by <see cref="FindObsoleteFiles"/>, drops it from the
    /// cache and removes directories it leaves empty.
    /// </summary>
    /// <returns>
    /// True if the file is gone (deleted now or already missing); false if it could
    /// not be deleted (locked, no permission) - its cache entry then stays, so the
    /// next update tries again.
    /// </returns>
    public bool Delete(string relativePath)
    {
        var fullPath = ToFullPath(relativePath);
        try
        {
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
            else if (Directory.Exists(fullPath))
            {
                // A folder now sits where the file was; it is not ours to remove.
                _cache.Remove(relativePath);
                return false;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }

        _cache.Remove(relativePath);
        RemoveEmptyParents(fullPath);
        return true;
    }

    /// <summary>Rejects odd or escaping paths, protected files and the running launcher.</summary>
    private bool IsSafeToDelete(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath)
            || relativePath.Contains('\\')
            || Path.IsPathRooted(relativePath)
            || relativePath.Split('/').Any(segment => segment is "" or "." or ".."))
        {
            return false;
        }

        if (ProtectedPaths.Contains(relativePath))
        {
            return false;
        }

        var fullPath = ToFullPath(relativePath);
        if (!fullPath.StartsWith(_clientRootWithSeparator, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return _protectedExecutable is null
            || !string.Equals(fullPath, Path.GetFullPath(_protectedExecutable), StringComparison.OrdinalIgnoreCase);
    }

    // Walks up from the deleted file and removes each directory that is now empty,
    // stopping at the client root or the first directory that still has content.
    private void RemoveEmptyParents(string deletedFilePath)
    {
        var directory = Path.GetDirectoryName(deletedFilePath);
        while (directory is not null
               && directory.StartsWith(_clientRootWithSeparator, StringComparison.OrdinalIgnoreCase)
               && Directory.Exists(directory)
               && !Directory.EnumerateFileSystemEntries(directory).Any())
        {
            try
            {
                Directory.Delete(directory);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return;
            }

            directory = Path.GetDirectoryName(directory);
        }
    }

    /// <summary>Absolute, normalised path of a client-relative manifest path.</summary>
    private string ToFullPath(string relativePath) =>
        Path.GetFullPath(Path.Combine(_clientDirectory, relativePath.Replace('/', Path.DirectorySeparatorChar)));
}
