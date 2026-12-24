using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CyberWall.UI;

internal sealed record SuiteApp(string Slug, string Name, string PitchKey, string Site);

/// <summary>
/// Catalog of the CyberGems suite, loaded from the embedded
/// <c>Assets/Suite/suite.json</c> manifest (the canonical copy shipped by
/// CyberLauncher). Slug, name and site come from the manifest; the short
/// localized description stays with the <c>Suite_{slug}</c> locale keys
/// resolved through <see cref="CyberWall.Common.I18n.Strings"/>. The host
/// app itself is excluded.
/// </summary>
internal static class SuiteCatalog
{
    private const string HostSlug = "cyberwall";

    public static IReadOnlyList<SuiteApp> Others { get; } = Load();

    public static IReadOnlyList<SuiteApp> Pick(int count)
    {
        var pool = Others.ToArray();
        Random.Shared.Shuffle(pool);
        return pool.Take(count).ToArray();
    }

    private static IReadOnlyList<SuiteApp> Load()
    {
        using var stream = typeof(SuiteCatalog).Assembly
            .GetManifestResourceStream("CyberWall.UI.Assets.Suite.suite.json");
        if (stream is null)
        {
            return [];
        }

        try
        {
            using var reader = new StreamReader(stream);
            var manifest = JsonSerializer.Deserialize<SuiteManifest>(reader.ReadToEnd());
            if (manifest?.Apps is null)
            {
                return [];
            }

            return manifest.Apps
                .Where(app => !string.IsNullOrWhiteSpace(app.Slug)
                    && !string.IsNullOrWhiteSpace(app.Name)
                    && !string.IsNullOrWhiteSpace(app.Site)
                    && !string.Equals(app.Slug, HostSlug, StringComparison.OrdinalIgnoreCase))
                .Select(app => new SuiteApp(app.Slug, app.Name, $"Suite_{app.Slug}", app.Site))
                .ToArray();
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private sealed class SuiteManifest
    {
        [JsonPropertyName("apps")]
        public SuiteEntry[]? Apps { get; set; }
    }

    private sealed class SuiteEntry
    {
        [JsonPropertyName("slug")]
        public string Slug { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("site")]
        public string Site { get; set; } = string.Empty;
    }
}
