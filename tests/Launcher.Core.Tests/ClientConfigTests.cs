using System.Text;
using Launcher.Core;

namespace Launcher.Core.Tests;

/// <summary>Editing config.ini: managed keys change, every other byte (encoding, line endings, server settings) survives.</summary>
public sealed class ClientConfigTests : IDisposable
{
    private const string Sample =
        "[LOGIN]\n" +
        "RememberMe=0\n" +
        "Language=Eng\n" +
        "EncryptedUsername=\n" +
        "EncryptedPassword=\n" +
        "[Window]\n" +
        "Width=1024\n" +
        "Height=768\n" +
        "Windowed=1\n" +
        "[Audio]\n" +
        "SoundVolume=5\n" +
        "MusicVolume=5\n" +
        "[CONNECTION SETTINGS]\n" +
        "ServerIP=127.127.127.127\n" +
        "ServerPort=44406\n";

    private readonly string _dir = Directory.CreateTempSubdirectory("config-test-").FullName;

    /// <summary>Removes the temporary client directory.</summary>
    public void Dispose() => Directory.Delete(_dir, recursive: true);

    [Fact]
    public void Read_ReturnsDefaults_WhenFileMissing()
    {
        var settings = new ClientConfig(_dir).Read();

        Assert.Equal(ClientSettings.Default, settings);
    }

    [Fact]
    public void Read_ParsesExistingValues()
    {
        WriteConfig(Sample.Replace("Width=1024", "Width=1920").Replace("Height=768", "Height=1080")
            .Replace("Windowed=1", "Windowed=0").Replace("SoundVolume=5", "SoundVolume=3"));

        var settings = new ClientConfig(_dir).Read();

        Assert.Equal(new ClientSettings(1920, 1080, false, 3, 5), settings);
    }

    [Fact]
    public void Read_ClampsOutOfRangeVolume()
    {
        WriteConfig(Sample.Replace("SoundVolume=5", "SoundVolume=99").Replace("MusicVolume=5", "MusicVolume=-4"));

        var settings = new ClientConfig(_dir).Read();

        Assert.Equal(ClientSettings.MaxVolume, settings.SoundVolume);
        Assert.Equal(ClientSettings.MinVolume, settings.MusicVolume);
    }

    [Fact]
    public void Write_UpdatesManagedKeys_AndLeavesEverythingElseUntouched()
    {
        WriteConfig(Sample);

        new ClientConfig(_dir).Write(new ClientSettings(1920, 1080, false, 8, 2));

        var text = ReadConfig();
        Assert.Contains("Width=1920", text);
        Assert.Contains("Height=1080", text);
        Assert.Contains("Windowed=0", text);
        Assert.Contains("SoundVolume=8", text);
        Assert.Contains("MusicVolume=2", text);
        // Untouched: connection + login survive verbatim.
        Assert.Contains("ServerIP=127.127.127.127", text);
        Assert.Contains("ServerPort=44406", text);
        Assert.Contains("Language=Eng", text);
    }

    [Fact]
    public void Write_DoesNotDuplicateKeysOrSections()
    {
        WriteConfig(Sample);

        new ClientConfig(_dir).Write(new ClientSettings(800, 600, true, 5, 5));

        var text = ReadConfig();
        Assert.Equal(1, Occurrences(text, "[Window]"));
        Assert.Equal(1, Occurrences(text, "[Audio]"));
        Assert.Equal(1, Occurrences(text, "Width="));
        Assert.Equal(1, Occurrences(text, "SoundVolume="));
    }

    [Fact]
    public void Write_RoundTripsValues()
    {
        WriteConfig(Sample);
        var config = new ClientConfig(_dir);
        var expected = new ClientSettings(1680, 1050, false, 0, 10);

        config.Write(expected);

        Assert.Equal(expected, config.Read());
    }

    [Fact]
    public void Write_AddsMissingSectionsAndKeys()
    {
        WriteConfig("[LOGIN]\nLanguage=Eng\n");

        new ClientConfig(_dir).Write(new ClientSettings(1280, 720, true, 7, 4));
        var settings = new ClientConfig(_dir).Read();

        Assert.Equal(new ClientSettings(1280, 720, true, 7, 4), settings);
        Assert.Contains("Language=Eng", ReadConfig()); // existing content kept
    }

    [Fact]
    public void Write_PreservesNonAsciiBytes_AndAddsNoBom()
    {
        // A non-ASCII byte (0xE9 = 'é' in Latin1) in an untouched field must survive.
        var bytes = Encoding.Latin1.GetBytes(Sample.Replace("EncryptedUsername=", "EncryptedUsername=café"));
        File.WriteAllBytes(ConfigPath, bytes);

        new ClientConfig(_dir).Write(new ClientSettings(1024, 768, true, 6, 6));

        var written = File.ReadAllBytes(ConfigPath);
        Assert.NotEqual(0xEF, written[0]); // no UTF-8 BOM
        Assert.NotEqual(0xFF, written[0]); // no UTF-16 BOM
        Assert.Contains((byte)0xE9, written); // the original byte is still there, unchanged
    }

    /// <summary>The template of a client that uses the user folder, with a real server address.</summary>
    private const string Template =
        "[Client]\n" +
        "Name=WindMU\n" +
        "[Window]\n" +
        "Width=1920\n" +
        "Height=1080\n" +
        "Mode=Windowed\n" +
        "[Audio]\n" +
        "SoundVolume=5\n" +
        "MusicVolume=5\n" +
        "[CONNECTION SETTINGS]\n" +
        "ServerIP=game.example.com\n" +
        "ServerPort=44406\n";

    [Fact]
    public void Write_OnCleanInstall_StartsFromTemplateInUserFolder()
    {
        WriteTemplate(Template);
        var config = UserFolderConfig();

        config.Write(new ClientSettings(1280, 720, true, 7, 4));

        var text = File.ReadAllText(UserConfigPath);
        Assert.Contains("ServerIP=game.example.com", text);
        Assert.Contains("Width=1280", text);
        Assert.False(File.Exists(ConfigPath)); // nothing the client would copy instead
    }

    [Fact]
    public void Write_BeforeFirstUpdate_WaitsAndLandsInUserFolderAfterIt()
    {
        var config = UserFolderConfig();
        var chosen = new ClientSettings(1280, 720, false, 7, 4);

        config.Write(chosen);
        Assert.False(File.Exists(ConfigPath));
        Assert.Equal(chosen, config.Read());

        WriteTemplate(Template); // the update delivers the client
        config.ApplyAfterUpdate();

        Assert.False(File.Exists(ConfigPath));
        var text = File.ReadAllText(UserConfigPath);
        Assert.Contains("ServerIP=game.example.com", text);
        Assert.Contains("Mode=Fullscreen", text);
        Assert.Equal(chosen, config.Read());
    }

    [Fact]
    public void ApplyAfterUpdate_RemovesOldConfig_WhenTemplateNamesRealServer()
    {
        WriteConfig(Sample);
        WriteTemplate(Template);

        UserFolderConfig().ApplyAfterUpdate();

        Assert.False(File.Exists(ConfigPath));
    }

    [Theory]
    [InlineData("localhost")]
    [InlineData("127.127.127.127")]
    [InlineData("")]
    public void ApplyAfterUpdate_KeepsOldConfig_WhenTemplateHasNoRealServer(string address)
    {
        WriteConfig(Sample);
        WriteTemplate(Template.Replace("game.example.com", address));

        UserFolderConfig().ApplyAfterUpdate();

        Assert.True(File.Exists(ConfigPath));
    }

    [Fact]
    public void ApplyAfterUpdate_KeepsOldConfig_ForClientWithoutUserFolder()
    {
        WriteConfig(Sample);
        WriteTemplate(Template.Replace("[Client]\nName=WindMU\n", string.Empty));

        UserFolderConfig().ApplyAfterUpdate();

        Assert.True(File.Exists(ConfigPath));
    }

    [Fact]
    public void ApplyAfterUpdate_ReappliesValuesSavedIntoOldConfig()
    {
        WriteConfig(Sample);
        WriteTemplate(Template);
        var config = UserFolderConfig();
        var chosen = new ClientSettings(1600, 900, true, 2, 3);

        config.Write(chosen); // lands in the old file, which the update then removes
        config.ApplyAfterUpdate();

        Assert.False(File.Exists(ConfigPath));
        Assert.Equal(chosen, config.Read());
        Assert.Contains("ServerIP=game.example.com", File.ReadAllText(UserConfigPath));
    }

    [Fact]
    public void Read_PrefersUserFile_OverTemplate()
    {
        WriteTemplate(Template);
        Directory.CreateDirectory(UserFolder);
        File.WriteAllText(UserConfigPath, Template.Replace("Width=1920", "Width=800"));

        Assert.Equal(800, UserFolderConfig().Read().Width);
    }

    [Fact]
    public void Write_KeepsBorderless_WhenNotWindowed()
    {
        Directory.CreateDirectory(UserFolder);
        File.WriteAllText(UserConfigPath, Template.Replace("Mode=Windowed", "Mode=borderless"));
        var config = UserFolderConfig();
        config.ApplyAfterUpdate();

        config.Write(config.Read() with { Width = 1600 });

        var text = File.ReadAllText(UserConfigPath);
        Assert.Contains("Mode=Borderless", text);
        Assert.DoesNotContain("Windowed=", text);
    }

    /// <summary>The player's user folder, separate from the client root.</summary>
    private string UserFolder => Path.Combine(_dir, "profile", "WindMU");

    /// <summary>config.ini inside the user folder.</summary>
    private string UserConfigPath => Path.Combine(UserFolder, ClientConfig.FileName);

    /// <summary>A config object that uses the separate user folder.</summary>
    private ClientConfig UserFolderConfig() => new(_dir, () => UserFolder);

    /// <summary>Puts config.ini.template in the client root.</summary>
    private void WriteTemplate(string content) =>
        File.WriteAllText(Path.Combine(_dir, ClientConfig.TemplateFileName), content);

    /// <summary>config.ini inside the temporary client directory.</summary>
    private string ConfigPath => Path.Combine(_dir, ClientConfig.FileName);

    /// <summary>Writes raw bytes (Latin-1), so tests control the exact encoding on disk.</summary>
    private void WriteConfig(string content) => File.WriteAllBytes(ConfigPath, Encoding.Latin1.GetBytes(content));

    /// <summary>Reads the file back byte for byte (Latin-1).</summary>
    private string ReadConfig() => Encoding.Latin1.GetString(File.ReadAllBytes(ConfigPath));

    /// <summary>Counts non-overlapping occurrences, to catch duplicated keys.</summary>
    private static int Occurrences(string haystack, string needle)
    {
        var count = 0;
        for (var i = haystack.IndexOf(needle, StringComparison.Ordinal); i >= 0; i = haystack.IndexOf(needle, i + needle.Length, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }
}
