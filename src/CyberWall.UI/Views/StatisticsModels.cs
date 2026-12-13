using System.Globalization;

namespace CyberWall.UI.Views;

/// <summary>
/// The period the statistics dashboard aggregates over.
/// </summary>
public enum StatPeriod
{
    Today,
    Last24Hours,
    Last7Days,
    Last30Days,
    AllTime
}

/// <summary>
/// The verdict filter shown above the statistics dashboard.
/// </summary>
public enum StatVerdictFilter
{
    All,
    BlockedOnly,
    AllowedOnly
}

/// <summary>
/// One row of a statistics ranking: an app or a country, with its count and the
/// share of the filtered window it represents.
/// </summary>
public sealed class StatItem
{
    public string Name { get; set; } = "";
    public string Subtitle { get; set; } = "";
    public string IconPath { get; set; } = "";
    public string CountryCode { get; set; } = "";
    public bool HasCountry { get; set; }
    public string CountryLabel { get; set; } = "";
    public int Count { get; set; }
    public int BlockedCount { get; set; }
    public int AllowedCount { get; set; }
    public double Percentage { get; set; }
    public string PercentageFormatted => $"{Percentage:F1}%";
    public string CountFormatted => Count.ToString("N0", CultureInfo.CurrentCulture);
    public string TooltipText { get; set; } = "";
}
