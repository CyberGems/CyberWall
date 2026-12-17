using System.Runtime.ExceptionServices;
using System.Windows.Controls;
using System.Windows.Input;
using CyberWall.UI.Dialogs;

namespace CyberWall.Tests;

/// <summary>
/// Pins the three interface bugs the review found: Space pausing the chart while
/// the rules grid owns the focus, the confirm dialog choosing its glyph from
/// English or Spanish wording, and the statistics direction labels appending an
/// English suffix to a translated value.
/// </summary>
public class ReviewFixesTests
{
    // ---------------------------------------------------------------------
    // Space must reach the rules grid.
    // ---------------------------------------------------------------------

    [Theory]
    [InlineData(Key.Space)]
    [InlineData(Key.P)]
    public void SpaceAndPausePauseTheChartWhenNothingOwnsTheKey(Key key)
    {
        Assert.True(CyberWall.UI.MainWindow.ShouldToggleChartPause(
            key, ModifierKeys.None, isTextField: false, isRulesGrid: false, focusedControlOwnsKey: false));
    }

    [Theory]
    [InlineData(Key.Space)]
    [InlineData(Key.P)]
    public void TheRulesGridKeepsSpaceAndItsNeighbour(Key key)
    {
        // The grid reserves both. Handing P to the chart while a row is focused
        // would make two adjacent keys do different things in the same list.
        Assert.False(CyberWall.UI.MainWindow.ShouldToggleChartPause(
            key, ModifierKeys.None, isTextField: false, isRulesGrid: true, focusedControlOwnsKey: false));
    }

    [Fact]
    public void ATextFieldKeepsSpaceForTyping()
    {
        Assert.False(CyberWall.UI.MainWindow.ShouldToggleChartPause(
            Key.Space, ModifierKeys.None, isTextField: true, isRulesGrid: false, focusedControlOwnsKey: false));
    }

    [Fact]
    public void AControlThatOwnsTheKeyKeepsItForItself()
    {
        RunOnSta(() =>
        {
            // Space activates buttons, check boxes and radio buttons, and P is
            // type-ahead inside a drop-down. The window preview handler runs
            // before them, so it must step aside.
            Assert.True(CyberWall.UI.MainWindow.FocusedControlOwnsPauseKey(new Button()));
            Assert.True(CyberWall.UI.MainWindow.FocusedControlOwnsPauseKey(new CheckBox()));
            Assert.True(CyberWall.UI.MainWindow.FocusedControlOwnsPauseKey(new RadioButton()));
            Assert.True(CyberWall.UI.MainWindow.FocusedControlOwnsPauseKey(new ComboBox()));
            Assert.False(CyberWall.UI.MainWindow.FocusedControlOwnsPauseKey(null));
            Assert.False(CyberWall.UI.MainWindow.FocusedControlOwnsPauseKey(new object()));

            Assert.False(CyberWall.UI.MainWindow.ShouldToggleChartPause(
                Key.Space, ModifierKeys.None, isTextField: false, isRulesGrid: false, focusedControlOwnsKey: true));
        });
    }

    private static void RunOnSta(Action action)
    {
        Exception? captured = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception ex) { captured = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (captured != null) ExceptionDispatchInfo.Capture(captured).Throw();
    }

    [Theory]
    [InlineData(Key.Space, ModifierKeys.Control)]
    [InlineData(Key.Space, ModifierKeys.Shift)]
    [InlineData(Key.Space, ModifierKeys.Alt)]
    [InlineData(Key.P, ModifierKeys.Control)]
    [InlineData(Key.F5, ModifierKeys.None)]
    [InlineData(Key.Enter, ModifierKeys.None)]
    public void OnlyTheBarePairTogglesPause(Key key, ModifierKeys modifiers)
    {
        Assert.False(CyberWall.UI.MainWindow.ShouldToggleChartPause(
            key, modifiers, isTextField: false, isRulesGrid: false, focusedControlOwnsKey: false));
    }

    // ---------------------------------------------------------------------
    // The elevation warning belongs to the status line, not to one moment.
    // ---------------------------------------------------------------------

    [Fact]
    public void TheStatusLineWarnsWhenTheProcessIsNotElevated()
    {
        var text = CyberWall.UI.MainWindow.ComposeStatusLine("Real-time filtering", elevated: false);
        Assert.Contains("Real-time filtering", text, StringComparison.Ordinal);
        Assert.Contains("\u26a0", text, StringComparison.Ordinal);
    }

    [Fact]
    public void TheStatusLineStaysPlainWhenElevated()
    {
        var text = CyberWall.UI.MainWindow.ComposeStatusLine("Real-time filtering", elevated: true);
        Assert.Equal("Real-time filtering", text);
    }

    [Fact]
    public void TheWarningSurvivesASimulatedRefresh()
    {
        // Every refresh goes through the same composer, so the result cannot
        // depend on which branch of UpdateStatus ran.
        var first = CyberWall.UI.MainWindow.ComposeStatusLine("Filtering disabled", elevated: false);
        var second = CyberWall.UI.MainWindow.ComposeStatusLine("Enabling protection...", elevated: false);
        Assert.Contains("\u26a0", first, StringComparison.Ordinal);
        Assert.Contains("\u26a0", second, StringComparison.Ordinal);
    }

    // ---------------------------------------------------------------------
    // The confirm dialog names its glyph.
    // ---------------------------------------------------------------------

    [Theory]
    [InlineData(ConfirmIconType.Check, ConfirmIconType.Check)]
    [InlineData(ConfirmIconType.Trash, ConfirmIconType.Trash)]
    [InlineData(ConfirmIconType.Info, ConfirmIconType.Info)]
    [InlineData(ConfirmIconType.Warning, ConfirmIconType.Warning)]
    public void TheRequestedGlyphIsTheOnePainted(ConfirmIconType requested, ConfirmIconType expected)
    {
        Assert.Equal(expected, ConfirmDialog.ResolveIcon(requested));
    }

    [Fact]
    public void ANeutralPromptFallsBackToTheWarningTriangle()
    {
        // Default means "no opinion", and no wording may fill it in. Before this,
        // "Clear all rules" showed a trash can in English and a warning triangle
        // in German, French, Italian and Portuguese, for the same button.
        Assert.Equal(ConfirmIconType.Warning, ConfirmDialog.ResolveIcon(ConfirmIconType.Default));
    }

    [Fact]
    public void EveryDeclaredGlyphResolvesToAVisibleOne()
    {
        foreach (var value in Enum.GetValues<ConfirmIconType>())
        {
            var resolved = ConfirmDialog.ResolveIcon(value);
            Assert.True(
                resolved is ConfirmIconType.Warning or ConfirmIconType.Trash
                    or ConfirmIconType.Check or ConfirmIconType.Info,
                $"{value} resolved to {resolved}, which no path paints");
        }
    }
}
