using System.IO;

namespace CyberWall.Common;

/// <summary>
/// Resolves the shared data directory that holds settings, rules, notifications,
/// backups, cached geo data and the engine recovery files.
/// <para>
/// Debug builds launched with <c>CYBERWALL_USER_DATA_DIR</c> set to an absolute path
/// use that directory instead. The desktop end-to-end test relies on it to run over a
/// throwaway profile without reading or writing the real machine-wide data. Release
/// builds ignore the variable, and an unset, relative or malformed value always falls
/// back to <c>%ProgramData%\CyberWall</c>.
/// </para>
/// </summary>
public static class AppDataPaths
{
    internal const string TestDirectoryVariable = "CYBERWALL_USER_DATA_DIR";

    /// <summary>Root directory for every shared data file.</summary>
    public static string RootDirectory => ResolveRootDirectory(ReadTestOverride());

    /// <summary>
    /// True only when a debug build is running against a test profile. Callers use it
    /// to skip machine-wide side effects such as firewall allow rules and startup tasks.
    /// </summary>
    public static bool UsesTestProfile => ReadTestOverride() is not null;

    private static string? ReadTestOverride()
    {
#if DEBUG
        return NormalizeOverride(Environment.GetEnvironmentVariable(TestDirectoryVariable));
#else
        return null;
#endif
    }

    /// <summary>
    /// Normalizes a test directory value. Only a fully qualified path is accepted:
    /// resolving a relative value against the process working directory would let a
    /// typo leak into an unrelated folder.
    /// </summary>
    internal static string? NormalizeOverride(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        var trimmed = value.Trim();
        if (!Path.IsPathFullyQualified(trimmed))
            return null;
        try
        {
            return Path.TrimEndingDirectorySeparator(Path.GetFullPath(trimmed));
        }
        catch (Exception)
        {
            return null;
        }
    }

    internal static string ResolveRootDirectory(string? testOverride)
    {
        if (testOverride is not null)
            return testOverride;
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "CyberWall");
    }
}
