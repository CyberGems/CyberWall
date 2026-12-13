using CyberWall.Common;
using CyberWall.Common.Geo;
using CyberWall.Common.Models;

namespace CyberWall.UI.Views;

/// <summary>
/// One row of the connection log grid: the parsed event plus its display
/// strings, so the grid can bind without re-formatting on every refresh.
/// </summary>
public sealed class LogItem
{
    public string Timestamp { get; set; } = "";
    public Verdict Verdict { get; set; }
    public Direction Direction { get; set; }
    public string AppPath { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string RemoteEndpoint { get; set; } = "";
    public string ProcessId { get; set; } = "";
    public string RawLine { get; set; } = "";
    public GeoResult Geo { get; set; } = GeoResult.Unknown;
    public bool HasCountry => Geo.HasCountry;
    public string CountryCode => Geo.HasCountry ? Geo.Iso2 ?? "" : "";
    public string CountryLabel => CountryDisplay.Label(Geo);
}
