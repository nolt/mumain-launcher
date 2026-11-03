using System.Reflection;
using Launcher.Core;

namespace Launcher.App.ViewModels;

/// <summary>
/// Backs the About panel (launcher version) and its Licenses list: the launcher's
/// own LICENSE, then every third-party one, both embedded in the binary.
/// </summary>
public sealed class AboutViewModel : ViewModelBase
{
    private IReadOnlyList<LicenseParagraph> _paragraphs = [];
    private bool _isLicensesShown;

    /// <summary>Creates the About panel model.</summary>
    /// <param name="version">Launcher version shown in the panel.</param>
    /// <param name="close">Closes the panel (owned by the main window model).</param>
    public AboutViewModel(string version, Action close)
    {
        Version = version;
        CloseCommand = new RelayCommand(close);
        ShowLicensesCommand = new RelayCommand(ShowLicenses);
        HideLicensesCommand = new RelayCommand(() => IsLicensesShown = false);
    }

    /// <summary>Launcher version shown in the panel.</summary>
    public string Version { get; }

    /// <summary>Closes the About panel.</summary>
    public RelayCommand CloseCommand { get; }

    /// <summary>Switches the panel to the license list.</summary>
    public RelayCommand ShowLicensesCommand { get; }

    /// <summary>Goes back from the license list to the About view.</summary>
    public RelayCommand HideLicensesCommand { get; }

    /// <summary>True while the license list is shown instead of the About view.</summary>
    public bool IsLicensesShown
    {
        get => _isLicensesShown;
        private set => SetField(ref _isLicensesShown, value);
    }

    /// <summary>License texts split into paragraphs for display; loaded on first open.</summary>
    public IReadOnlyList<LicenseParagraph> Paragraphs
    {
        get => _paragraphs;
        private set => SetField(ref _paragraphs, value);
    }

    /// <summary>Opens on the About panel, not on the list left open last time.</summary>
    public void Reset() => IsLicensesShown = false;

    /// <summary>Shows the license list, loading the texts on first use.</summary>
    private void ShowLicenses()
    {
        // Read from the embedded resources the first time the list opens.
        if (Paragraphs.Count == 0)
        {
            Paragraphs = LicenseText.Split(Resource("LICENSE"), Resource("THIRD-PARTY-LICENSES.md"));
        }

        IsLicensesShown = true;
    }

    /// <summary>Reads a text file embedded in the launcher binary (LICENSE, THIRD-PARTY-LICENSES.md).</summary>
    private static string Resource(string name)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
