using System.Diagnostics;
using Microsoft.Web.WebView2.Core;
using QuietBrowser.Core;

namespace QuietBrowser.App;

public sealed class MainForm : Form
{
    private readonly AppSettingsStore _settingsStore = new();
    private readonly List<BrowserTab> _tabs = [];
    private readonly FlowLayoutPanel _tabStrip = new();
    private readonly Panel _browserHost = new();
    private readonly TextBox _address = new();
    private readonly Label _memoryLabel = new();
    private readonly System.Windows.Forms.Timer _resourceTimer = new();
    private BrowserSettings _settings;
    private CoreWebView2Environment? _environment;
    private BrowserTab? _activeTab;

    public MainForm()
    {
        _settings = _settingsStore.Load();
        Text = "Quiet Browser";
        Width = 1200;
        Height = 760;
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;

        BuildUi();

        _resourceTimer.Interval = 3000;
        _resourceTimer.Tick += (_, _) => OnResourceTick();
        _resourceTimer.Start();

        Load += async (_, _) =>
        {
            await InitializeEnvironmentAsync();
            await OpenTabAsync(_settings.HomeUrl);
        };
        FormClosing += async (_, _) => await CleanupAsync();
        KeyDown += async (_, args) => await HandleShortcutsAsync(args);
    }

    private void BuildUi()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1 };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(8, 6, 8, 4), WrapContents = false };
        toolbar.Controls.Add(ToolButton("Home", (_, _) => _activeTab?.Navigate(_settings.HomeUrl)));
        toolbar.Controls.Add(ToolButton("Back", (_, _) => _activeTab?.WebView?.CoreWebView2?.GoBack()));
        toolbar.Controls.Add(ToolButton("Forward", (_, _) => _activeTab?.WebView?.CoreWebView2?.GoForward()));
        toolbar.Controls.Add(ToolButton("Reload", (_, _) => _activeTab?.WebView?.Reload()));
        toolbar.Controls.Add(ToolButton("New", async (_, _) => await OpenTabAsync(_settings.HomeUrl)));
        toolbar.Controls.Add(ToolButton("Suspend", (_, _) => SuspendActiveTab()));
        toolbar.Controls.Add(ToolButton("Settings", (_, _) => ShowSettings()));
        toolbar.Controls.Add(ToolButton("Trim", (_, _) => TrimBackgroundTabs()));
        _memoryLabel.AutoSize = true;
        _memoryLabel.Padding = new Padding(12, 8, 0, 0);
        toolbar.Controls.Add(_memoryLabel);

        _address.Width = 560;
        _address.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        _address.KeyDown += (_, args) =>
        {
            if (args.KeyCode == Keys.Enter && _activeTab is not null)
            {
                _activeTab.Navigate(_address.Text);
                args.SuppressKeyPress = true;
            }
        };
        toolbar.Controls.Add(_address);

        _tabStrip.Dock = DockStyle.Fill;
        _tabStrip.Padding = new Padding(8, 4, 8, 4);
        _tabStrip.WrapContents = false;
        _tabStrip.AutoScroll = true;

        _browserHost.Dock = DockStyle.Fill;
        _browserHost.BackColor = Color.FromArgb(245, 247, 246);

        root.Controls.Add(toolbar, 0, 0);
        root.Controls.Add(_tabStrip, 0, 1);
        root.Controls.Add(_browserHost, 0, 2);
        Controls.Add(root);
    }

    private static Button ToolButton(string text, EventHandler handler)
    {
        var button = new Button { Text = text, Width = 78, Height = 28, Margin = new Padding(0, 0, 6, 0) };
        button.Click += handler;
        return button;
    }

    private async Task InitializeEnvironmentAsync()
    {
        var userDataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "QuietBrowser",
            "WebView2");

        var options = new CoreWebView2EnvironmentOptions(
            "--disable-background-networking --disable-notifications --disable-features=AutofillServerCommunication,MediaRouter");
        _environment = await CoreWebView2Environment.CreateAsync(null, userDataFolder, options);
    }

    private async Task OpenTabAsync(string url)
    {
        if (_environment is null)
        {
            return;
        }

        if (!new TabPolicy(_settings).CanOpenTab(_tabs.Count))
        {
            MessageBox.Show($"Tab limit reached ({_settings.MaxTabs}). Close or suspend tabs before opening more.", "Quiet Browser");
            return;
        }

        var tab = new BrowserTab(url, () => _settings, _environment);
        _tabs.Add(tab);
        await ActivateTabAsync(tab);
        RenderTabs();
    }

    private async Task ActivateTabAsync(BrowserTab tab)
    {
        _activeTab = tab;
        _browserHost.Controls.Clear();
        var webView = await tab.EnsureWebViewAsync();
        _browserHost.Controls.Add(webView);
        _address.Text = tab.Url;
        RenderTabs();
    }

    private void RenderTabs()
    {
        _tabStrip.Controls.Clear();
        foreach (var tab in _tabs)
        {
            var label = tab.IsSuspended ? $"[sleep] {tab.Title}" : tab.Title;
            var button = new Button
            {
                Text = label.Length > 24 ? string.Concat(label.AsSpan(0, 23), "...") : label,
                Width = 150,
                Height = 28,
                BackColor = tab == _activeTab ? Color.FromArgb(221, 239, 231) : SystemColors.Control,
            };
            button.Click += async (_, _) => await ActivateTabAsync(tab);

            var close = new Button { Text = "x", Width = 28, Height = 28 };
            close.Click += (_, _) => CloseTab(tab);
            _tabStrip.Controls.Add(button);
            _tabStrip.Controls.Add(close);
        }
    }

    private void CloseTab(BrowserTab tab)
    {
        tab.Suspend();
        _tabs.Remove(tab);
        if (_activeTab == tab)
        {
            _activeTab = null;
            _browserHost.Controls.Clear();
            if (_tabs.Count > 0)
            {
                _ = ActivateTabAsync(_tabs[^1]);
            }
        }
        RenderTabs();
    }

    private void SuspendActiveTab()
    {
        if (_activeTab is null)
        {
            return;
        }

        _activeTab.Suspend();
        _browserHost.Controls.Clear();
        _browserHost.Controls.Add(new Label
        {
            Text = "Tab suspended. Click its tab button to wake it.",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
        });
        RenderTabs();
        UpdateMemoryLabel();
    }

    private void TrimBackgroundTabs()
    {
        foreach (var tab in _tabs.Where(tab => tab != _activeTab))
        {
            tab.Suspend();
        }
        RenderTabs();
        UpdateMemoryLabel();
    }

    private void OnResourceTick()
    {
        var now = DateTimeOffset.UtcNow;
        var policy = new TabPolicy(_settings);
        foreach (var tab in _tabs.Where(tab => policy.ShouldSuspend(tab.LastActiveAt, now, tab == _activeTab, tab.IsSuspended)))
        {
            tab.Suspend();
        }
        RenderTabs();
        UpdateMemoryLabel();
    }

    private void UpdateMemoryLabel()
    {
        using var process = Process.GetCurrentProcess();
        var appMemory = process.PrivateMemorySize64;
        var webViewMemory = Process.GetProcessesByName("msedgewebview2")
            .Sum(webProcess =>
            {
                try
                {
                    using (webProcess)
                    {
                        return webProcess.PrivateMemorySize64;
                    }
                }
                catch
                {
                    return 0;
                }
            });

        var activeTabs = _tabs.Count(tab => !tab.IsSuspended);
        var sleepingTabs = _tabs.Count - activeTabs;
        _memoryLabel.Text =
            $"Tabs {activeTabs} active / {sleepingTabs} sleep | App {MemoryFormat.ToReadableSize(appMemory)} | WebView {MemoryFormat.ToReadableSize(webViewMemory)}";
    }

    private void ShowSettings()
    {
        using var form = new SettingsForm(_settings);
        if (form.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        _settings = form.Settings.Normalize();
        _settingsStore.Save(_settings);
        MessageBox.Show("Settings saved. Existing tabs keep their current engine settings until reloaded.", "Quiet Browser");
    }

    private async Task CleanupAsync()
    {
        if (_settings.ClearCacheOnExit && _activeTab?.WebView?.CoreWebView2?.Profile is not null)
        {
            await _activeTab.WebView.CoreWebView2.Profile.ClearBrowsingDataAsync();
        }
    }

    private async Task HandleShortcutsAsync(KeyEventArgs args)
    {
        if (args.Control && args.KeyCode == Keys.L)
        {
            _address.Focus();
            _address.SelectAll();
            args.SuppressKeyPress = true;
            return;
        }

        if (args.Control && args.KeyCode == Keys.T)
        {
            await OpenTabAsync(_settings.HomeUrl);
            args.SuppressKeyPress = true;
            return;
        }

        if (args.Control && args.KeyCode == Keys.W && _activeTab is not null)
        {
            CloseTab(_activeTab);
            args.SuppressKeyPress = true;
            return;
        }

        if (args.Control && args.Shift && args.KeyCode == Keys.T)
        {
            TrimBackgroundTabs();
            args.SuppressKeyPress = true;
            return;
        }

        if (args.Control && args.KeyCode == Keys.R)
        {
            _activeTab?.WebView?.Reload();
            args.SuppressKeyPress = true;
        }
    }
}
