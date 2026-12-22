using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using CyberWall.Common.Settings;
using CyberWall.UI.Services;
using RadioButton = System.Windows.Controls.RadioButton;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using WpfColor = System.Windows.Media.Color;
using WpfPoint = System.Windows.Point;
using WpfHorizontalAlignment = System.Windows.HorizontalAlignment;
using WpfVerticalAlignment = System.Windows.VerticalAlignment;

namespace CyberWall.UI.Controls;

/// <summary>
/// A theme picker card: a rounded 16:9 miniature of the app window, painted
/// with that theme's own surfaces and the live accent tint, with the theme name
/// below and an accent border plus glow when selected. It is a RadioButton, so
/// grouping, IsChecked and the existing Checked handlers keep working.
/// </summary>
public sealed class ThemeCard : RadioButton
{
    private const double DefaultCardWidth = 132;
    private const double PreviewAspect = 9.0 / 16.0;

    private double CardW => CardWidth;
    private double PreviewW => CardWidth;
    private double PreviewH => PreviewW * PreviewAspect;

    private Border _card = null!;
    private Border _glow = null!;
    private TextBlock _caption = null!;

    public static readonly DependencyProperty ThemeModeProperty =
        DependencyProperty.Register(nameof(ThemeMode), typeof(AppTheme), typeof(ThemeCard),
            new PropertyMetadata(AppTheme.CyberWall, OnVisualChanged));

    public static readonly DependencyProperty CaptionProperty =
        DependencyProperty.Register(nameof(Caption), typeof(string), typeof(ThemeCard),
            new PropertyMetadata("CyberWall", OnCaptionChanged));

    public static readonly DependencyProperty CardWidthProperty =
        DependencyProperty.Register(nameof(CardWidth), typeof(double), typeof(ThemeCard),
            new PropertyMetadata(DefaultCardWidth, OnVisualChanged));

    public AppTheme ThemeMode
    {
        get => (AppTheme)GetValue(ThemeModeProperty);
        set => SetValue(ThemeModeProperty, value);
    }

    public string Caption
    {
        get => (string)GetValue(CaptionProperty);
        set => SetValue(CaptionProperty, value);
    }

    public double CardWidth
    {
        get => (double)GetValue(CardWidthProperty);
        set => SetValue(CardWidthProperty, value);
    }

    public ThemeCard()
    {
        Cursor = System.Windows.Input.Cursors.Hand;
        FocusVisualStyle = null;
        GroupName = "ThemeGroup";
        Background = Brushes.Transparent;
        BorderBrush = Brushes.Transparent;
        HorizontalAlignment = WpfHorizontalAlignment.Center;
        VerticalAlignment = WpfVerticalAlignment.Top;
        Template = (ControlTemplate)XamlReader.Parse(
            "<ControlTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" " +
            "TargetType=\"RadioButton\"><ContentPresenter/></ControlTemplate>");

        Content = Build();
        UpdateSelectionVisual();

        Checked += (_, _) => UpdateSelectionVisual();
        Unchecked += (_, _) => UpdateSelectionVisual();
        MouseEnter += (_, _) => UpdateSelectionVisual();
        MouseLeave += (_, _) => UpdateSelectionVisual();
        Loaded += (_, _) =>
        {
            if (_themeHooked) return;
            _themeHooked = true;
            ThemeManager.TintChanged += OnTintChanged;
        };
        Unloaded += (_, _) =>
        {
            ThemeManager.TintChanged -= OnTintChanged;
            _themeHooked = false;
        };
    }

    private bool _themeHooked;

    private void OnTintChanged() => Dispatcher.BeginInvoke(() => Rebuild());

    /// <summary>The brush painted around the selected card, for the guard to read.</summary>
    internal Brush? HighlightBrush => _card?.BorderBrush;

    /// <summary>The brush painted on the caption, for the guard to read.</summary>
    internal Brush? CaptionBrush => _caption?.Foreground;

    private static void OnVisualChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ThemeCard c) c.Rebuild();
    }

    private static WpfColor ColorOf(string hex) =>
        (WpfColor)System.Windows.Media.ColorConverter.ConvertFromString(hex)!;

    /// <summary>
    /// XAML applies Caption after the constructor, so the name set in Build
    /// would still be the default. Keep the announced name equal to the
    /// caption a user reads, including when a language change rebuilds it.
    /// </summary>
    private static void OnCaptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ThemeCard c) return;

        var caption = e.NewValue as string ?? string.Empty;
        AutomationProperties.SetName(c, caption);
        if (c._caption != null)
        {
            c._caption.Text = caption;
            AutomationProperties.SetName(c._caption, caption);
        }
        c.UpdateSelectionVisual();
    }

    public void RefreshCaption(string text)
    {
        Caption = text;
        if (_caption != null)
        {
            _caption.Text = text;
            AutomationProperties.SetName(this, text);
            AutomationProperties.SetName(_caption, text);
        }
    }

    private void Rebuild()
    {
        Content = Build();
        UpdateSelectionVisual();
    }

    private FrameworkElement Build()
    {
        var stack = new StackPanel { Width = CardW };

        _glow = new Border
        {
            CornerRadius = new CornerRadius(11),
            Margin = new Thickness(-2),
            Background = Brushes.Transparent
        };

        var pal = ThemeManager.PreviewPalette(ThemeMode);
        _card = new Border
        {
            Width = CardW,
            Height = PreviewH,
            CornerRadius = new CornerRadius(9),
            Background = new SolidColorBrush(ColorOf(pal.Bg)),
            BorderThickness = new Thickness(1),
            BorderBrush = new SolidColorBrush(WpfColor.FromArgb(55, ColorOf(pal.Text).R, ColorOf(pal.Text).G, ColorOf(pal.Text).B)),
            ClipToBounds = true,
            Clip = new RectangleGeometry(new Rect(0, 0, CardW, PreviewH), 9, 9),
            Child = BuildWindowContent(pal)
        };

        var cardHost = new Grid();
        cardHost.Children.Add(_glow);
        cardHost.Children.Add(_card);

        _caption = new TextBlock
        {
            Text = Caption,
            TextAlignment = TextAlignment.Center,
            HorizontalAlignment = WpfHorizontalAlignment.Center,
            Margin = new Thickness(0, 8, 0, 0),
            FontSize = 12.5,
            FontWeight = FontWeights.Normal
        };

        AutomationProperties.SetName(_caption, Caption);
        AutomationProperties.SetName(this, Caption);

        stack.Children.Add(cardHost);
        stack.Children.Add(_caption);
        return stack;
    }

    // Three-pane miniature: sidebar with accent pip, main pane with lines, and
    // a pane carrying an accent top bar. Painted from the theme's own palette
    // and the live accent tint.
    private FrameworkElement BuildWindowContent(ThemeManager.Palette pal)
    {
        var bg = ColorOf(pal.Bg);
        var card = ColorOf(pal.Card);
        var cardSecondary = ColorOf(pal.CardSecondary);
        var text = ColorOf(pal.Text);
        var subText = ColorOf(pal.SubText);
        var accent = ColorOf(pal.Accent);

        var root = new Grid { Background = new SolidColorBrush(bg) };
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.24, GridUnitType.Star) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.46, GridUnitType.Star) });

        double insetX = Math.Max(3.0, PreviewW * 0.055);
        double insetY = Math.Max(2.5, PreviewH * 0.10);
        double barHeight = Math.Max(2.0, PreviewH * 0.055);

        var sidebar = new Border
        {
            Background = new SolidColorBrush(card),
            Padding = new Thickness(insetX * 0.8, insetY, insetX * 0.7, insetY)
        };
        var sidebarStack = new StackPanel();
        sidebarStack.Children.Add(new Ellipse
        {
            Width = 5.5,
            Height = 5.5,
            Fill = new SolidColorBrush(accent),
            HorizontalAlignment = WpfHorizontalAlignment.Left,
            Margin = new Thickness(0, 0, 0, 4)
        });
        sidebarStack.Children.Add(Line(subText, 0.80, Math.Max(4, PreviewW * 0.10), 4, barHeight));
        sidebarStack.Children.Add(Line(subText, 0.50, Math.Max(4, PreviewW * 0.07), 4, barHeight));
        sidebar.Child = sidebarStack;
        Grid.SetColumn(sidebar, 0);

        var main = new StackPanel
        {
            VerticalAlignment = WpfVerticalAlignment.Center,
            Margin = new Thickness(insetX, 0, insetX * 0.7, 0)
        };
        main.Children.Add(Line(text, 0.95, Math.Max(8, PreviewW * 0.28), 0, barHeight));
        main.Children.Add(Line(subText, 0.72, Math.Max(6, PreviewW * 0.20), 4, barHeight));
        main.Children.Add(Line(subText, 0.48, Math.Max(5, PreviewW * 0.12), 4, barHeight));
        var accentChip = new Border
        {
            Width = Math.Max(6, PreviewW * 0.10),
            Height = Math.Max(3, barHeight),
            CornerRadius = new CornerRadius(barHeight / 2),
            Background = new SolidColorBrush(accent),
            HorizontalAlignment = WpfHorizontalAlignment.Left,
            Margin = new Thickness(0, 5, 0, 0)
        };
        main.Children.Add(accentChip);
        Grid.SetColumn(main, 1);

        var pane = new Border
        {
            Background = new SolidColorBrush(cardSecondary),
            BorderBrush = new SolidColorBrush(accent),
            BorderThickness = new Thickness(0, Math.Max(2, PreviewH * 0.035), 0, 0),
            Padding = new Thickness(insetX * 0.7, insetY * 0.75, insetX * 0.5, insetY * 0.75)
        };
        var paneStack = new StackPanel();
        paneStack.Children.Add(Line(text, 0.78, Math.Max(5, PreviewW * 0.12), 0, barHeight));
        paneStack.Children.Add(Line(subText, 0.55, Math.Max(4, PreviewW * 0.09), 4, barHeight));
        pane.Child = paneStack;
        Grid.SetColumn(pane, 2);

        root.Children.Add(sidebar);
        root.Children.Add(main);
        root.Children.Add(pane);
        return root;
    }

    private static FrameworkElement Line(WpfColor color, double opacity, double width, double topMargin, double height)
    {
        return new Border
        {
            Height = height,
            Width = width,
            CornerRadius = new CornerRadius(height / 2),
            Background = new SolidColorBrush(color) { Opacity = opacity },
            HorizontalAlignment = WpfHorizontalAlignment.Left,
            Margin = new Thickness(0, topMargin, 0, 0)
        };
    }

    private void UpdateSelectionVisual()
    {
        if (_card == null) return;

        var preview = ThemeManager.PreviewPalette(ThemeMode);
        var accent = ColorOf(preview.Accent);

        bool selected = IsChecked == true;
        bool hover = IsMouseOver;

        // The caption sits on the settings panel, which is painted with the
        // active face, not with the face the card advertises.
        var panel = ThemeManager.ActivePalette;
        var text = ColorOf(panel.Text);
        var subText = ColorOf(panel.SubText);

        if (selected)
        {
            _card.BorderBrush = new SolidColorBrush(accent);
            _card.BorderThickness = new Thickness(1.6);
            _glow.Background = new SolidColorBrush(accent);
            _glow.Effect = new DropShadowEffect
            {
                BlurRadius = 9,
                ShadowDepth = 0,
                Opacity = 0.5,
                Color = accent
            };
            _glow.Opacity = 1;
            _caption.FontWeight = FontWeights.SemiBold;
            _caption.Foreground = new SolidColorBrush(text);
        }
        else
        {
            var border = ColorOf(preview.Text);
            _card.BorderBrush = new SolidColorBrush(
                WpfColor.FromArgb(hover ? (byte)105 : (byte)55, border.R, border.G, border.B));
            _card.BorderThickness = new Thickness(1);
            _glow.Effect = null;
            _glow.Background = Brushes.Transparent;
            _glow.Opacity = 0;
            _caption.FontWeight = FontWeights.Normal;
            _caption.Foreground = new SolidColorBrush(subText);
        }
    }
}
