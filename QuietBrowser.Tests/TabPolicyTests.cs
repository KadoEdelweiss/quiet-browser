using QuietBrowser.Core;

namespace QuietBrowser.Tests;

public sealed class TabPolicyTests
{
    [Fact]
    public void CanOpenTab_RespectsTabLimit()
    {
        var policy = new TabPolicy(new BrowserSettings { MaxTabs = 3 });

        Assert.True(policy.CanOpenTab(2));
        Assert.False(policy.CanOpenTab(3));
    }

    [Fact]
    public void ShouldSuspend_OnlyInactiveTabsAfterDelay()
    {
        var policy = new TabPolicy(new BrowserSettings { SuspendAfterSeconds = 30 });
        var now = DateTimeOffset.UtcNow;

        Assert.False(policy.ShouldSuspend(now.AddMinutes(-2), now, isActive: true, isAlreadySuspended: false));
        Assert.True(policy.ShouldSuspend(now.AddMinutes(-2), now, isActive: false, isAlreadySuspended: false));
    }
}
