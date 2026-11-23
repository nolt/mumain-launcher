using System.Globalization;
using System.IO;

namespace Launcher.Core;

/// <summary>
/// Reads and writes the window/audio settings the launcher manages in the player's
/// config.ini, editing the file in place so everything else - server IP/port, saved
/// login, language - is preserved byte for byte. <see cref="IniDocument"/> keeps the
/// file's encoding and adds no BOM.
/// </summary>
/// <remarks>
/// The client keeps config.ini in the player's user folder and creates it on its
/// first start from a config.ini next to the executable, else from
/// config.ini.template. This class follows the same order, so a value saved before
/// that first start still reaches the game and never replaces the template's server
/// address with an almost empty file. An older client without a template keeps using
/// the config.ini next to it.
/// </remarks>
public sealed class ClientConfig
{
    /// <summary>The client's settings file.</summary>
    public const string FileName = "config.ini";

    /// <summary>The defaults shipped with the client, the source of a new config.ini.</summary>
    public const string TemplateFileName = "config.ini.template";

    private const string WindowSection = "Window";
    private const string AudioSection = "Audio";
    private const string ClientSection = "Client";
    private const string ConnectionSection = "CONNECTION SETTINGS";
    private const string ModeKey = "Mode";
    private const string WindowedKey = "Windowed";
    private const string WindowedMode = "Windowed";
    private const string BorderlessMode = "Borderless";
    private const string FullscreenMode = "Fullscreen";

    private readonly string _clientFilePath;
    private readonly string _templatePath;
    private readonly Func<string> _userFolder;

    // What the panel saved while the client files may still be arriving. The update
    // can remove the old config.ini or deliver the first template, so it is applied again.
    private ClientSettings? _savedBeforeUpdate;
    private bool _updateFinished;

    /// <summary>Points at the config files of one client; none of them has to exist yet.</summary>
    /// <param name="clientDirectory">The client root.</param>
    /// <param name="userFolder">
    /// Gives the player's user folder. Asked on every use, because on Linux it changes
    /// with the native/Wine choice. Defaults to the client root.
    /// </param>
    public ClientConfig(string clientDirectory, Func<string>? userFolder = null)
    {
        _clientFilePath = Path.Combine(clientDirectory, FileName);
        _templatePath = Path.Combine(clientDirectory, TemplateFileName);
        _userFolder = userFolder ?? (() => clientDirectory);
    }

    private string UserFilePath => Path.Combine(_userFolder(), FileName);

    /// <summary>Reads current settings, falling back to client defaults for anything missing.</summary>
    public ClientSettings Read()
    {
        var source = ExistingConfig() ?? (File.Exists(_templatePath) ? _templatePath : null);
        if (source is null)
        {
            return _savedBeforeUpdate ?? ClientSettings.Default;
        }

        var document = IniDocument.Load(source);
        var defaults = ClientSettings.Default;
        return new ClientSettings(
            document.GetInt(WindowSection, "Width", defaults.Width),
            document.GetInt(WindowSection, "Height", defaults.Height),
            ReadWindowed(document, defaults.Windowed),
            ClampVolume(document.GetInt(AudioSection, "SoundVolume", defaults.SoundVolume)),
            ClampVolume(document.GetInt(AudioSection, "MusicVolume", defaults.MusicVolume)));
    }

    /// <summary>
    /// Writes the managed keys, leaving the rest of the file untouched. A missing
    /// config.ini starts as a copy of the template. Before the first update has
    /// delivered either file, the values wait for <see cref="ApplyAfterUpdate"/>.
    /// </summary>
    public void Write(ClientSettings settings)
    {
        if (!_updateFinished)
        {
            _savedBeforeUpdate = settings;
        }

        string target;
        IniDocument document;
        if (ExistingConfig() is { } existing)
        {
            target = existing;
            document = IniDocument.Load(existing);
        }
        else if (File.Exists(_templatePath))
        {
            target = UserFilePath;
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            document = IniDocument.Load(_templatePath);
        }
        else if (_updateFinished)
        {
            // An older client without a template: its config.ini lives next to it.
            target = _clientFilePath;
            document = IniDocument.Empty();
        }
        else
        {
            return;
        }

        document.Set(WindowSection, "Width", Int(settings.Width));
        document.Set(WindowSection, "Height", Int(settings.Height));
        WriteWindowed(document, settings.Windowed);
        document.Set(AudioSection, "SoundVolume", Int(ClampVolume(settings.SoundVolume)));
        document.Set(AudioSection, "MusicVolume", Int(ClampVolume(settings.MusicVolume)));

        // The client treats any existing config.ini as the player's own, so a
        // half-written file must never appear under the real name.
        var temporary = target + ".tmp";
        document.Save(temporary);
        File.Move(temporary, target, overwrite: true);
    }

    /// <summary>
    /// Finishes the config after a successful client update: removes the old
    /// config.ini next to the executable when the template can replace it, then
    /// applies anything saved during the update. Failures never block the game.
    /// </summary>
    public void ApplyAfterUpdate()
    {
        _updateFinished = true;
        try
        {
            if (File.Exists(_clientFilePath) && !IsUserFile(_clientFilePath) && TemplateReplacesClientFile())
            {
                File.Delete(_clientFilePath);
            }

            if (_savedBeforeUpdate is { } saved)
            {
                _savedBeforeUpdate = null;
                Write(saved);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A locked file: the next start tries again.
        }
    }

    /// <summary>The config.ini the client would use now, or null when it would create a new one.</summary>
    private string? ExistingConfig()
    {
        var userFile = UserFilePath;
        if (File.Exists(userFile))
        {
            return userFile;
        }

        return File.Exists(_clientFilePath) ? _clientFilePath : null;
    }

    /// <summary>True when <paramref name="path"/> is the config.ini in the user folder.</summary>
    private bool IsUserFile(string path) =>
        string.Equals(Path.GetFullPath(path), Path.GetFullPath(UserFilePath), StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// True when the old config.ini may go: the template belongs to a client that uses
    /// the user folder (it has a [Client] section) and names a real server. With a
    /// loopback or empty address the old file may be the only copy of the right one.
    /// </summary>
    private bool TemplateReplacesClientFile()
    {
        if (!File.Exists(_templatePath))
        {
            return false;
        }

        var template = IniDocument.Load(_templatePath);
        return template.HasSection(ClientSection)
            && IsRealServer(template.GetString(ConnectionSection, "ServerIP"));
    }

    /// <summary>Rejects an empty address and the loopback defaults of the client's template.</summary>
    private static bool IsRealServer(string? address)
    {
        var host = address?.Trim();
        return !string.IsNullOrEmpty(host)
            && !host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            && !host.StartsWith("127.", StringComparison.Ordinal)
            && host != "::1";
    }

    /// <summary>Reads [Window] Mode, or the Windowed key of an older config.ini without a valid Mode.</summary>
    private static bool ReadWindowed(IniDocument document, bool fallback)
    {
        var mode = KnownMode(document);
        return mode is null
            ? document.GetBool(WindowSection, WindowedKey, fallback)
            : mode == WindowedMode;
    }

    /// <summary>
    /// Writes the windowed choice in the format the file already uses. Leaving a window
    /// keeps Borderless when that was set, because the panel has only one checkbox.
    /// </summary>
    private static void WriteWindowed(IniDocument document, bool windowed)
    {
        if (KnownMode(document) is not { } current)
        {
            document.Set(WindowSection, WindowedKey, windowed ? "1" : "0");
            return;
        }

        var mode = windowed ? WindowedMode : current == BorderlessMode ? BorderlessMode : FullscreenMode;
        document.Set(WindowSection, ModeKey, mode);
    }

    /// <summary>The file's [Window] Mode in its canonical spelling, or null when absent or unknown.</summary>
    private static string? KnownMode(IniDocument document)
    {
        var value = document.GetString(WindowSection, ModeKey)?.Trim();
        foreach (var mode in new[] { WindowedMode, BorderlessMode, FullscreenMode })
        {
            if (mode.Equals(value, StringComparison.OrdinalIgnoreCase))
            {
                return mode;
            }
        }

        return null;
    }

    /// <summary>Writes numbers culture-independently, as the client expects.</summary>
    private static string Int(int value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>Keeps a volume inside the client's 0..10 scale.</summary>
    private static int ClampVolume(int level) => Math.Clamp(level, ClientSettings.MinVolume, ClientSettings.MaxVolume);
}
