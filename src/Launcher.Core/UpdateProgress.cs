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
public sealed record UpdateProgress(
    UpdatePhase Phase,
    string? CurrentFile,
    int FilesCompleted,
    int FilesTotal,
    long BytesCompleted,
    long BytesTotal);
