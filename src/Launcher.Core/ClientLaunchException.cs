namespace Launcher.Core;

/// <summary>Raised when the game client could not be started.</summary>
public sealed class ClientLaunchException : Exception
{
    /// <summary>Creates the exception with a player-readable message.</summary>
    public ClientLaunchException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception, keeping the OS error that caused it.</summary>
    public ClientLaunchException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
