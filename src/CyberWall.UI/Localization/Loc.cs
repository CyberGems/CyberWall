using System.ComponentModel;
using CyberWall.Common.I18n;

namespace CyberWall.UI.Localization;

/// <summary>
/// Binding source for text that lives in XAML. Every localizable attribute is
/// written as <c>{Binding [Key], Source={x:Static i18n:Loc.Instance}}</c>, so
/// the value comes from the catalog and is re-evaluated when the language
/// changes, without restarting the window.
/// </summary>
public sealed class Loc : INotifyPropertyChanged
{
    /// <summary>Shared instance referenced by XAML through <c>x:Static</c>.</summary>
    public static Loc Instance { get; } = new();

    private Loc()
    {
    }

    /// <summary>Text of one catalog key in the active language.</summary>
    public string this[string key] => Strings.T(key);

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Re-reads every bound string. WPF subscribes to the "Item[]" notification
    /// for indexer bindings, so raising it invalidates all of them at once.
    /// </summary>
    public void Refresh() =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
}
