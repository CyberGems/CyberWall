using CyberWall.Common;

namespace CyberWall.Tests;

/// <summary>
/// The data-root resolver keeps the real ProgramData profile as the default and
/// only redirects debug builds that carry a fully qualified test directory, so a
/// typo or a release launch can never point the app at another folder.
/// </summary>
public class AppDataPathsTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(@"relative\profile")]
    [InlineData("relative/profile")]
    public void RelativeOrEmptyOverridesAreIgnored(string? value)
    {
        Assert.Null(AppDataPaths.NormalizeOverride(value));
    }

    [Fact]
    public void AnAbsoluteOverrideIsNormalizedWithoutATrailingSeparator()
    {
        var directory = Path.Combine(Path.GetTempPath(), "cyberwall-e2e-" + Guid.NewGuid().ToString("N"));
        var withSeparator = directory + Path.DirectorySeparatorChar;

        var normalized = AppDataPaths.NormalizeOverride("  " + withSeparator + "  ");

        Assert.Equal(Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory)), normalized);
    }

    [Fact]
    public void TheDefaultRootUsesProgramDataWhenNoOverrideIsPresent()
    {
        var expected = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "CyberWall");

        Assert.Equal(expected, AppDataPaths.ResolveRootDirectory(null));
    }

    [Fact]
    public void AnOverrideReplacesTheDefaultRoot()
    {
        var directory = Path.Combine(Path.GetTempPath(), "cyberwall-e2e-root");

        Assert.Equal(directory, AppDataPaths.ResolveRootDirectory(directory));
    }

#if DEBUG
    [Fact]
    public void TheTestProfileIsOnlyActiveWithAFullyQualifiedDirectoryInDebugBuilds()
    {
        var variable = AppDataPaths.TestDirectoryVariable;
        var previous = Environment.GetEnvironmentVariable(variable);
        var directory = Path.Combine(Path.GetTempPath(), "cyberwall-e2e-" + Guid.NewGuid().ToString("N"));
        try
        {
            Environment.SetEnvironmentVariable(variable, null);
            Assert.False(AppDataPaths.UsesTestProfile);

            Environment.SetEnvironmentVariable(variable, @"relative\profile");
            Assert.False(AppDataPaths.UsesTestProfile);

            Environment.SetEnvironmentVariable(variable, directory);
            Assert.True(AppDataPaths.UsesTestProfile);
            Assert.Equal(
                Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory)),
                AppDataPaths.RootDirectory);
        }
        finally
        {
            Environment.SetEnvironmentVariable(variable, previous);
        }
    }
#endif
}
