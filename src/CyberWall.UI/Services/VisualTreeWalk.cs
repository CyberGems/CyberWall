using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace CyberWall.UI.Services;

/// <summary>
/// Walks parent links across both visual and content elements so event handlers
/// receiving inline <see cref="ContentElement"/> sources (such as a <c>Run</c> inside
/// a <c>TextBlock</c>) never throw from <see cref="VisualTreeHelper.GetParent"/>.
/// </summary>
internal static class VisualTreeWalk
{
    public static DependencyObject? GetParent(DependencyObject? node) => node switch
    {
        null => null,
        Visual or Visual3D => VisualTreeHelper.GetParent(node),
        ContentElement content => ContentOperations.GetParent(content) ?? LogicalTreeHelper.GetParent(content),
        _ => LogicalTreeHelper.GetParent(node),
    };
}
