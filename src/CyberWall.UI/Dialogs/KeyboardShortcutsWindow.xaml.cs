using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using CyberWall.Common.I18n;
using CyberWall.Common.Settings;
using CyberWall.UI.Controls;
using CyberWall.UI.Services;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;

namespace CyberWall.UI.Dialogs;

public partial class KeyboardShortcutsWindow : Window
{
    private readonly AppSettings _settings;
    private IReadOnlyList<KeyboardShortcutGroup> _groups = Array.Empty<KeyboardShortcutGroup>();
    private bool _suppressSearchChange;

    public KeyboardShortcutsWindow(AppSettings? settings = null)
    {
        _settings = settings ?? App.Settings ?? new AppSettings();
        InitializeComponent();
        CyberWallWindowChrome.Apply(this, 14);
        Title = Strings.T("ShortcutsSheetTitle");
        _groups = KeyboardShortcutsSheet.Build(_settings);
        UpdateSearchChrome();
        RenderGroups(string.Empty);
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        SearchBox.Focus();
        Keyboard.Focus(SearchBox);
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            if (!string.IsNullOrEmpty(SearchBox.Text))
            {
                ClearSearch(focusField: true);
            }
            else
            {
                Close();
            }
        }
        else if (e.Key == Key.F4 && Keyboard.Modifiers == ModifierKeys.Alt)
        {
            e.Handled = true;
            Close();
        }
    }

    private void CloseBtn_Click(object sender, RoutedEventArgs e) => Close();

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_suppressSearchChange) return;
        UpdateSearchChrome();
        RenderGroups(SearchBox.Text ?? string.Empty);
    }

    private void ClearSearchBtn_Click(object sender, RoutedEventArgs e) => ClearSearch(focusField: true);

    private void ClearSearch(bool focusField)
    {
        _suppressSearchChange = true;
        SearchBox.Text = string.Empty;
        _suppressSearchChange = false;
        UpdateSearchChrome();
        RenderGroups(string.Empty);
        if (focusField)
        {
            SearchBox.Focus();
            SearchBox.SelectAll();
        }
    }

    private void UpdateSearchChrome()
    {
        var hasText = !string.IsNullOrEmpty(SearchBox.Text);
        SearchPlaceholder.Visibility = hasText ? Visibility.Collapsed : Visibility.Visible;
        ClearSearchBtn.Visibility = hasText ? Visibility.Visible : Visibility.Collapsed;
    }

    private void RenderGroups(string query)
    {
        var filtered = KeyboardShortcutsSheet.Filter(_groups, query);
        GroupsPanel.Children.Clear();
        EmptyText.Visibility = filtered.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        GroupsScroll.Visibility = filtered.Count == 0 ? Visibility.Collapsed : Visibility.Visible;

        foreach (var group in filtered)
        {
            var header = new TextBlock
            {
                Text = group.Label,
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 12, 0, 4)
            };
            header.SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush");
            GroupsPanel.Children.Add(header);

            foreach (var entry in group.Entries)
            {
                GroupsPanel.Children.Add(BuildEntryRow(entry));
            }
        }
    }

    private Border BuildEntryRow(KeyboardShortcutEntry entry)
    {
        var row = new Grid { Margin = new Thickness(0, 7, 0, 7) };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var label = new TextBlock
        {
            Text = entry.Label,
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 14, 0)
        };
        label.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
        AutomationProperties.SetName(label, entry.Label);
        Grid.SetColumn(label, 0);
        row.Children.Add(label);

        var trail = new StackPanel
        {
            Orientation = System.Windows.Controls.Orientation.Horizontal,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center
        };
        if (entry.Chords.Count == 0)
        {
            var empty = new TextBlock
            {
                Text = entry.EmptyLabel ?? string.Empty,
                FontSize = 11,
                VerticalAlignment = VerticalAlignment.Center
            };
            empty.SetResourceReference(TextBlock.ForegroundProperty, "SubTextBrush");
            trail.Children.Add(empty);
        }
        else
        {
            for (var index = 0; index < entry.Chords.Count; index++)
            {
                if (index > 0)
                {
                    var separator = new TextBlock
                    {
                        Text = "/",
                        FontSize = 10,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(4, 0, 4, 0)
                    };
                    separator.SetResourceReference(TextBlock.ForegroundProperty, "SubTextBrush");
                    trail.Children.Add(separator);
                }
                trail.Children.Add(new HotkeyBadge { Text = entry.Chords[index], Margin = new Thickness(0) });
            }
        }
        Grid.SetColumn(trail, 1);
        row.Children.Add(trail);

        var shell = new Border
        {
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(0, 1, 0, 1),
            Child = row
        };
        shell.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
        return shell;
    }
}
