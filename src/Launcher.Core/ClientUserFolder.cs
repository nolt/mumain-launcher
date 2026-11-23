namespace Launcher.Core;

/// <summary>
/// The per-user locations the folder calculation depends on. Kept apart from
/// <see cref="ClientUserFolder"/> so the paths can be unit-tested without touching
/// the real environment.
/// </summary>
/// <param name="AppData">Windows roaming application data (<c>%APPDATA%</c>).</param>
/// <param name="Home">The player's home directory.</param>
/// <param name="XdgDataHome"><c>XDG_DATA_HOME</c>, when set.</param>
/// <param name="WinePrefix">The <c>WINEPREFIX</c> the launcher inherited, when set.</param>
/// <param name="UserName">The OS user name, which Wine uses for its profile folder.</param>
public sealed record UserFolderEnvironment(
    string AppData,
    string Home,
    string? XdgDataHome,
    string? WinePrefix,
    string UserName)
{
    /// <summary>Reads the locations of the current process.</summary>
    public static UserFolderEnvironment Current() => new(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        Environment.GetEnvironmentVariable("XDG_DATA_HOME"),
        Environment.GetEnvironmentVariable("WINEPREFIX"),
        Environment.UserName);
}

/// <summary>
/// The folder that holds the player's config.ini, logs, macros and screenshots.
/// The launcher is built for one server, so the folder is a fixed name
/// (<see cref="LauncherConfig.UserFolderName"/>) and the client is told to use it
/// through <see cref="VariableName"/>.
/// </summary>
/// <param name="LocalPath">The folder as the launcher reaches it on this machine.</param>
/// <param name="ClientPath">
/// The same folder as the client sees it. It differs only under Wine, where the
/// client is a Windows program and needs a <c>C:\</c> path.
/// </param>
public sealed record ClientUserFolder(string LocalPath, string ClientPath)
{
    /// <summary>Environment variable the client reads to find its user folder.</summary>
    public const string VariableName = "MU_USER_FOLDER";

    /// <summary>Works out the folder for this platform and client choice.</summary>
    /// <param name="isWindows">True when the launcher runs on Windows.</param>
    /// <param name="linuxConfig">The player's Linux launch settings; ignored on Windows.</param>
    /// <param name="environment">The per-user locations.</param>
    /// <param name="folderName">The folder's name, e.g. <c>MuMain</c>.</param>
    public static ClientUserFolder Resolve(
        bool isWindows,
        LinuxLaunchConfig? linuxConfig,
        UserFolderEnvironment environment,
        string folderName)
    {
        if (isWindows)
        {
            var path = Path.Combine(environment.AppData, folderName);
            return new ClientUserFolder(path, path);
        }

        var config = linuxConfig ?? new LinuxLaunchConfig();
        if (config.Mode == ClientMode.Native)
        {
            var dataHome = string.IsNullOrEmpty(environment.XdgDataHome)
                ? Path.Combine(environment.Home, ".local", "share")
                : environment.XdgDataHome;
            var path = Path.Combine(dataHome, folderName);
            return new ClientUserFolder(path, path);
        }

        // Wine is also the default when no choice is stored, as in ClientLaunchCommand.
        var prefix = config.WinePrefix
            ?? (string.IsNullOrEmpty(environment.WinePrefix) ? Path.Combine(environment.Home, ".wine") : environment.WinePrefix);
        var localPath = Path.Combine(prefix, "drive_c", "users", environment.UserName, "AppData", "Roaming", folderName);
        return new ClientUserFolder(localPath, $@"C:\users\{environment.UserName}\AppData\Roaming\{folderName}");
    }
}
