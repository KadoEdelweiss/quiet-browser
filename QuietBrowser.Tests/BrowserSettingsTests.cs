using QuietBrowser.Core;

namespace QuietBrowser.Tests;

public sealed class BrowserSettingsTests
{
    [Fact]
    public void Normalize_ClampsResourceSettings()
    {
        var settings = new BrowserSettings
        {
            MaxTabs = 200,
            SuspendAfterSeconds = 2,
            HomeUrl = "example.com"
        }.Normalize();

        Assert.Equal(24, settings.MaxTabs);
        Assert.Equal(15, settings.SuspendAfterSeconds);
        Assert.Equal("https://example.com", settings.HomeUrl);
    }

    [Fact]
    public void UrlTools_TurnsSearchTextIntoDuckDuckGoUrl()
    {
        var url = UrlTools.Normalize("memory efficient browser");

        Assert.StartsWith("https://duckduckgo.com/?q=", url);
    }
}
