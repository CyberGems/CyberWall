using System.Globalization;

namespace CyberWall.Common.I18n;

/// <summary>
/// One supported interface language. Values are created only by the
/// <see cref="Languages"/> registry, so the six languages exist in one place and
/// every consumer (settings, pickers, installer guard) reads the same data.
/// </summary>
public sealed class Lang : IEquatable<Lang>
{
    internal Lang(
        string code,
        string englishName,
        string nativeName,
        string cultureName,
        int lcid,
        string innoName,
        string innoMessagesFile,
        string? releaseNotesDetailsPattern,
        string[] aliases)
    {
        Code = code;
        EnglishName = englishName;
        NativeName = nativeName;
        CultureName = cultureName;
        Lcid = lcid;
        InnoName = innoName;
        InnoMessagesFile = innoMessagesFile;
        ReleaseNotesDetailsPattern = releaseNotesDetailsPattern;
        Aliases = aliases;
    }

    /// <summary>Stable identifier stored in settings and used as the catalog name.</summary>
    public string Code { get; }

    /// <summary>English name, accepted when resolving a stored value.</summary>
    public string EnglishName { get; }

    /// <summary>Name shown in the language pickers, in the language itself.</summary>
    public string NativeName { get; }

    /// <summary>Culture name used for formatting and for the OS lookup.</summary>
    public string CultureName { get; }

    /// <summary>Windows LCID, for the installer and native APIs.</summary>
    public int Lcid { get; }

    /// <summary>Section name shared by the Inno Setup [Languages] and [CustomMessages] entries.</summary>
    public string InnoName { get; }

    /// <summary>Messages file the installer uses for this language.</summary>
    public string InnoMessagesFile { get; }

    /// <summary>
    /// Title pattern that finds this language's block in a release body, or
    /// null when the release notes only carry the English block.
    /// </summary>
    public string? ReleaseNotesDetailsPattern { get; }

    /// <summary>Additional spellings accepted from older settings files.</summary>
    public IReadOnlyList<string> Aliases { get; }

    public static IReadOnlyList<Lang> All => Languages.All;

    public static Lang English => Languages.English;

    public static Lang Spanish => Languages.Spanish;

    public static Lang German => Languages.German;

    public static Lang French => Languages.French;

    public static Lang Italian => Languages.Italian;

    public static Lang PortugueseBrazil => Languages.PortugueseBrazil;

    public bool Equals(Lang? other) =>
        other is not null && string.Equals(Code, other.Code, StringComparison.Ordinal);

    public override bool Equals(object? obj) => obj is Lang other && Equals(other);

    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Code);

    public override string ToString() => Code;
}
