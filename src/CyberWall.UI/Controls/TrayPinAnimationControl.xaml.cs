using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using UserControl = System.Windows.Controls.UserControl;

namespace CyberWall.UI.Controls;

/// <summary>
/// Animated WPF demonstration of dragging the CyberWall tray icon from the
/// Windows overflow flyout onto the visible taskbar.
/// </summary>
public partial class TrayPinAnimationControl : UserControl
{
    private readonly Storyboard? _storyboard;

    public ImageSource? AppIconSource
    {
        get => AppIcon.Source;
        set => AppIcon.Source = value;
    }

    public TrayPinAnimationControl()
    {
        InitializeComponent();
        _storyboard = Resources["PinAnimationStoryboard"] as Storyboard;
    }

    private void UserControl_Loaded(object sender, RoutedEventArgs e)
    {
        if (!SystemParameters.ClientAreaAnimation)
        {
            ApplyStaticFallback();
            return;
        }
        _storyboard?.Begin(this, true);
    }

    private void UserControl_Unloaded(object sender, RoutedEventArgs e)
    {
        _storyboard?.Stop(this);
    }

    private void ApplyStaticFallback()
    {
        Flyout.Opacity = 1;
        FlyoutScale.ScaleX = 1;
        FlyoutScale.ScaleY = 1;
        FlyoutTranslate.Y = 0;

        SourceGhost.Opacity = 1;
        TaskbarSlot.Width = 26;
        SlotTarget.Opacity = 0.7;

        DragIcon.Opacity = 1;
        DragIconBg.Opacity = 0;
        DragScale.ScaleX = 1;
        DragScale.ScaleY = 1;
        DragTranslate.X = 3;
        DragTranslate.Y = 65;

        CursorPath.Opacity = 0;
        StaticArrow.Visibility = Visibility.Visible;
    }
}
