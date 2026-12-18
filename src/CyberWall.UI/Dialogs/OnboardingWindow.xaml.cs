using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using CyberWall.Common.I18n;
using CyberWall.Common.Models;
using CyberWall.Common.Settings;
using CyberWall.UI.Localization;
using CyberWall.UI.Services;
using WpfBrush = System.Windows.Media.Brush;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using RadioButton = System.Windows.Controls.RadioButton;

namespace CyberWall.UI.Dialogs;

/// <summary>
/// First-run welcome assistant configuring language, theme, initial firewall mode, and startup defaults.
/// </summary>
public partial class OnboardingWindow : Window, IModalAttentionWindow
{
    private DateTime _lastAttentionTime = DateTime.MinValue;
    private readonly AppSettings _settings;
    private readonly bool _persist;
    private readonly Action<bool>? _onSettingsPreviewChanged;
    private int _step;
    private bool _loading;
    private readonly Dictionary<Lang, RadioButton> _languageCards = new();

    public bool CompletedNormally { get; private set; }

    /// <summary>
    /// Pulses the dialog when the user clicks the dimmed owner behind it, so the
    /// blocked click reads as "finish or skip me first" instead of doing nothing.
    /// </summary>
    public void TriggerAttention() =>
        ModalAttentionHelper.Trigger(this, OuterBorder, WindowScale, WindowGlow, ref _lastAttentionTime);

    public OnboardingWindow(
        Action<bool>? onSettingsPreviewChanged = null,
        AppSettings? settings = null,
        bool persist = true)
    {
        _settings = settings ?? App.Settings ?? new AppSettings();
        _persist = persist;
        _onSettingsPreviewChanged = onSettingsPreviewChanged;
        InitializeComponent();
        CyberWallWindowChrome.Apply(this, 14);

        var shield = AppIconHelper.CreateShieldImageSource(48);
        Icon = shield;
        BrandIcon.Source = shield;
        HeroIcon.Source = shield;

        BuildLanguageCards();
        LoadState();
        RefreshLocalization();
        SetStep(0);
    }

    private void SaveIfAllowed()
    {
        if (_persist)
        {
            _settings.Save();
        }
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

        StartupCheck.IsChecked = _settings.RunAtStartup;
        TrayCloseCheck.IsChecked = _settings.MinimizeToTrayOnClose;
        SoundPromptCheck.IsChecked = _settings.PlaySoundOnPrompt;
        _loading = false;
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
        StartupHeaderText.Text = Strings.T("OnboardingStartupOptionsLabel").ToUpperInvariant();
        StartupCheckText.Text = Strings.T("OnboardingRunAtStartup");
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

        SkipBtn.Content = Strings.T("OnboardingSkip");
        BackBtn.Content = Strings.T("OnboardingBack");
        // The primary buttons host a label plus a keycap badge, so only the label
        // text changes here; assigning Content would drop the badge.
        NextTextLbl.Text = Strings.T("OnboardingNext");
        FinishTextLbl.Text = Strings.T("OnboardingFinish");
    }

    internal void SetStep(int step)
    {
        _step = Math.Clamp(step, 0, 2);
        Step0Panel.Visibility = _step == 0 ? Visibility.Visible : Visibility.Collapsed;
        Step1Panel.Visibility = _step == 1 ? Visibility.Visible : Visibility.Collapsed;
        Step2Panel.Visibility = _step == 2 ? Visibility.Visible : Visibility.Collapsed;

        BackBtn.Visibility = _step > 0 ? Visibility.Visible : Visibility.Collapsed;
        NextBtn.Visibility = _step < 2 ? Visibility.Visible : Visibility.Collapsed;
        FinishBtn.Visibility = _step == 2 ? Visibility.Visible : Visibility.Collapsed;

        Dot0.Width = _step == 0 ? 18 : 7;
        Dot1.Width = _step == 1 ? 18 : 7;
        Dot2.Width = _step == 2 ? 18 : 7;

        Dot0.SetResourceReference(Border.BackgroundProperty, _step == 0 ? "AccentBrush" : "BorderLightBrush");
        Dot1.SetResourceReference(Border.BackgroundProperty, _step == 1 ? "AccentBrush" : "BorderLightBrush");
        Dot2.SetResourceReference(Border.BackgroundProperty, _step == 2 ? "AccentBrush" : "BorderLightBrush");

        Dot0Label.SetResourceReference(TextBlock.ForegroundProperty, _step == 0 ? "TextBrush" : "SubTextBrush");
        Dot1Label.SetResourceReference(TextBlock.ForegroundProperty, _step == 1 ? "TextBrush" : "SubTextBrush");
        Dot2Label.SetResourceReference(TextBlock.ForegroundProperty, _step == 2 ? "TextBrush" : "SubTextBrush");

        if (_step == 2)
        {
            RefreshLocalization();
        }
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            try { DragMove(); } catch { }
        }
    }

    /// <summary>
    /// Creates one option card per language in the registry, so adding a
    /// language never leaves this step showing a stale two-language choice.
    /// </summary>
    private void BuildLanguageCards()
    {
        var style = (Style)FindResource("OptionCardRadio");

        foreach (var language in Languages.All)
        {
            var label = new TextBlock
            {
                Text = language.NativeName,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center
            };
            label.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
            var card = new RadioButton
            {
                GroupName = "OnbLangGroup",
                Style = style,
                Margin = new Thickness(0, 0, 8, 8),
                Content = label
            };

            // The card shows its label through a ContentPresenter, and UIA does
            // not derive a name from a hosted TextBlock, so without this the
            // language cards announced nothing at all.
            System.Windows.Automation.AutomationProperties.SetName(card, language.NativeName);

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
        SaveIfAllowed();
        RefreshLocalization();
        _onSettingsPreviewChanged?.Invoke(true);
    }

    private void ThemeCard_Checked(object sender, RoutedEventArgs e)
    {
        if (_loading || sender is not Controls.ThemeCard card) return;
        _settings.Theme = card.ThemeMode;
        ThemeManager.Apply(card.ThemeMode, _settings.AccentTint);
        SaveIfAllowed();
        SetStep(_step);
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
        SaveIfAllowed();
        RefreshLocalization();
    }

    private void OptionCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.RunAtStartup = StartupCheck.IsChecked == true;
        _settings.MinimizeToTrayOnClose = TrayCloseCheck.IsChecked == true;
        _settings.PlaySoundOnPrompt = SoundPromptCheck.IsChecked == true;
        SaveIfAllowed();
    }

    private void BackBtn_Click(object sender, RoutedEventArgs e) => SetStep(_step - 1);

    private void NextBtn_Click(object sender, RoutedEventArgs e) => SetStep(_step + 1);

    private void SkipOrFinish_Click(object sender, RoutedEventArgs e)
    {
        CompletedNormally = true;
        Close();
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            CompletedNormally = true;
            Close();
        }
        else if (e.Key == Key.Enter && Keyboard.FocusedElement is not System.Windows.Controls.Button)
        {
            // The primary button carries the Enter badge, so the key advances the
            // wizard unless a button already owns it (a focused card or button
            // handles its own Enter).
            e.Handled = true;
            if (_step < 2) SetStep(_step + 1);
            else
            {
                CompletedNormally = true;
                Close();
            }
        }
    }
}
