using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CyberWall.Common.Settings;
using CyberWall.Common.Geo;
using CyberWall.UI.Controls;
using CyberWall.UI.Services;

namespace CyberWall.Tests;

public class CountryFlagMarkTests
{
    private const string OriginalMarkup = """
            <Border xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" x:Name="UnknownFlagBorder" Width="20" Height="13" CornerRadius="2.5"
                    Background="#134E7A"
                    BorderBrush="#266B9E" BorderThickness="0.7"
                    HorizontalAlignment="Center" VerticalAlignment="Center"
                    SnapsToDevicePixels="True" Visibility="Visible" ClipToBounds="True">
                <Viewbox Stretch="Uniform" Margin="1,0.5">
                    <Canvas Width="48" Height="32">
                        <Path Fill="#4ADE80" Data="M 3,4 C 4,2 11,2 14,3.5 C 16,5 15,9 12,10.5 C 12,12.5 10,14 8,13.5 C 5,13.5 3.5,10 3,7 Z M 16,1.5 C 17.5,1.5 18,3 17,4 C 16,4 15,3 16,1.5 Z M 9,15 C 11,15 14,16.5 13.5,20 C 13,23.5 11,27 9.5,27 C 8,27 7.5,19 9,15 Z M 20,3.5 C 22,3 25,4 25,6 C 24,8 21,8 20,6.5 Z M 20,9.5 C 24,9.5 27,11.5 26,16 C 25,20 23,22.5 21.5,22.5 C 19.5,20.5 19,14 20,9.5 Z M 26,3.5 C 33,2.5 42,3.5 44,7 C 41,9.5 38,9 37,11.5 C 34,13.5 31,11.5 30,13 C 28,11 26.5,7 26,3.5 Z M 35,19 C 39.5,19 41,21.5 40,23.5 C 37,25 34.5,23.5 34.5,21.5 Z"/>
                    </Canvas>
                </Viewbox>
            </Border>
        """;

    [Fact]
    public void UnknownMapKeepsCountryAndFilterStateAndFollowsEveryTheme()
    {
        PromptStackWindowTests.RunInSta(() =>
        {
            var themeBefore = ThemeManager.CurrentTheme;
            try
            {
                foreach (var theme in Enum.GetValues<AppTheme>())
                {
                    ThemeManager.Apply(theme);
                    var mark = new CountryFlagMark();
                    mark.HasCountry = true;
                    mark.CountryCode = "CO";
                    Assert.Equal(Visibility.Visible, mark.FlagImage.Visibility);
                    Assert.Equal(Visibility.Collapsed, mark.UnknownFlagBorder.Visibility);
                    mark.Apply(GeoResult.Unknown);
                    Assert.Equal(Visibility.Collapsed, mark.FlagImage.Visibility);
                    Assert.Equal(Visibility.Visible, mark.UnknownFlagBorder.Visibility);
                    Assert.Equal(CountryDisplay.Label(GeoResult.Unknown), mark.ToolTip);
                    mark.BadgeText = "3";
                    mark.IsFilterActive = true;
                    Assert.Equal(Visibility.Visible, mark.CountBadgeBorder.Visibility);
                    Assert.Equal(Visibility.Visible, mark.ActiveFilterRing.Visibility);
                    var palette = ThemeManager.Get(theme);
                    Assert.Equal((Color)ColorConverter.ConvertFromString(palette.WorldMapOcean), ((SolidColorBrush)mark.UnknownFlagBorder.Background).Color);
                    Assert.Equal((Color)ColorConverter.ConvertFromString(palette.WorldMapLand), ((SolidColorBrush)mark.FindResource("WorldMapLandBrush")).Color);
                    var geometry = (Geometry)mark.FindResource("UnknownCountryMapGeometry");
                    foreach (var (longitude, latitude) in new[] { (-100d, 40d), (-60d, -10d), (20d, 50d), (20d, 0d), (100d, 40d), (135d, -25d), (-40d, 72d) })
                        Assert.True(geometry.FillContains(new Point((longitude + 180) / 7.5, (85 - latitude) / 7.5)), $"Missing land at {longitude}, {latitude}.");
                    foreach (var longitude in new[] { -150d, -30d, 80d })
                        Assert.False(geometry.FillContains(new Point((longitude + 180) / 7.5, 85 / 7.5)), $"Unexpected land in ocean at {longitude}.");
                    if (Environment.GetEnvironmentVariable("CYBERWALL_INDICATOR_PREVIEWS") != "1") continue;
                    var panel = new StackPanel { Margin = new Thickness(24), Width = 432 };
                    var heading = new TextBlock { Text = "País no identificado: mapamundi corregido", FontSize = 17, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 22) };
                    heading.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
                    panel.Children.Add(heading);
                    var columns = new Grid();
                    columns.ColumnDefinitions.Add(new ColumnDefinition());
                    columns.ColumnDefinitions.Add(new ColumnDefinition());
                    for (var column = 0; column < 2; column++)
                    {
                        var stack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
                        var label = new TextBlock { Text = column == 0 ? "Actual" : "Mapamundi corregido", FontSize = 13, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 16) };
                        label.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
                        stack.Children.Add(label);
                        UIElement MakeFlag() => column == 0 ? (UIElement)XamlReader.Parse(OriginalMarkup) : new CountryFlagMark { Height = 13, Width = 20 };
                        var actualSize = new Border { Height = 32, Width = 180, Child = MakeFlag() };
                        actualSize.SetResourceReference(Border.BackgroundProperty, "CardBrush");
                        stack.Children.Add(actualSize);
                        var sizeLabel = new TextBlock { Text = "Tamaño real (20 × 13)", FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 8, 0, 18) };
                        sizeLabel.SetResourceReference(TextBlock.ForegroundProperty, "SubTextBrush");
                        stack.Children.Add(sizeLabel);
                        stack.Children.Add(new Viewbox { Width = 160, Height = 104, Child = MakeFlag(), Stretch = Stretch.Uniform });
                        var zoomLabel = new TextBlock { Text = "Ampliado ×8", FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 12, 0, 0) };
                        zoomLabel.SetResourceReference(TextBlock.ForegroundProperty, "SubTextBrush");
                        stack.Children.Add(zoomLabel);
                        Grid.SetColumn(stack, column);
                        columns.Children.Add(stack);
                    }
                    panel.Children.Add(columns);
                    var surface = new Border { Child = panel, Width = 480, UseLayoutRounding = true };
                    surface.SetResourceReference(Border.BackgroundProperty, "BgBrush");
                    surface.Measure(new Size(480, double.PositiveInfinity));
                    surface.Arrange(new Rect(surface.DesiredSize));
                    surface.UpdateLayout();
                    var image = new RenderTargetBitmap(480, (int)Math.Ceiling(surface.ActualHeight), 96, 96, PixelFormats.Pbgra32);
                    image.Render(surface);
                    var encoder = new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(image));
                    using var stream = File.Create(Path.Combine(AppContext.BaseDirectory, $"country-map-preview-{theme}.png"));
                    encoder.Save(stream);
                }
            }
            finally { ThemeManager.Apply(themeBefore); }
        });
    }
}
