using System.Windows;

namespace CyberWall.UI.Controls;

/// <summary>
/// The sizes the shared switch template ships. Only the geometry changes
/// between them; the colours and the states are one template.
/// </summary>
public enum SwitchSize
{
    /// <summary>The hero toggle in the firewall card.</summary>
    Large,
    /// <summary>The switch in the tray menu rows.</summary>
    Menu,
    /// <summary>The switch in the settings page.</summary>
    Compact,
    /// <summary>The row switch inside the rules grids.</summary>
    Mini,
}

/// <summary>
/// Attached geometry for the shared switch template. A <c>CheckBox</c> cannot
/// carry extra properties of its own, and copying the template once per size is
/// how the four switches drifted apart in the first place, so the size travels
/// as one attached value that the template reads through triggers.
/// </summary>
public static class SwitchGeometry
{
    public static readonly DependencyProperty SizeProperty =
        DependencyProperty.RegisterAttached(
            "Size",
            typeof(SwitchSize),
            typeof(SwitchGeometry),
            new FrameworkPropertyMetadata(SwitchSize.Compact, FrameworkPropertyMetadataOptions.AffectsRender));

    public static SwitchSize GetSize(DependencyObject element) =>
        (SwitchSize)element.GetValue(SizeProperty);

    public static void SetSize(DependencyObject element, SwitchSize value) =>
        element.SetValue(SizeProperty, value);
}
