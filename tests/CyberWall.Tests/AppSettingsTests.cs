using System.Text.Json;
using CyberWall.Common.I18n;
using CyberWall.Common.Models;
using CyberWall.Common.Settings;

namespace CyberWall.Tests;

public class AppSettingsTests
{
    /// <summary>
    /// Settings written before the six-language migration stored the language as
    /// the numeric value of the old enum (0 = Spanish, 1 = English). An existing
    /// installation must keep its language after the update.
    /// </summary>
    [Theory]
    [InlineData(0, "es")]
    [InlineData(1, "en")]
    public void LegacyNumericLanguageIsStillRead(int stored, string expectedCode)
    {
        var settings = JsonSerializer.Deserialize<AppSettings>($"{{\"Language\":{stored}}}")!;
        Assert.Equal(expectedCode, settings.Language.Code);
    }

    [Fact]
    public void TheLanguageIsStoredByItsCode()
    {
        var json = JsonSerializer.Serialize(new AppSettings { Language = Languages.PortugueseBrazil });
        Assert.Contains("\"Language\":\"pt-BR\"", json);

        var restored = JsonSerializer.Deserialize<AppSettings>(json)!;
        Assert.Equal("pt-BR", restored.Language.Code);
    }

    [Fact]
    public void AMissingLanguageFallsBackToTheReferenceLocale()
    {
        var settings = JsonSerializer.Deserialize<AppSettings>("""{"FirewallEnabled":true}""")!;
        Assert.Equal(Languages.Default, settings.Language);
    }

    [Fact]
    public void TheFirewallModeIsStoredByName()
    {
        var settings = new AppSettings { FirewallMode = FirewallMode.Killswitch };
        var json = JsonSerializer.Serialize(settings);
        Assert.Contains("\"Killswitch\"", json);
    }

    [Fact]
    public void TheFirewallModeIsReadFromItsName()
    {
        var settings = JsonSerializer.Deserialize<AppSettings>("""{"FirewallMode":"BlockAll"}""");
        Assert.NotNull(settings);
        Assert.Equal(FirewallMode.BlockAll, settings!.FirewallMode);
    }

    [Fact]
    public void TheFirewallModeIsReadFromItsNameIgnoringTheCase()
    {
        var settings = JsonSerializer.Deserialize<AppSettings>("""{"FirewallMode":"killswitch"}""");
        Assert.NotNull(settings);
        Assert.Equal(FirewallMode.Killswitch, settings!.FirewallMode);
    }

    [Theory]
    [InlineData(0, FirewallMode.Disabled)]
    [InlineData(1, FirewallMode.BlockAll)]
    [InlineData(2, FirewallMode.Ask)]
    [InlineData(3, FirewallMode.Killswitch)]
    public void LegacyFilesWithTheNumericModeAreStillRead(int legacy, FirewallMode expected)
    {
        var json = "{\"FirewallMode\":" + legacy + "}";
        var settings = JsonSerializer.Deserialize<AppSettings>(json);
        Assert.NotNull(settings);
        Assert.Equal(expected, settings!.FirewallMode);
    }

    [Fact]
    public void AnUnknownModeFallsBackToAsk()
    {
        var settings = JsonSerializer.Deserialize<AppSettings>("""{"FirewallMode":"NotAMode"}""");
        Assert.NotNull(settings);
        Assert.Equal(FirewallMode.Ask, settings!.FirewallMode);
    }

    [Fact]
    public void TheDefaultModeIsAsk()
    {
        Assert.Equal(FirewallMode.Ask, new AppSettings().FirewallMode);
    }

    [Fact]
    public void UnansweredPromptsAreNotBlockedByDefault()
    {
        Assert.False(new AppSettings().PopupAutoBlockEnabled);
    }

    [Fact]
    public void LegacySettingsDisableAutoBlockOnce()
    {
        var settings = JsonSerializer.Deserialize<AppSettings>("""{"PopupAutoBlockEnabled":true}""");
        Assert.NotNull(settings);
        Assert.True(settings!.PopupAutoBlockEnabled);

        Assert.True(AppSettings.ApplyManualBlockDefault(settings));
        Assert.False(settings.PopupAutoBlockEnabled);
        Assert.True(settings.ManualBlockDefaultApplied);

        Assert.False(AppSettings.ApplyManualBlockDefault(settings));
        Assert.False(settings.PopupAutoBlockEnabled);
    }

    [Fact]
    public void ASavedAutoBlockChoiceIsRespected()
    {
        var settings = JsonSerializer.Deserialize<AppSettings>("""{"PopupAutoBlockEnabled":true,"ManualBlockDefaultApplied":true}""");
        Assert.NotNull(settings);
        Assert.False(AppSettings.ApplyManualBlockDefault(settings!));
        Assert.True(settings!.PopupAutoBlockEnabled);
    }

    [Fact]
    public void ShowAppRecommendationsDefaultsTrueAndRestoresPreference()
    {
        var live = new AppSettings();
        Assert.True(live.ShowAppRecommendations);

        var snapshot = JsonSerializer.Deserialize<AppSettings>("""{"ShowAppRecommendations":false,"TrafficAnimation":1}""");
        Assert.NotNull(snapshot);
        Assert.False(snapshot!.ShowAppRecommendations);

        live.ApplyRestoredPreferences(snapshot);
        Assert.False(live.ShowAppRecommendations);
    }

    [Fact]
    public void FreshSettingsRequireOnboardingWhileLegacyJsonSkipsIt()
    {
        Assert.False(new AppSettings().OnboardingCompleted);

        const string legacyJson = """{"Language":0,"FirewallEnabled":true}""";
        var legacy = JsonSerializer.Deserialize<AppSettings>(legacyJson)!;
        Assert.True(AppSettings.ApplyOnboardingDefault(legacy, legacyJson));
        Assert.True(legacy.OnboardingCompleted);

        const string pendingJson = """{"OnboardingCompleted":false}""";
        var pending = JsonSerializer.Deserialize<AppSettings>(pendingJson)!;
        Assert.False(AppSettings.ApplyOnboardingDefault(pending, pendingJson));
        Assert.False(pending.OnboardingCompleted);
    }
}
