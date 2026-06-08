using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using QuietBrowser.Core;

namespace QuietBrowser.App;

public sealed class BrowserTab
{
    private readonly Func<BrowserSettings> _settingsProvider;
    private readonly CoreWebView2Environment _environment;

    public BrowserTab(string url, Func<BrowserSettings> settingsProvider, CoreWebView2Environment environment)
    {
        Id = Guid.NewGuid();
        Url = UrlTools.Normalize(url);
        Title = "New tab";
        LastActiveAt = DateTimeOffset.UtcNow;
        _settingsProvider = settingsProvider;
        _environment = environment;
    }

    public Guid Id { get; }
    public string Url { get; private set; }
    public string Title { get; private set; }
    public DateTimeOffset LastActiveAt { get; private set; }
    public bool IsSuspended => WebView is null;
    public WebView2? WebView { get; private set; }

    public async Task<WebView2> EnsureWebViewAsync()
    {
        if (WebView is not null)
        {
            MarkActive();
            return WebView;
        }

        var webView = new WebView2 { Dock = DockStyle.Fill };
        await webView.EnsureCoreWebView2Async(_environment);
        Configure(webView);
        webView.Source = new Uri(Url);
        WebView = webView;
        MarkActive();
        return webView;
    }

    public void Navigate(string input)
    {
        Url = UrlTools.Normalize(input);
        if (WebView?.CoreWebView2 is not null)
        {
            WebView.CoreWebView2.Navigate(Url);
        }
    }

    public void MarkActive() => LastActiveAt = DateTimeOffset.UtcNow;

    public void Suspend()
    {
        if (WebView is null)
        {
            return;
        }

        Url = WebView.Source?.ToString() ?? Url;
        WebView.Dispose();
        WebView = null;
    }

    private void Configure(WebView2 webView)
    {
        var settings = _settingsProvider().Normalize();
        var core = webView.CoreWebView2;
        core.Settings.AreDefaultContextMenusEnabled = false;
        core.Settings.AreDevToolsEnabled = false;
        core.Settings.IsStatusBarEnabled = false;
        core.Settings.IsScriptEnabled = !settings.DisableJavaScript;
        core.Settings.IsGeneralAutofillEnabled = false;
        core.Settings.IsPasswordAutosaveEnabled = false;

        core.NavigationStarting += (_, args) => Url = args.Uri;
        core.DocumentTitleChanged += (_, _) =>
        {
            Title = string.IsNullOrWhiteSpace(core.DocumentTitle) ? "Untitled" : core.DocumentTitle;
        };

        core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.Image);
        core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.Media);
        core.WebResourceRequested += (_, args) =>
        {
            var kind = args.ResourceContext switch
            {
                CoreWebView2WebResourceContext.Image => ResourceKind.Image,
                CoreWebView2WebResourceContext.Media => ResourceKind.Media,
                _ => ResourceKind.Other
            };
            if (new ResourcePolicy(settings).ShouldBlock(args.Request.Uri, kind))
            {
                args.Response = core.Environment.CreateWebResourceResponse(null, 204, "No Content", null);
            }
        };
    }
}
