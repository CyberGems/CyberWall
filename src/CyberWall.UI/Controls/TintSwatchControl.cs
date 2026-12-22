using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using CyberWall.Common.I18n;
using CyberWall.UI.Localization;
using CyberWall.UI.Services;
using RadioButton = System.Windows.Controls.RadioButton;
using Brushes = System.Windows.Media.Brushes;
using Brush = System.Windows.Media.Brush;
using Application = System.Windows.Application;
using ColorConverter = System.Windows.Media.ColorConverter;
using WpfColor = System.Windows.Media.Color;

namespace CyberWall.UI.Controls;

/// <summary>
/// One round accent swatch, styled as a radio button so grouping, IsChecked and
/// keyboard focus keep working. It paints the value the <em>current</em> face
/// would use, so the row never advertises a bright accent while the pale face
/// would paint the darkened one.
/// </summary>
public sealed class TintSwatchControl : RadioButton
{
    private const double Diameter = 22;
    private const double RingGap = 7;

    private readonly Ellipse _fill = new() { Width = Diameter, Height = Diameter };
    private readonly Ellipse _ring = new()
    {
        Width = Diameter + RingGap,
        Height = Diameter + RingGap,
        StrokeThickness = 2,
        Fill = Brushes.Transparent,
        Visibility = Visibility.Collapsed,
    };

    public TintSwatchControl()
    {
        Focusable = true;
        Cursor = System.Windows.Input.Cursors.Hand;
        Background = Brushes.Transparent;
        BorderThickness = new Thickness(0);

        var host = new Grid { Width = Diameter + RingGap, Height = Diameter + RingGap };
        host.Children.Add(_ring);
        host.Children.Add(_fill);
        Content = host;

        var template = new ControlTemplate(typeof(TintSwatchControl));
        template.VisualTree = new FrameworkElementFactory(typeof(ContentPresenter));
        Template = template;

        // Both directions: without Unchecked the previous swatch keeps its ring
        // after another one is picked, so every swatch ends up looking selected.
        Checked += (_, _) => Refresh();
        Unchecked += (_, _) => Refresh();
        Loaded += (_, _) =>
        {
            Loc.Instance.PropertyChanged += OnLocalizationChanged;
            ThemeManager.TintChanged -= Refresh;
            ThemeManager.TintChanged += Refresh;
            RefreshLocalization();
            Refresh();
        };
        Unloaded += (_, _) =>
        {
            Loc.Instance.PropertyChanged -= OnLocalizationChanged;
            ThemeManager.TintChanged -= Refresh;
        };
        RefreshLocalization();
    }

    private string TintId => Tag as string ?? AccentTints.DefaultId;

    private void OnLocalizationChanged(object? sender, PropertyChangedEventArgs e) => RefreshLocalization();

    /// <summary>
    /// Swatches are colour-only, so the localized tint name has to be exposed
    /// through both the shared tooltip and the accessible name.
    /// </summary>
    internal void RefreshLocalization()
    {
        var label = Strings.T(TintId);
        ToolTip = label;
        AutomationProperties.SetName(this, label);
    }

    /// <summary>Repaints the swatch for the live theme and selection state.</summary>
    internal void Refresh()
    {
        var (accent, _) = AccentTints.For(ThemeManager.CurrentTheme, TintId);
        var color = (WpfColor)ColorConverter.ConvertFromString(accent)!;

        _fill.Fill = new SolidColorBrush(color);
        _ring.Stroke = IsChecked == true
            ? (Brush)Application.Current.Resources["TextBrush"]
            : Brushes.Transparent;
        _ring.Visibility = IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }
}
