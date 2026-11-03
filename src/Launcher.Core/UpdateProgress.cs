namespace Launcher.Core;

/// <summary>Stage the updater is currently in.</summary>
public enum UpdatePhase
{
    /// <summary>Downloading the patch manifest.</summary>
    FetchingManifest,
    /// <summary>Comparing local files with the manifest.</summary>
    CheckingFiles,
    /// <summary>Downloading missing or changed files.</summary>
    Downloading,
    /// <summary>Deleting files the manifest no longer lists.</summary>
    CleaningUp,
    /// <summary>The update finished.</summary>
    Completed,
}

/// <summary>
/// A snapshot of update progress, reported to the UI. Byte counts are only
/// meaningful during <see cref="UpdatePhase.Downloading"/>; file counts during
/// <see cref="UpdatePhase.CheckingFiles"/>, <see cref="UpdatePhase.Downloading"/> and
/// <see cref="UpdatePhase.CleaningUp"/> (files deleted so far / files to delete).
/// </summary>
/// <param name="Phase">Current stage.</param>
/// <param name="CurrentFile">Manifest path being processed, if any.</param>
/// <param name="FilesCompleted">Files finished in this stage.</param>
/// <param name="FilesTotal">Files in this stage.</param>
/// <param name="BytesCompleted">Bytes downloaded so far.</param>
/// <param name="BytesTotal">Bytes to download in total.</param>
/// <param name="BytesPerSecond">
/// Download speed averaged over the last few seconds (<see cref="TransferRateMeter"/>);
/// 0 while not known yet or outside the download phase.
/// </param>
/// <param name="TimeRemaining">Estimated time to finish the download; null while the speed is unknown.</param>
public sealed record UpdateProgress(
    UpdatePhase Phase,
    string? CurrentFile,
    int FilesCompleted,
    int FilesTotal,
    long BytesCompleted,
    long BytesTotal,
    double BytesPerSecond = 0,
    TimeSpan? TimeRemaining = null);
