using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Launcher.App.ViewModels;

/// <summary>Base class providing change notification for bound view-model properties.</summary>
public abstract class ViewModelBase : INotifyPropertyChanged
{
    /// <summary>Tells bound controls that a property changed.</summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Sets a backing field and raises <see cref="PropertyChanged"/> only if the value changed.</summary>
    /// <returns>True if the value changed.</returns>
    protected bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    /// <summary>Raises <see cref="PropertyChanged"/>; the caller's property name is filled in automatically.</summary>
    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
