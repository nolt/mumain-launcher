using System.ComponentModel;
using System.Diagnostics;

namespace Launcher.Core;

/// <summary>Starts the game client, choosing the right command for the current OS.</summary>
public sealed class ClientLauncher
{
    private readonly string _clientDirectory;
    private readonly string _executableName;

    /// <summary>Prepares to start <paramref name="executableName"/> from <paramref name="clientDirectory"/>.</summary>
    public ClientLauncher(string clientDirectory, string executableName)
    {
        _clientDirectory = clientDirectory;
        _executableName = executableName;
    }

    /// <summary>
    /// Starts the client: directly on Windows and for the native Linux build, through
    /// Wine otherwise (settings from launcher.local.json). Does not wait for it to exit.
    /// </summary>
    /// <exception cref="ClientLaunchException">The executable or Wine could not be started.</exception>
    public void Launch()
    {
        var isWindows = OperatingSystem.IsWindows();
        var linuxConfig = isWindows ? null : LinuxLaunchConfig.Load(_clientDirectory);
        var userFolder = ClientUserFolder.Resolve(
            isWindows, linuxConfig, UserFolderEnvironment.Current(), LauncherConfig.UserFolderName);
        var command = ClientLaunchCommand.Create(
            _clientDirectory, _executableName, isWindows, linuxConfig, userFolder.ClientPath);

        var startInfo = new ProcessStartInfo
        {
            FileName = command.FileName,
            WorkingDirectory = command.WorkingDirectory,
            // Off on every platform: a shell-executed process cannot receive environment variables.
            UseShellExecute = false,
        };

        foreach (var argument in command.Arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        foreach (var (key, value) in command.EnvironmentOverrides)
        {
            startInfo.Environment[key] = value;
        }

        try
        {
            Process.Start(startInfo);
        }
        catch (Win32Exception ex)
        {
            throw new ClientLaunchException(DescribeFailure(command.FileName, isWindows, linuxConfig?.Mode), ex);
        }
    }

    /// <summary>Builds an error message with the most likely fix for this platform and client.</summary>
    private static string DescribeFailure(string fileName, bool isWindows, ClientMode? mode)
    {
        if (isWindows)
        {
            return $"Could not start the client: {fileName}";
        }

        if (mode == ClientMode.Native)
        {
            return $"Could not start the native client '{fileName}'. "
                + "Make sure it is executable and its runtime libraries are installed "
                + "(libturbojpeg0, libglu1-mesa, libglvnd0).";
        }

        return $"Could not start the client through '{fileName}'. "
            + $"Is Wine installed, or set wineCommand in {LinuxLaunchConfig.FileName}?";
    }
}
