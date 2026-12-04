using System.Globalization;

namespace CyberWall.Common.I18n;

/// <summary>
/// The only place the supported languages exist. Everything else (settings
/// resolution, the language pickers, the catalog loader, the installer guard)
/// derives its list from here, so adding or removing a language is a one-file
/// change. The installer repeats the names by necessity, and
/// <c>scripts/check-i18n.ps1</c> fails when the two disagree.
/// </summary>
public static class Languages
{
    public static Lang English { get; } = new(
        code: "en",
        englishName: "English",
        nativeName: "English",
        cultureName: "en-US",
        lcid: 0x0409,
        innoName: "english",
        innoMessagesFile: @"compiler:Default.isl",
        releaseNotesDetailsPattern: "english|inglés",
        aliases: ["eng", "en-us", "en-gb", "inglés", "ingles"]);

    public static Lang Spanish { get; } = new(
        code: "es",
        englishName: "Spanish",
        nativeName: "Español",
        cultureName: "es-ES",
        lcid: 0x0C0A,
        innoName: "spanish",
        innoMessagesFile: @"compiler:Languages\Spanish.isl",
        releaseNotesDetailsPattern: "español|spanish|espanol",
        aliases: ["spa", "es-es", "español", "espanol"]);

    public static Lang German { get; } = new(
        code: "de",
        englishName: "German",
        nativeName: "Deutsch",
        cultureName: "de-DE",
        lcid: 0x0407,
        innoName: "german",
        innoMessagesFile: @"compiler:Languages\German.isl",
        releaseNotesDetailsPattern: "deutsch|german",
        aliases: ["deu", "ger", "de-de", "deutsch"]);

    public static Lang French { get; } = new(
        code: "fr",
        englishName: "French",
        nativeName: "Français",
        cultureName: "fr-FR",
        lcid: 0x040C,
        innoName: "french",
        innoMessagesFile: @"compiler:Languages\French.isl",
        releaseNotesDetailsPattern: "français|french|francais",
        aliases: ["fra", "fre", "fr-fr", "français", "francais"]);

    public static Lang Italian { get; } = new(
        code: "it",
        englishName: "Italian",
        nativeName: "Italiano",
        cultureName: "it-IT",
        lcid: 0x0410,
        innoName: "italian",
        innoMessagesFile: @"compiler:Languages\Italian.isl",
        releaseNotesDetailsPattern: "italiano|italian",
        aliases: ["ita", "it-it", "italiano"]);

    public static Lang PortugueseBrazil { get; } = new(
        code: "pt-BR",
        englishName: "Portuguese (Brazil)",
        nativeName: "Português (Brasil)",
        cultureName: "pt-BR",
        lcid: 0x0416,
        innoName: "brazilianportuguese",
        innoMessagesFile: @"compiler:Languages\BrazilianPortuguese.isl",
        releaseNotesDetailsPattern: "português|portuguese|portugues",
        aliases: ["pt", "pt-br", "pt_br", "português", "portugues", "brazilianportuguese"]);

    /// <summary>Shipped languages in display order; English is the reference and the fallback.</summary>
    public static IReadOnlyList<Lang> All { get; } =
        [English, Spanish, German, French, Italian, PortugueseBrazil];

    /// <summary>The reference language, used whenever a value cannot be resolved.</summary>
    public static Lang Default => English;

    /// <summary>
    /// Resolves a stored value, an English name, a native name or a culture code.
    /// Returns null for an unknown value; the caller decides what to do with it.
    /// </summary>
    public static Lang? Find(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        foreach (var language in All)
        {
            if (Matches(language.Code, trimmed)
                || Matches(language.EnglishName, trimmed)
                || Matches(language.NativeName, trimmed)
                || Matches(language.CultureName, trimmed)
                || Matches(language.InnoName, trimmed))
            {
                return language;
            }

            foreach (var alias in language.Aliases)
            {
                if (Matches(alias, trimmed))
                {
                    return language;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Maps the operating system UI culture onto a shipped language, so a first
    /// run starts in the language the user already sees in Windows. Any culture
    /// that is not shipped falls back to <see cref="Default"/>.
    /// </summary>
    public static Lang FromCulture(CultureInfo culture)
    {
        for (var current = culture; current is not null && !string.IsNullOrEmpty(current.Name); current = current.Parent)
        {
            foreach (var language in All)
            {
                if (string.Equals(language.CultureName, current.Name, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(language.Code, current.Name, StringComparison.OrdinalIgnoreCase))
                {
                    return language;
                }
            }

            if (Matches(languageCode: current.TwoLetterISOLanguageName) is { } match)
            {
                return match;
            }
        }

        return Default;
    }

    private static Lang? Matches(string languageCode)
    {
        foreach (var language in All)
        {
            if (string.Equals(language.Code, languageCode, StringComparison.OrdinalIgnoreCase))
            {
                return language;
            }
        }

        return null;
    }

    private static bool Matches(string candidate, string value) =>
        string.Equals(candidate, value, StringComparison.OrdinalIgnoreCase);
}
