using Launcher.Core;
using Xunit;

namespace Launcher.Core.Tests;

/// <summary>Where the player's folder is on each platform, and how the client is told about it.</summary>
public class ClientUserFolderTests
{
    private static readonly UserFolderEnvironment Environment = new(
        AppData: "/appdata",
        Home: "/home/gracz",
        XdgDataHome: null,
        WinePrefix: null,
        UserName: "gracz");

    [Fact]
    public void Resolve_OnWindows_UsesAppData_AndIgnoresLinuxMode()
    {
        var folder = ClientUserFolder.Resolve(
            isWindows: true, new LinuxLaunchConfig { Mode = ClientMode.Native }, Environment, "WindMU");

        Assert.Equal(Path.Combine("/appdata", "WindMU"), folder.LocalPath);
        Assert.Equal(folder.LocalPath, folder.ClientPath);
    }

    [Fact]
    public void Resolve_OnLinuxNative_UsesLocalShare()
    {
        var folder = ClientUserFolder.Resolve(
            isWindows: false, new LinuxLaunchConfig { Mode = ClientMode.Native }, Environment, "WindMU");

        Assert.Equal("/home/gracz/.local/share/WindMU", folder.LocalPath);
        Assert.Equal(folder.LocalPath, folder.ClientPath);
    }

    [Fact]
    public void Resolve_OnLinuxNative_HonoursXdgDataHome()
    {
        var folder = ClientUserFolder.Resolve(
            isWindows: false,
            new LinuxLaunchConfig { Mode = ClientMode.Native },
            Environment with { XdgDataHome = "/data" },
            "MuMain");

        Assert.Equal("/data/MuMain", folder.LocalPath);
    }

    [Fact]
    public void Resolve_OnWine_UsesDefaultPrefix_AndGivesClientAWindowsPath()
    {
        var folder = ClientUserFolder.Resolve(
            isWindows: false, new LinuxLaunchConfig { Mode = ClientMode.Wine }, Environment, "WindMU");

        Assert.Equal("/home/gracz/.wine/drive_c/users/gracz/AppData/Roaming/WindMU", folder.LocalPath);
        Assert.Equal(@"C:\users\gracz\AppData\Roaming\WindMU", folder.ClientPath);
    }

    [Fact]
    public void Resolve_OnWine_PrefersConfiguredPrefix_OverInherited()
    {
        var folder = ClientUserFolder.Resolve(
            isWindows: false,
            new LinuxLaunchConfig { Mode = ClientMode.Wine, WinePrefix = "/games/prefix" },
            Environment with { WinePrefix = "/inherited" },
            "WindMU");

        Assert.StartsWith("/games/prefix/drive_c/", folder.LocalPath);
    }

    [Fact]
    public void Resolve_WithoutStoredChoice_UsesWine_LikeTheLaunchCommand()
    {
        var folder = ClientUserFolder.Resolve(isWindows: false, null, Environment with { WinePrefix = "/inherited" }, "WindMU");

        Assert.StartsWith("/inherited/drive_c/", folder.LocalPath);
    }

    [Theory]
    [InlineData(true, null)]
    [InlineData(false, ClientMode.Native)]
    [InlineData(false, ClientMode.Wine)]
    public void LaunchCommand_PassesUserFolderToClient(bool isWindows, ClientMode? mode)
    {
        var command = ClientLaunchCommand.Create(
            "/games/mu", "Main", isWindows, new LinuxLaunchConfig { Mode = mode }, "/profile");

        Assert.Equal("/profile", command.EnvironmentOverrides[ClientUserFolder.VariableName]);
    }

    [Fact]
    public void LaunchCommand_KeepsWinePrefix_NextToUserFolder()
    {
        var command = ClientLaunchCommand.Create(
            "/games/mu", "Main.exe", isWindows: false, new LinuxLaunchConfig { WinePrefix = "/prefix" }, @"C:\profile");

        Assert.Equal("/prefix", command.EnvironmentOverrides["WINEPREFIX"]);
        Assert.Equal(@"C:\profile", command.EnvironmentOverrides[ClientUserFolder.VariableName]);
    }
}
