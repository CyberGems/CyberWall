using System.Windows;
using System.Windows.Automation;
using System.Windows.Input;
using CyberWall.Common.I18n;
using CyberWall.Common.Models;
using CyberWall.UI.Services;

namespace CyberWall.UI.Controls;

internal sealed record ProtectionStatusPresentation(string Title, string Summary, string Details, bool Warning, string DotBrushKey);

public partial class ProtectionStatusView : System.Windows.Controls.UserControl
{
    public ProtectionStatusView()
    {
        InitializeComponent();
        Unloaded += (_, _) => CloseDetails();
    }

    internal void ApplyPresentation(ProtectionStatusPresentation status)
    {
        MasterLabel.Text = status.Title;
        StatusText.Text = status.Summary;
        DetailsText.Text = status.Details;
        StatusDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, status.DotBrushKey);
        WarningIcon.Visibility = status.Warning ? Visibility.Visible : Visibility.Collapsed;
        InfoIcon.Visibility = status.Warning ? Visibility.Collapsed : Visibility.Visible;
        AutomationProperties.SetHelpText(DetailsButton, status.Details);
    }

    /// <summary>
    /// The brush that names a protection state on every surface. The status panel and the
    /// taskbar overlay both read it, so a state never gets two different colors.
    /// </summary>
    internal static string BrushKeyFor(ProtectionState state) => state switch
    {
        ProtectionState.Enabling => "AccentBrush",
        ProtectionState.ServiceManaged => "BadgeAllowFgBrush",
        ProtectionState.Limited => "BadgeWarnFgBrush",
        ProtectionState.Active => "BadgeAllowFgBrush",
        _ => "BadgeBlockFgBrush"
    };

    internal static ProtectionStatusPresentation Resolve(bool enabling, bool serviceOwned, bool masterOn, bool realBlocking, bool elevated, FirewallMode mode)
    {
        string titleKey;
        string summaryKey;
        string detailKey;
        string brushKey;
        var state = ProtectionStateResolver.Resolve(enabling, serviceOwned, masterOn, realBlocking);
        bool limited = state == ProtectionState.Limited;
        if (state == ProtectionState.Enabling)
        {
            titleKey = "ProtectionEnabling";
            summaryKey = "StatusEnabling";
            detailKey = "ProtectionDetailsEnabling";
            brushKey = BrushKeyFor(state);
        }
        else if (state == ProtectionState.ServiceManaged)
        {
            titleKey = "ProtectionActive";
            summaryKey = "StatusServiceOwned";
            detailKey = "ProtectionDetailsServiceOwned";
            brushKey = BrushKeyFor(state);
        }
        else if (state == ProtectionState.Disabled)
        {
            titleKey = "ProtectionDisabled";
            summaryKey = "StatusDisabled";
            detailKey = "ProtectionDetailsDisabled";
            brushKey = BrushKeyFor(state);
        }
        else if (limited)
        {
            titleKey = "ProtectionLimited";
            summaryKey = "StatusNoRealBlock";
            detailKey = elevated ? "ProtectionDetailsLimitedElevated" : "ProtectionDetailsLimited";
            brushKey = BrushKeyFor(state);
        }
        else
        {
            titleKey = "ProtectionActive";
            (summaryKey, detailKey) = mode switch
            {
                FirewallMode.BlockAll => ("StatusEnabledBlock", "ProtectionDetailsBlock"),
                FirewallMode.Killswitch => ("StatusEnabledKillswitch", "ProtectionDetailsKillswitch"),
                _ => ("StatusEnabledAsk", "ProtectionDetailsAsk")
            };
            brushKey = BrushKeyFor(state);
        }

        // Keep the elevation warning on every refresh, but put the full explanation in the details.
        var details = MainWindow.ComposeStatusLine(Strings.T(detailKey), elevated || serviceOwned);
        return new(Strings.T(titleKey), Strings.T(summaryKey), details, limited || (!elevated && !serviceOwned), brushKey);
    }

    public void CloseDetails() => DetailsPopup.IsOpen = false;

    private void DetailsButton_Click(object sender, RoutedEventArgs e) => DetailsPopup.IsOpen = !DetailsPopup.IsOpen;
    private void DetailsPopup_Opened(object? sender, EventArgs e) => DetailsCloseButton.Focus();

    private void DetailsCloseButton_Click(object sender, RoutedEventArgs e)
    {
        CloseDetails();
        DetailsButton.Focus();
    }

    private void Details_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        e.Handled = true;
        CloseDetails();
        DetailsButton.Focus();
    }
}
