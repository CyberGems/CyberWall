using System.Globalization;
using CyberWall.Common.I18n;

namespace CyberWall.Common.Geo;

public static class CountryDisplay
{
    // Country names come from the Windows region data, resolved against the
    // culture of the active interface language, so all six languages get their
    // own names without a hand-written table per language.
    private static readonly Dictionary<(string Code, string Language), string> Cache = new();

    public static string Name(string iso)
    {
        if (string.IsNullOrWhiteSpace(iso)) return iso;
        var code = iso.Trim().ToUpperInvariant();
        var language = Strings.Current;

        if (Cache.TryGetValue((code, language.Code), out var cached))
        {
            return cached;
        }

        var name = Resolve(code, language);
        Cache[(code, language.Code)] = name;
        return name;
    }

    private static string Resolve(string code, Lang language)
    {
        // RegionInfo builds its display name from the current culture, so the
        // lookup runs under the language culture and the previous one is
        // restored immediately afterwards.
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(language.CultureName);
            var region = new RegionInfo(code);
            return string.IsNullOrWhiteSpace(region.DisplayName) ? region.EnglishName : region.DisplayName;
        }
        catch
        {
            return code;
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    public static string Label(GeoResult result) => result.Kind switch
    {
        GeoKind.Local => Strings.T("LocalNetwork"),
        GeoKind.Country when result.Iso2 is { Length: 2 } iso => Name(iso),
        _ => Strings.T("UnknownCountry")
    };
}
