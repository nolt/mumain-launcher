namespace Launcher.Core;

/// <summary>Outcome of an update run.</summary>
/// <param name="Version">The version reported by the manifest that was applied.</param>
/// <param name="UpdatedFileCount">How many files were downloaded.</param>
/// <param name="RemovedFileCount">How many files the manifest no longer lists were deleted.</param>
public sealed record UpdateResult(string Version, int UpdatedFileCount, int RemovedFileCount = 0)
{
    /// <summary>True when the update changed nothing on disk - no downloads and no deletions.</summary>
    public bool WasUpToDate => UpdatedFileCount == 0 && RemovedFileCount == 0;
}
