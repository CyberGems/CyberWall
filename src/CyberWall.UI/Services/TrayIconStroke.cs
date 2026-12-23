using System.Windows;
using System.Windows.Media;

namespace CyberWall.UI.Services;

/// <summary>
/// Colour for tray row icons in the MenuRowIcon container: SubTextBrush at rest,
/// AccentBrush while the owning row is hovered or its flyout is open. Row icons
/// bind Stroke/Fill to this attached property, so the tint only answers the
/// pointer, like the other tray menus.
/// </summary>
public static class TrayIconStroke
{
    public static readonly DependencyProperty IconStrokeProperty =
        DependencyProperty.RegisterAttached(
            "IconStroke",
            typeof(System.Windows.Media.Brush),
            typeof(TrayIconStroke),
            new PropertyMetadata(
                new DynamicResourceExtension("SubTextBrush")));

    public static void SetIconStroke(DependencyObject element, System.Windows.Media.Brush value) =>
        element.SetValue(IconStrokeProperty, value);

    public static System.Windows.Media.Brush GetIconStroke(DependencyObject element) =>
        (System.Windows.Media.Brush)element.GetValue(IconStrokeProperty);
}
