using System.Windows.Input;

namespace Launcher.App;

/// <summary>Minimal <see cref="ICommand"/> backed by delegates, used by every launcher button.</summary>
public sealed class RelayCommand : ICommand
{
    private readonly Action _execute;
    private readonly Func<bool>? _canExecute;

    /// <summary>Creates a command that runs <paramref name="execute"/>.</summary>
    /// <param name="execute">Action run when the button is clicked.</param>
    /// <param name="canExecute">Whether the button is enabled; null means always enabled.</param>
    public RelayCommand(Action execute, Func<bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    /// <summary>Raised by <see cref="RaiseCanExecuteChanged"/> so bound buttons re-query their enabled state.</summary>
    public event EventHandler? CanExecuteChanged;

    /// <summary>Returns whether the bound button should be enabled.</summary>
    public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;

    /// <summary>Runs the action; the parameter is unused.</summary>
    public void Execute(object? parameter) => _execute();

    /// <summary>Call after the state behind <c>canExecute</c> changed, to refresh the button.</summary>
    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
