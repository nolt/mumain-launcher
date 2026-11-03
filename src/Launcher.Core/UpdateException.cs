namespace Launcher.Core;

/// <summary>
/// Raised when the client cannot be brought up to date: the manifest could not
/// be fetched, a download failed, or a downloaded file failed verification.
/// </summary>
public sealed class UpdateException : Exception
{
    /// <summary>Creates the exception with a description of what failed.</summary>
    public UpdateException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception, keeping the network or I/O error that caused it.</summary>
    public UpdateException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
