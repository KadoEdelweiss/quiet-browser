namespace QuietBrowser.Core;

public static class UrlTools
{
    public static string Normalize(string value)
    {
        var trimmed = value.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            return "about:blank";
        }

        if (trimmed.Equals("about:blank", StringComparison.OrdinalIgnoreCase))
        {
            return "about:blank";
        }

        if (Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) && !string.IsNullOrWhiteSpace(uri.Scheme))
        {
            return uri.ToString();
        }

        if (trimmed.Contains('.') && !trimmed.Contains(' '))
        {
            return $"https://{trimmed}";
        }

        return $"https://duckduckgo.com/?q={Uri.EscapeDataString(trimmed)}";
    }
}
