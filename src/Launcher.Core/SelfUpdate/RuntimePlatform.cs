namespace Launcher.Core.SelfUpdate;

/// <summary>
/// Maps the current OS to the runtime identifier used as a key in
/// <see cref="LauncherManifest.Files"/>. Only x64 builds are produced.
/// </summary>
public static class RuntimePlatform
{
    /// <summary>.NET runtime id of 64-bit Windows.</summary>
    public const string Windows64 = "win-x64";
    /// <summary>.NET runtime id of 64-bit Linux.</summary>
    public const string Linux64 = "linux-x64";

    /// <summary>Runtime id for the given platform.</summary>
    public static string RidFor(bool isWindows) => isWindows ? Windows64 : Linux64;

    /// <summary>Runtime id of the machine the launcher runs on.</summary>
    public static string Current() => RidFor(OperatingSystem.IsWindows());
}
