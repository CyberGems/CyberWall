using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using CyberWall.Common.I18n;
using CyberWall.Common.Models;
using CyberWall.Common.Settings;
using CyberWall.UI.Controls;
using CyberWall.UI.Localization;
using CyberWall.UI.Services;
using WpfBrush = System.Windows.Media.Brush;
using WpfControl = System.Windows.Controls.Control;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using RadioButton = System.Windows.Controls.RadioButton;
using WpfButtonBase = System.Windows.Controls.Primitives.ButtonBase;
using WpfComboBox = System.Windows.Controls.ComboBox;
using WpfScrollBar = System.Windows.Controls.Primitives.ScrollBar;
using WpfSlider = System.Windows.Controls.Slider;
using WpfTextBoxBase = System.Windows.Controls.Primitives.TextBoxBase;

namespace CyberWall.UI.Dialogs;

/// <summary>
/// First-run welcome assistant configuring language, theme, accent tint, initial
/// firewall mode and tray behavior. Startup registration belongs to the installer
/// and Settings, never to onboarding.
/// </summary>
public partial class OnboardingWindow : Window
{
    private readonly AppSettings _settings;
    private readonly bool _persist;
    private readonly Action<bool>? _onSettingsPreviewChanged;
    private readonly IInputElement? _openerFocus;
    private readonly Dictionary<Lang, RadioButton> _languageCards = new();
    private readonly List<TintSwatchControl> _tintSwatches = new();
    private int _step;
    private bool _loading;
    private bool _allowClose;
    private bool _completing;

    public bool CompletedNormally { get; private set; }

    public OnboardingWindow(
        Action<bool>? onSettingsPreviewChanged = null,
        AppSettings? settings = null,
        bool persist = true)
    {
        _settings = settings ?? App.Settings ?? new AppSettings();
        _persist = persist;
        _onSettingsPreviewChanged = onSettingsPreviewChanged;
        _openerFocus = Keyboard.FocusedElement;

        InitializeComponent();
        CyberWallWindowChrome.Apply(this, 14);

        var shield = AppIconHelper.CreateShieldImageSource(48);
        Icon = shield;
        BrandIcon.Source = shield;
        HeroIcon.Source = shield;

        BuildLanguageCards();
        BuildTintSwatches();
        LoadState();
        RefreshLocalization();

        Loaded += (_, _) =>
        {
            FitToWorkArea();
            FocusCurrentStep();
        };
        DpiChanged += (_, _) => Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(FitToWorkArea));
        Closed += (_, _) => Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() =>
        {
            if (_openerFocus is UIElement opener && opener.IsVisible)
            {
                opener.Focus();
            }
        }));

        SetStep(0, focus: false);
    }

    public void SelectTintOption(string tintId)
    {
        var resolved = AccentTints.Resolve(tintId).Id;
        if (!string.Equals(_settings.AccentTint, resolved, StringComparison.OrdinalIgnoreCase))
        {
            _settings.AccentTint = resolved;
            if (System.Windows.Application.Current != null)
            {
                ThemeManager.Apply(_settings.Theme, resolved);
            }
            PersistLive();
            _onSettingsPreviewChanged?.Invoke(false);
        }
        RefreshTintSelection();
    }

    private void FitToWorkArea()
    {
        var area = WorkAreaMaximize.GetWorkAreaDip(this);
        MaxHeight = Math.Max(1, area.Height - 32);
        MinHeight = Math.Min(430, MaxHeight);
        Height = Math.Min(600, MaxHeight);
        Width = Math.Min(600, Math.Max(1, area.Width - 32));
        Left = Math.Clamp(Left, area.Left + 16, Math.Max(area.Left + 16, area.Right - Width - 16));
        Top = Math.Clamp(Top, area.Top + 16, Math.Max(area.Top + 16, area.Bottom - Height - 16));
    }

    private bool PersistLive()
    {
        if (!_persist) return true;
        if (_settings.TrySave())
        {
            HideSaveError();
            return true;
        }
        ShowSaveError();
        return false;
    }

    private void ShowSaveError()
    {
        SaveErrorText.Text = Strings.T("OnboardingSaveError");
        SaveErrorBanner.Visibility = Visibility.Visible;
        StepBodyScrollViewer.ScrollToTop();
    }

    private void HideSaveError()
    {
        SaveErrorBanner.Visibility = Visibility.Collapsed;
    }

    private void LoadState()
    {
        _loading = true;
        foreach (var (language, card) in _languageCards)
        {
            card.IsChecked = _settings.Language.Equals(language);
        }

        CyberWallCard.IsChecked = _settings.Theme == AppTheme.CyberWall;
        GrayCard.IsChecked = _settings.Theme == AppTheme.Gray;
        LightCard.IsChecked = _settings.Theme == AppTheme.Light;
        RefreshTintSelection();

        if (!_settings.FirewallEnabled || _settings.FirewallMode == FirewallMode.Disabled)
        {
            ModeDisabledCard.IsChecked = true;
        }
        else if (_settings.FirewallMode == FirewallMode.BlockAll)
        {
            ModeBlockAllCard.IsChecked = true;
        }
        else
        {
            ModeAskCard.IsChecked = true;
        }

        TrayCloseCheck.IsChecked = _settings.MinimizeToTrayOnClose;
        SoundPromptCheck.IsChecked = _settings.PlaySoundOnPrompt;
        _loading = false;
    }

    private void RefreshTintSelection()
    {
        var wasLoading = _loading;
        _loading = true;
        try
        {
            foreach (var swatch in _tintSwatches)
            {
                if (swatch.Tag is string id)
                {
                    swatch.IsChecked = string.Equals(id, _settings.AccentTint, StringComparison.OrdinalIgnoreCase);
                }
            }
        }
        finally
        {
            _loading = wasLoading;
        }
    }

    private void BuildTintSwatches()
    {
        TintSwatchHost.Children.Clear();
        _tintSwatches.Clear();
        foreach (var tint in AccentTints.All)
        {
            var swatch = new TintSwatchControl
            {
                Tag = tint.Id,
                GroupName = "OnboardingTintGroup",
                Margin = new Thickness(0, 0, 10, 0)
            };
            swatch.SetResourceReference(FocusVisualStyleProperty, "SuiteFocusVisual");
            swatch.Checked += TintSwatch_Checked;
            TintSwatchHost.Children.Add(swatch);
            _tintSwatches.Add(swatch);
        }
    }

    private void TintSwatch_Checked(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        if (sender is TintSwatchControl { Tag: string id })
        {
            SelectTintOption(id);
        }
    }

    internal void RefreshLocalization()
    {
        Title = Strings.T("OnboardingWindowTitle");
        AutomationProperties.SetName(CloseBtn, Strings.T("OnboardingSkip"));

        Dot0Label.Text = Strings.T("OnboardingStep1Pill");
        Dot1Label.Text = Strings.T("OnboardingStep2Pill");
        Dot2Label.Text = Strings.T("OnboardingStep3Pill");

        Step1TitleText.Text = Strings.T("OnboardingStep1Title");
        Step1SubText.Text = Strings.T("OnboardingStep1Sub");
        LangHeaderText.Text = Strings.T("OnboardingLanguageLabel").ToUpperInvariant();
        ThemeHeaderText.Text = Strings.T("OnboardingThemeLabel").ToUpperInvariant();
        TintHeaderText.Text = Strings.T("AccentTintLabel").ToUpperInvariant();

        CyberWallCard.RefreshCaption("CyberWall");
        GrayCard.RefreshCaption(Strings.T("ThemeGray"));
        LightCard.RefreshCaption(Strings.T("ThemeLight"));

        Step2TitleText.Text = Strings.T("OnboardingStep2Title");
        Step2SubText.Text = Strings.T("OnboardingStep2Sub");
        ModeHeaderText.Text = Strings.T("OnboardingModeLabel").ToUpperInvariant();
        ModeAskTitleText.Text = Strings.T("OnboardingModeAskTitle");
        ModeAskBadgeText.Text = Strings.T("OnboardingModeAskBadge");
        ModeAskDescText.Text = Strings.T("OnboardingModeAskDesc");
        ModeBlockAllTitleText.Text = Strings.T("OnboardingModeBlockAllTitle");
        ModeBlockAllDescText.Text = Strings.T("OnboardingModeBlockAllDesc");
        ModeDisabledTitleText.Text = Strings.T("OnboardingModeDisabledTitle");
        ModeDisabledDescText.Text = Strings.T("OnboardingModeDisabledDesc");
        BehaviorHeaderText.Text = Strings.T("OnboardingBehaviorOptionsLabel").ToUpperInvariant();
        TrayCloseCheckText.Text = Strings.T("OnboardingMinimizeToTray");
        SoundPromptCheckText.Text = Strings.T("OnboardingSoundOnPrompt");

        Step3TitleText.Text = Strings.T("OnboardingStep3Title");
        Step3SubText.Text = Strings.T("OnboardingStep3Sub");

        var modeName = !_settings.FirewallEnabled || _settings.FirewallMode == FirewallMode.Disabled
            ? Strings.T("OnboardingModeDisabledTitle")
            : _settings.FirewallMode == FirewallMode.BlockAll
                ? Strings.T("ModeBlockAllShort")
                : Strings.T("ModeAskShort");
        TipModeText.Text = Strings.T("OnboardingTipMode", modeName);
        var hotkey = string.IsNullOrWhiteSpace(_settings.GlobalHotkey) ? "Alt+Shift+W" : _settings.GlobalHotkey;
        TipHotkeyText.Text = Strings.T("OnboardingTipHotkey", hotkey);
        TipTrayText.Text = Strings.T("OnboardingTipTray");
        Step3HintText.Text = Strings.T("OnboardingStep3Hint");

        SkipTextLbl.Text = Strings.T("OnboardingSkip");
        AutomationProperties.SetName(SkipBtn, Strings.T("OnboardingSkip"));
        AutomationProperties.SetAcceleratorKey(SkipBtn, "Esc");
        BackBtn.Content = Strings.T("OnboardingBack");
        AutomationProperties.SetName(BackBtn, Strings.T("OnboardingBack"));
        // The primary buttons host a label plus a keycap badge, so only the label
        // text changes here; assigning Content would drop the badge.
        NextTextLbl.Text = Strings.T("OnboardingNext");
        FinishTextLbl.Text = Strings.T("OnboardingFinish");
        AutomationProperties.SetName(NextBtn, Strings.T("OnboardingNext"));
        AutomationProperties.SetName(FinishBtn, Strings.T("OnboardingFinish"));
        AutomationProperties.SetAcceleratorKey(NextBtn, "Enter");
        AutomationProperties.SetAcceleratorKey(FinishBtn, "Enter");

        foreach (var swatch in _tintSwatches)
        {
            if (swatch.Tag is string id)
            {
                AutomationProperties.SetName(swatch, Strings.T(id));
            }
        }

        SaveErrorText.Text = Strings.T("OnboardingSaveError");
        UpdateStepBadges();
    }

    private void UpdateStepBadges()
    {
        var labels = new[] { Strings.T("OnboardingStep1Pill"), Strings.T("OnboardingStep2Pill"), Strings.T("OnboardingStep3Pill") };
        var badges = new[] { (Dot0, Dot0Label), (Dot1, Dot1Label), (Dot2, Dot2Label) };
        for (var i = 0; i < badges.Length; i++)
        {
            var (dot, label) = badges[i];
            var active = i == _step;
            dot.Width = active ? 18 : 7;
            dot.SetResourceReference(Border.BackgroundProperty, active ? "AccentBrush" : "BorderLightBrush");
            label.SetResourceReference(TextBlock.ForegroundProperty, active ? "TextBrush" : "SubTextBrush");
            AutomationProperties.SetName(label, Strings.T("OnboardingStepProgress", i + 1, labels[i]));
            AutomationProperties.SetItemStatus(label, active ? Strings.T("OnboardingStepCurrent") : string.Empty);
        }
    }

    internal void SetStep(int step, bool focus = true)
    {
        _step = Math.Clamp(step, 0, 2);
        Step0Panel.Visibility = _step == 0 ? Visibility.Visible : Visibility.Collapsed;
        Step1Panel.Visibility = _step == 1 ? Visibility.Visible : Visibility.Collapsed;
        Step2Panel.Visibility = _step == 2 ? Visibility.Visible : Visibility.Collapsed;

        BackBtn.Visibility = _step > 0 ? Visibility.Visible : Visibility.Collapsed;
        NextBtn.Visibility = _step < 2 ? Visibility.Visible : Visibility.Collapsed;
        FinishBtn.Visibility = _step == 2 ? Visibility.Visible : Visibility.Collapsed;

        UpdateStepBadges();
        if (_step == 2)
        {
            RefreshLocalization();
        }
        StepBodyScrollViewer?.ScrollToTop();

        if (focus)
        {
            if (IsLoaded)
            {
                FocusCurrentStep();
            }
            else
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
                {
                    if (IsLoaded) FocusCurrentStep();
                }));
            }
        }
    }

    private void FocusCurrentStep()
    {
        if (!IsLoaded) return;

        FrameworkElement target = _step switch
        {
            0 => _languageCards.TryGetValue(_settings.Language, out var languageCard)
                ? languageCard
                : Step1TitleText,
            1 => SelectedModeCard(),
            _ => Step3TitleText
        };
        target.Focus();
        Keyboard.Focus(target);
    }

    private RadioButton SelectedModeCard()
    {
        if (!_settings.FirewallEnabled || _settings.FirewallMode == FirewallMode.Disabled)
            return ModeDisabledCard;
        if (_settings.FirewallMode == FirewallMode.BlockAll)
            return ModeBlockAllCard;
        return ModeAskCard;
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (FindVisualParent<WpfButtonBase>(e.OriginalSource as DependencyObject) != null) return;
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            try { DragMove(); } catch { }
        }
    }

    /// <summary>
    /// Creates one compact option card per language in the registry, so adding a
    /// language never leaves this step showing a stale two-language choice. The
    /// cards stay in a single horizontal row at the modal width.
    /// </summary>
    private void BuildLanguageCards()
    {
        var style = (Style)FindResource("OptionCardRadio");

        for (var index = 0; index < Languages.All.Count; index++)
        {
            var language = Languages.All[index];
            var label = new TextBlock
            {
                Text = language.NativeName,
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center
            };
            label.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
            var card = new RadioButton
            {
                GroupName = "OnbLangGroup",
                Style = style,
                Padding = new Thickness(8, 8, 8, 8),
                Margin = new Thickness(0, 0, index == Languages.All.Count - 1 ? 0 : 6, 0),
                Content = label
            };

            // The card shows its label through a ContentPresenter, and UIA does
            // not derive a name from a hosted TextBlock, so without this the
            // language cards announced nothing at all.
            AutomationProperties.SetName(card, language.NativeName);

            var selected = language;
            card.Checked += (_, _) =>
            {
                if (!_loading) ApplyLanguage(selected);
            };

            _languageCards[language] = card;
            LangCardsPanel.Children.Add(card);
        }
    }

    private void ApplyLanguage(Lang lang)
    {
        _settings.Language = lang;
        Strings.Current = lang;
        Loc.Instance.Refresh();
        PersistLive();
        RefreshLocalization();
        _onSettingsPreviewChanged?.Invoke(true);
    }

    private void ThemeCard_Checked(object sender, RoutedEventArgs e)
    {
        if (_loading || sender is not ThemeCard card) return;
        _settings.Theme = card.ThemeMode;
        if (System.Windows.Application.Current != null)
        {
            ThemeManager.Apply(card.ThemeMode, _settings.AccentTint);
        }
        PersistLive();
        SetStep(_step, focus: false);
        _onSettingsPreviewChanged?.Invoke(false);
    }

    private void ModeCard_Checked(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        if (ModeDisabledCard.IsChecked == true)
        {
            _settings.FirewallEnabled = false;
            _settings.FirewallMode = FirewallMode.Ask;
        }
        else if (ModeBlockAllCard.IsChecked == true)
        {
            _settings.FirewallEnabled = true;
            _settings.FirewallMode = FirewallMode.BlockAll;
        }
        else
        {
            _settings.FirewallEnabled = true;
            _settings.FirewallMode = FirewallMode.Ask;
        }
        PersistLive();
        RefreshLocalization();
        _onSettingsPreviewChanged?.Invoke(false);
    }

    private void OptionCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.MinimizeToTrayOnClose = TrayCloseCheck.IsChecked == true;
        _settings.PlaySoundOnPrompt = SoundPromptCheck.IsChecked == true;
        PersistLive();
        _onSettingsPreviewChanged?.Invoke(false);
    }

    private void BackBtn_Click(object sender, RoutedEventArgs e) => SetStep(_step - 1);

    private void NextBtn_Click(object sender, RoutedEventArgs e) => SetStep(_step + 1);

    private void SkipOrFinish_Click(object sender, RoutedEventArgs e) => FinishOnboarding();

    private void FinishOnboarding()
    {
        if (!TryCompleteOnboarding()) return;
        _allowClose = true;
        Close();
    }

    private bool TryCompleteOnboarding()
    {
        if (_completing) return false;
        _completing = true;
        try
        {
            var previous = _settings.OnboardingCompleted;
            if (!_settings.OnboardingCompleted)
            {
                _settings.OnboardingCompleted = true;
            }
            if (_persist && !_settings.TrySave())
            {
                _settings.OnboardingCompleted = previous;
                ShowSaveError();
                return false;
            }

            HideSaveError();
            CompletedNormally = true;
            return true;
        }
        finally
        {
            _completing = false;
        }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (_allowClose)
        {
            base.OnClosing(e);
            return;
        }
        if (!TryCompleteOnboarding())
        {
            e.Cancel = true;
            return;
        }
        _allowClose = true;
        base.OnClosing(e);
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            FinishOnboarding();
            return;
        }

        if (e.Key == Key.Tab)
        {
            if (MoveFocusByTab((Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift))
            {
                e.Handled = true;
            }
            return;
        }

        var focused = Keyboard.FocusedElement as DependencyObject;
        if (Keyboard.Modifiers == ModifierKeys.None &&
            (e.Key == Key.Enter || e.Key == Key.Space))
        {
            var radio = FindFocusAncestor<RadioButton>(focused);
            if (radio != null)
            {
                // Radio cards select on Enter and Space instead of advancing the
                // wizard; the native WPF RadioButton does not handle Enter alone.
                e.Handled = true;
                if (radio.IsChecked != true) radio.IsChecked = true;
                return;
            }
        }

        if (e.Key != Key.Enter || Keyboard.Modifiers != ModifierKeys.None) return;

        if (IsInteractiveControl(focused)) return;

        // The primary button carries the Enter badge, so the key advances the
        // wizard unless an interactive control already owns it.
        e.Handled = true;
        if (_step < 2) SetStep(_step + 1);
        else FinishOnboarding();
    }

    private static T? FindFocusAncestor<T>(DependencyObject? source) where T : DependencyObject
    {
        while (source != null)
        {
            if (source is T match) return match;
            source = source is Visual visual
                ? VisualTreeHelper.GetParent(visual) ?? LogicalTreeHelper.GetParent(visual)
                : LogicalTreeHelper.GetParent(source);
        }
        return null;
    }

    private bool MoveFocusByTab(bool shift)
    {
        var controls = new List<WpfControl>();
        CollectFocusableControls(this, controls);
        if (controls.Count == 0) return false;

        var focused = Keyboard.FocusedElement as DependencyObject;
        var index = -1;
        for (var i = 0; i < controls.Count; i++)
        {
            if (ReferenceEquals(controls[i], focused) ||
                (focused is DependencyObject element && controls[i].IsAncestorOf(element)))
            {
                index = i;
                break;
            }
        }

        int next;
        if (index < 0)
        {
            next = shift ? controls.Count - 1 : 0;
        }
        else
        {
            next = shift ? (index - 1 + controls.Count) % controls.Count : (index + 1) % controls.Count;
        }

        var target = controls[next];
        if (!target.Focus()) return false;
        Keyboard.Focus(target);
        return true;
    }

    private static void CollectFocusableControls(DependencyObject root, List<WpfControl> result)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is WpfControl control &&
                control.Focusable &&
                control.IsVisible &&
                control.IsEnabled &&
                control.Visibility == Visibility.Visible &&
                KeyboardNavigation.GetIsTabStop(control))
            {
                result.Add(control);
            }
            CollectFocusableControls(child, result);
        }
    }

    private static bool IsInteractiveControl(DependencyObject? source)
    {
        while (source != null)
        {
            if (source is WpfButtonBase or WpfTextBoxBase or WpfComboBox or WpfSlider or WpfScrollBar) return true;
            source = source is Visual visual
                ? VisualTreeHelper.GetParent(visual) ?? LogicalTreeHelper.GetParent(visual)
                : LogicalTreeHelper.GetParent(source);
        }
        return false;
    }

    private static T? FindVisualParent<T>(DependencyObject? source) where T : DependencyObject
    {
        while (source != null)
        {
            if (source is T match) return match;
            source = source is Visual visual
                ? VisualTreeHelper.GetParent(visual) ?? LogicalTreeHelper.GetParent(visual)
                : LogicalTreeHelper.GetParent(source);
        }
        return null;
    }
}
