namespace QuietBrowser.Core;

public sealed record BrowserSettings
{
    public int MaxTabs { get; init; } = 10;
    public bool SuspendInactiveTabs { get; init; } = true;
    public int SuspendAfterSeconds { get; init; } = 90;
    public bool BlockImages { get; init; }
    public bool BlockMedia { get; init; } = true;
    public bool DisableJavaScript { get; init; }
    public bool ClearCacheOnExit { get; init; }
    public string HomeUrl { get; init; } = "https://example.com";

    public BrowserSettings Normalize()
    {
        return this with
        {
            MaxTabs = Math.Clamp(MaxTabs, 1, 24),
            SuspendAfterSeconds = Math.Clamp(SuspendAfterSeconds, 15, 3600),
            HomeUrl = UrlTools.Normalize(HomeUrl),
        };
    }
}
