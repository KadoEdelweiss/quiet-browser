using QuietBrowser.Core;

namespace QuietBrowser.Tests;

public sealed class ResourcePolicyTests
{
    [Fact]
    public void ShouldBlock_Media_WhenMediaBlockingEnabled()
    {
        var policy = new ResourcePolicy(new BrowserSettings { BlockMedia = true });

        Assert.True(policy.ShouldBlock("https://site.test/video.mp4", ResourceKind.Media));
    }

    [Fact]
    public void ShouldBlock_Images_WhenImageBlockingEnabled()
    {
        var policy = new ResourcePolicy(new BrowserSettings { BlockImages = true });

        Assert.True(policy.ShouldBlock("https://site.test/image.jpg", ResourceKind.Image));
    }
}
