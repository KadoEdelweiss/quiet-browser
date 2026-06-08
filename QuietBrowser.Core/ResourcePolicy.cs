namespace QuietBrowser.Core;

public sealed class ResourcePolicy(BrowserSettings settings)
{
    private static readonly HashSet<string> BlockedMediaExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp4", ".webm", ".mov", ".m4v", ".mp3", ".wav", ".ogg", ".flac", ".avi"
    };

    private static readonly HashSet<string> BlockedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".gif", ".webp", ".avif", ".svg", ".bmp", ".ico"
    };

    public bool ShouldBlock(string uri, ResourceKind kind)
    {
        if (!Uri.TryCreate(uri, UriKind.Absolute, out var parsed))
        {
            return false;
        }

        var extension = Path.GetExtension(parsed.AbsolutePath);
        return kind switch
        {
            ResourceKind.Image => settings.BlockImages,
            ResourceKind.Media => settings.BlockMedia,
            _ => (settings.BlockImages && BlockedImageExtensions.Contains(extension))
                || (settings.BlockMedia && BlockedMediaExtensions.Contains(extension)),
        };
    }
}

public enum ResourceKind
{
    Other,
    Image,
    Media
}
