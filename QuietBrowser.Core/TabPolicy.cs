namespace QuietBrowser.Core;

public sealed class TabPolicy(BrowserSettings settings)
{
    private readonly BrowserSettings _settings = settings.Normalize();

    public bool CanOpenTab(int currentTabCount) => currentTabCount < _settings.MaxTabs;

    public bool ShouldSuspend(DateTimeOffset lastActiveAt, DateTimeOffset now, bool isActive, bool isAlreadySuspended)
    {
        if (!_settings.SuspendInactiveTabs || isActive || isAlreadySuspended)
        {
            return false;
        }

        return now - lastActiveAt >= TimeSpan.FromSeconds(_settings.SuspendAfterSeconds);
    }
}
