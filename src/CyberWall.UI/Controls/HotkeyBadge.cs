using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;
using MediaBrushes = System.Windows.Media.Brushes;
using MediaColor = System.Windows.Media.Color;
using MediaFontFamily = System.Windows.Media.FontFamily;
using WpfBinding = System.Windows.Data.Binding;
using WpfControl = System.Windows.Controls.Control;

namespace CyberWall.UI.Controls;

/// <summary>Which keycap a badge draws: the Escape word or the Enter arrow.</summary>
public enum HotkeyBadgeKind
{
    Escape,
    Enter
}

/// <summary>
/// Small keycap shown inside a dialog button, matching the suite dialogs: the
/// Escape key reads "Esc", Enter is the return arrow. The chrome follows the
/// header well and hairline so it stays legible on every theme, and the arrow
/// takes the button's own foreground so it reads on an accent-filled primary.
/// </summary>
public sealed class HotkeyBadge : Border
{
    private static readonly Geometry EnterArrow = Geometry.Parse(
        "M 16,4 V 10 Q 16,13 13,13 H 4 M 8,9 L 4,13 L 8,17");

    public static readonly DependencyProperty KindProperty = DependencyProperty.Register(
        nameof(Kind),
        typeof(HotkeyBadgeKind),
        typeof(HotkeyBadge),
        new PropertyMetadata(HotkeyBadgeKind.Escape, OnChanged));

    public static readonly DependencyProperty OnAccentProperty = DependencyProperty.Register(
        nameof(OnAccent),
        typeof(bool),
        typeof(HotkeyBadge),
        new PropertyMetadata(false, OnChanged));

    /// <summary>Free-form keycap text, e.g. "Alt+U". Overrides Kind when set.</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text),
        typeof(string),
        typeof(HotkeyBadge),
        new PropertyMetadata(null, OnChanged));

    public string? Text
    {
        get => (string?)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public HotkeyBadgeKind Kind
    {
        get => (HotkeyBadgeKind)GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    /// <summary>True on an accent-filled button, where the pale well would vanish.</summary>
    public bool OnAccent
    {
        get => (bool)GetValue(OnAccentProperty);
        set => SetValue(OnAccentProperty, value);
    }

    public HotkeyBadge()
    {
        Height = 20;
        MinWidth = 24;
        Padding = new Thickness(6, 0, 6, 0);
        CornerRadius = new CornerRadius(5);
        BorderThickness = new Thickness(1);
        VerticalAlignment = VerticalAlignment.Center;
        IsHitTestVisible = false;
        SnapsToDevicePixels = true;
        Rebuild();
    }

    /// <summary>Label plus an optional keycap. The label inherits the button font.</summary>
    public static StackPanel Labeled(string text, HotkeyBadgeKind? kind, bool onAccent = false)
    {
        var row = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
        row.Children.Add(new TextBlock
        {
            Text = text,
            VerticalAlignment = VerticalAlignment.Center
        });
        if (kind is { } badge)
        {
            row.Children.Add(new HotkeyBadge
            {
                Kind = badge,
                OnAccent = onAccent,
                Margin = new Thickness(8, 0, 0, 0)
            });
        }
        return row;
    }

    private static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is HotkeyBadge badge) badge.Rebuild();
    }

    private void Rebuild()
    {
        if (OnAccent)
        {
            Background = new SolidColorBrush(MediaColor.FromArgb(0x18, 0, 0, 0));
            BorderBrush = new SolidColorBrush(MediaColor.FromArgb(0x26, 0, 0, 0));
        }
        else
        {
            SetResourceReference(BackgroundProperty, "HeaderBgBrush");
            SetResourceReference(BorderBrushProperty, "BorderBrush");
        }

        if (Kind == HotkeyBadgeKind.Enter && string.IsNullOrEmpty(Text))
        {
            var arrow = new Path
            {
                Data = EnterArrow,
                Width = 11,
                Height = 11,
                Stretch = Stretch.Uniform,
                StrokeThickness = 1.5,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                Fill = MediaBrushes.Transparent,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            arrow.SetBinding(Shape.StrokeProperty, new WpfBinding(nameof(WpfControl.Foreground))
            {
                RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(WpfControl), 1)
            });
            Child = arrow;
            return;
        }

        var label = new TextBlock
        {
            Text = string.IsNullOrEmpty(Text) ? "Esc" : Text,
            FontFamily = new MediaFontFamily("Consolas"),
            FontSize = 9.5,
            FontWeight = FontWeights.Bold,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        TextOptions.SetTextFormattingMode(label, TextFormattingMode.Display);
        label.SetResourceReference(TextBlock.ForegroundProperty, "SubTextBrush");
        Child = label;
    }
}
