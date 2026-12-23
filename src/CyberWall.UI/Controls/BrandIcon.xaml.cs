using UserControl = System.Windows.Controls.UserControl;

namespace CyberWall.UI.Controls;

/// <summary>
/// Vector CyberWall mark bound to the calibrated <c>BrandIcon*Brush</c> resources.
/// Brushes are supplied by <see cref="Services.ThemeManager"/> on the application or host
/// dictionary so local resources never shadow runtime theme or tint updates.
/// </summary>
public partial class BrandIcon : UserControl
{
    public BrandIcon()
    {
        InitializeComponent();
    }
}
