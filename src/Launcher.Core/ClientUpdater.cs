using System.Diagnostics;

namespace Launcher.Core;

/// <summary>
/// Orchestrates an update: fetch the manifest, work out which files are missing
/// or out of date, download them with verification, delete files the manifest no
/// longer lists, and persist the local cache. This is the single entry point the
/// UI calls.
/// </summary>
/// <remarks>
/// The clean-up runs only after every download succeeded - a failed or cancelled
/// update throws before it - and also when there was nothing to download, so
/// players who are already up to date get the leftovers removed too.
/// </remarks>
public sealed class ClientUpdater
{
    private readonly IPatchSource _source;
    private readonly string _clientDirectory;
    private readonly string? _executableToMark;

    /// <param name="source">Where the manifest and the client files come from.</param>
    /// <param name="clientDirectory">Root of the client installation to update.</param>
    /// <param name="executableToMark">
    /// Relative path of a client executable to mark executable (chmod +x) after the
    /// update, for the native Linux client whose downloaded <c>Main</c> ELF would
    /// otherwise land without the exec bit. Null (Windows / Wine) skips this.
    /// </param>
    public ClientUpdater(IPatchSource source, string clientDirectory, string? executableToMark = null)
    {
        _source = source;
        _clientDirectory = clientDirectory;
        _executableToMark = executableToMark;
    }

    /// <summary>Runs one full update of the client directory.</summary>
    /// <param name="progress">Receives phase and counter updates for the UI; optional.</param>
    /// <param name="cancellationToken">Stops the update, e.g. when the window closes.</param>
    /// <returns>The applied version and how many files were downloaded and removed.</returns>
    /// <exception cref="UpdateException">The manifest or a file could not be fetched or verified.</exception>
    public async Task<UpdateResult> UpdateAsync(IProgress<UpdateProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        progress?.Report(new UpdateProgress(UpdatePhase.FetchingManifest, null, 0, 0, 0, 0));
        var manifest = await _source.GetManifestAsync(cancellationToken);

        var cache = LocalManifestCache.Load(_clientDirectory);
        var plan = await BuildPlanAsync(manifest, cache, progress, cancellationToken);

        await DownloadAsync(plan, cache, progress, cancellationToken);
        var removedCount = RemoveObsoleteFiles(manifest, cache, progress, cancellationToken);
        await cache.SaveAsync(cancellationToken);
        MarkExecutable();

        progress?.Report(new UpdateProgress(
            UpdatePhase.Completed, null,
            plan.FilesToDownload.Count, plan.FilesToDownload.Count,
            plan.TotalBytes, plan.TotalBytes));

        return new UpdateResult(manifest.Version, plan.FilesToDownload.Count, removedCount);
    }

    /// <summary>Deletes files the manifest dropped (see <see cref="ObsoleteFilePruner"/>), reporting each one.</summary>
    /// <returns>How many files were removed.</returns>
    private int RemoveObsoleteFiles(Manifest manifest, LocalManifestCache cache, IProgress<UpdateProgress>? progress, CancellationToken cancellationToken)
    {
        var pruner = new ObsoleteFilePruner(_clientDirectory, cache);
        var obsolete = pruner.FindObsoleteFiles(manifest);
        var removedCount = 0;

        for (var i = 0; i < obsolete.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            progress?.Report(new UpdateProgress(UpdatePhase.CleaningUp, obsolete[i], i, obsolete.Count, 0, 0));
            if (pruner.Delete(obsolete[i]))
            {
                removedCount++;
            }
        }

        return removedCount;
    }

    // The native Linux Main is downloaded as a plain file, so it arrives without the
    // exec bit; set 0755 (mirrors the launcher self-update) so it can be started. No-op
    // on Windows/Wine (null target), and File.SetUnixFileMode is unsupported there.
    private void MarkExecutable()
    {
        if (_executableToMark is null || OperatingSystem.IsWindows())
        {
            return;
        }

        var path = Path.Combine(_clientDirectory, _executableToMark.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(path))
        {
            return;
        }

        File.SetUnixFileMode(
            path,
            UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute
            | UnixFileMode.GroupRead | UnixFileMode.GroupExecute
            | UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
    }

    /// <summary>Compares every manifest file with the local copy and lists the ones to download.</summary>
    private async Task<UpdatePlan> BuildPlanAsync(Manifest manifest, LocalManifestCache cache, IProgress<UpdateProgress>? progress, CancellationToken cancellationToken)
    {
        var comparer = new LocalFileComparer(_clientDirectory, cache);
        var toDownload = new List<ManifestFile>();
        long totalBytes = 0;
        var checkedCount = 0;

        foreach (var file in manifest.Files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await comparer.NeedsDownloadAsync(file, cancellationToken))
            {
                toDownload.Add(file);
                totalBytes += file.Size;
            }

            checkedCount++;
            progress?.Report(new UpdateProgress(UpdatePhase.CheckingFiles, file.Path, checkedCount, manifest.Files.Count, 0, 0));
        }

        return new UpdatePlan(toDownload, totalBytes);
    }

    /// <summary>Downloads the planned files one by one, reporting files and bytes done.</summary>
    private async Task DownloadAsync(UpdatePlan plan, LocalManifestCache cache, IProgress<UpdateProgress>? progress, CancellationToken cancellationToken)
    {
        var downloader = new FileDownloader(_source, _clientDirectory);
        var meter = new TransferRateMeter();
        var clock = Stopwatch.StartNew();
        long completedBytes = 0;
        var completedFiles = 0;

        // Every byte report also feeds the speed meter, so the status line can show
        // speed and time left next to the counters.
        UpdateProgress Downloading(string path, long bytesDone)
        {
            meter.Record(clock.Elapsed, bytesDone);
            return new UpdateProgress(
                UpdatePhase.Downloading, path,
                completedFiles, plan.FilesToDownload.Count,
                bytesDone, plan.TotalBytes,
                meter.BytesPerSecond, meter.EstimateRemaining(plan.TotalBytes - bytesDone));
        }

        foreach (var file in plan.FilesToDownload)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var bytesBeforeThisFile = completedBytes;
            var fileProgress = new Progress<long>(current => progress?.Report(Downloading(file.Path, bytesBeforeThisFile + current)));

            await downloader.DownloadAsync(file, fileProgress, cancellationToken);
            RememberDownloaded(file, cache);

            completedBytes += file.Size;
            completedFiles++;
            progress?.Report(Downloading(file.Path, completedBytes));
        }
    }

    // Record a fresh download in the cache straight away. Otherwise the file would
    // only be tracked once the next start re-checks it, and if a newer release
    // dropped it in between, the clean-up would never know it was installed.
    private void RememberDownloaded(ManifestFile file, LocalManifestCache cache)
    {
        var info = new FileInfo(Path.Combine(_clientDirectory, file.Path.Replace('/', Path.DirectorySeparatorChar)));
        cache.Set(file.Path, new LocalManifestCache.Entry(info.Length, info.LastWriteTimeUtc, file.Hash));
    }
}
