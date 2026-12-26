namespace CyberWall.UI.Services;

/// <summary>
/// Single source for the Help destinations shared by the tray menu, the
/// in-window More menu and the About footer.
/// </summary>
public static class HelpLinks
{
    public const string RepoUrl = "https://github.com/CyberGems/CyberWall";
    public const string WikiUrl = RepoUrl + "/wiki";
    public const string FaqUrl = WikiUrl + "/FAQ";
    public const string ChangelogUrl = RepoUrl + "/blob/master/CHANGELOG.md";
    public const string IssuesUrl = RepoUrl + "/issues";
    public const string ReleasesUrl = RepoUrl + "/releases";
    public const string WebsiteUrl = "https://cybergems.org";
    public const string DonateUrl = RepoUrl + "#%EF%B8%8F-donate";
}
