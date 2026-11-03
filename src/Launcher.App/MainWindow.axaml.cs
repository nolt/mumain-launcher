using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Launcher.App;

/// <summary>
/// The launcher's single borderless window. Layout lives in MainWindow.axaml; this
/// code-behind only handles dragging and the custom minimise/close buttons.
/// </summary>
public partial class MainWindow : Window
{
    /// <summary>Builds the window from its XAML.</summary>
    public MainWindow()
    {
        InitializeComponent();
    }

    // Borderless window: drag from the title bar to move it.
    private void OnTitleBarPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            BeginMoveDrag(e);
        }
    }

    /// <summary>Custom minimise button (the window has no system title bar).</summary>
    private void OnMinimise(object? sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    /// <summary>Custom close button.</summary>
    private void OnClose(object? sender, RoutedEventArgs e) => Close();
}
