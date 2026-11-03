using Launcher.Core;

namespace Launcher.App.ViewModels;

/// <summary>
/// Backs the in-window settings panel: resolution, windowed mode and the two
/// volume sliders. Reads from and writes to the client's config.ini through
/// <see cref="ClientConfig"/>; touches nothing else in that file.
/// </summary>
public sealed class SettingsViewModel : ViewModelBase
{
    private readonly ClientConfig _config;
    private readonly Action _close;

    private ScreenResolution _resolution = new(ClientSettings.Default.Width, ClientSettings.Default.Height);
    private bool _windowed = ClientSettings.Default.Windowed;
    private int _soundVolume = ClientSettings.Default.SoundVolume;
    private int _musicVolume = ClientSettings.Default.MusicVolume;

    /// <summary>Creates the settings panel model.</summary>
    /// <param name="config">The client's config.ini.</param>
    /// <param name="close">Closes the panel (owned by the main window model).</param>
    public SettingsViewModel(ClientConfig config, Action close)
    {
        _config = config;
        _close = close;
        SaveCommand = new RelayCommand(Save);
        CancelCommand = new RelayCommand(close);
    }

    /// <summary>Resolutions offered in the drop-down.</summary>
    public IReadOnlyList<ScreenResolution> Resolutions => ScreenResolutions.All;

    /// <summary>Lowest value of the volume sliders.</summary>
    public int MinVolume => ClientSettings.MinVolume;

    /// <summary>Highest value of the volume sliders.</summary>
    public int MaxVolume => ClientSettings.MaxVolume;

    /// <summary>Writes the values to config.ini and closes the panel.</summary>
    public RelayCommand SaveCommand { get; }

    /// <summary>Closes the panel without saving.</summary>
    public RelayCommand CancelCommand { get; }

    /// <summary>Selected game resolution.</summary>
    public ScreenResolution Resolution
    {
        get => _resolution;
        set => SetField(ref _resolution, value);
    }

    /// <summary>Run the game in a window instead of full screen.</summary>
    public bool Windowed
    {
        get => _windowed;
        set => SetField(ref _windowed, value);
    }

    /// <summary>Sound effects volume.</summary>
    public int SoundVolume
    {
        get => _soundVolume;
        set => SetField(ref _soundVolume, value);
    }

    /// <summary>Music volume.</summary>
    public int MusicVolume
    {
        get => _musicVolume;
        set => SetField(ref _musicVolume, value);
    }

    /// <summary>Loads the current values from config.ini. Called each time the panel opens.</summary>
    public void Load()
    {
        var current = _config.Read();
        Resolution = ScreenResolutions.All.FirstOrDefault(
            r => r.Width == current.Width && r.Height == current.Height,
            new ScreenResolution(current.Width, current.Height));
        Windowed = current.Windowed;
        SoundVolume = current.SoundVolume;
        MusicVolume = current.MusicVolume;
    }

    /// <summary>Writes the panel values to config.ini and closes the panel.</summary>
    private void Save()
    {
        _config.Write(new ClientSettings(Resolution.Width, Resolution.Height, Windowed, SoundVolume, MusicVolume));
        _close();
    }
}
