using System.Net.Http;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Launcher.App.ViewModels;
using Launcher.Core;
using Launcher.Core.SelfUpdate;

namespace Launcher.App;

/// <summary>
/// Avalonia application: loads the XAML resources (theme, branding) and wires the
/// launcher's services into the main window at startup.
/// </summary>
public partial class App : Application
{
    /// <summary>Loads App.axaml, which pulls in the theme and Branding.axaml.</summary>
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    /// <summary>Creates the main window once Avalonia is ready.</summary>
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = CreateMainWindow();
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>
    /// Composition root: builds the patch source, updater, client starter, self-updater
    /// and config access from <see cref="LauncherConfig"/>, and hands them to the window.
    /// </summary>
    private static MainWindow CreateMainWindow()
    {
        var clientDirectory = LauncherConfig.ClientDirectory;
        var httpClient = new HttpClient();
        var isWindows = OperatingSystem.IsWindows();

        // The updater and launcher are built per resolved ClientProfile (native vs Wine),
        // which on Linux may not be known until the player is prompted - so they are
        // late-bound through factories rather than constructed up front. The native
        // Linux client's Main needs its exec bit set after download; Windows/Wine don't.
        Func<ClientProfile, ClientUpdater> updaterFactory = profile => new ClientUpdater(
            new HttpPatchSource(httpClient, profile.ManifestUrl),
            clientDirectory,
            executableToMark: !isWindows && profile.ExecutableName == LauncherConfig.NativeLinuxClientExecutableName
                ? profile.ExecutableName
                : null);
        Func<ClientProfile, ClientLauncher> launcherFactory = profile =>
            new ClientLauncher(clientDirectory, profile.ExecutableName);
        IClientModeStore clientModeStore = new LinuxClientModeStore(clientDirectory);

        var selfUpdater = new LauncherSelfUpdater(
            httpClient,
            LauncherConfig.LauncherManifestUrl,
            LauncherConfig.CurrentLauncherVersion,
            LauncherConfig.CurrentExecutablePath,
            RuntimePlatform.Current());

        // Resolved on each use: on Linux the folder follows the native/Wine choice.
        var clientConfig = new ClientConfig(clientDirectory, () => ClientUserFolder.Resolve(
            isWindows,
            isWindows ? null : LinuxLaunchConfig.Load(clientDirectory),
            UserFolderEnvironment.Current(),
            LauncherConfig.UserFolderName).LocalPath);

        var window = new MainWindow();
        var viewModel = new MainWindowViewModel(
            updaterFactory, launcherFactory, clientModeStore, isWindows,
            selfUpdater, clientConfig,
            LauncherConfig.CurrentLauncherVersion,
            window.Close,
            () => LauncherRestart.RestartTo(LauncherConfig.CurrentExecutablePath));
        window.DataContext = viewModel;
        window.Opened += async (_, _) => await viewModel.StartAsync();
        window.Closing += (_, _) => viewModel.Cancel();
        return window;
    }
}
