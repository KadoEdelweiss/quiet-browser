using System.Diagnostics;
using Microsoft.Web.WebView2.Core;
using QuietBrowser.Core;

namespace QuietBrowser.App;

public sealed class MainForm : Form
{
    private static readonly Color WindowBackground = Color.FromArgb(241, 243, 244);
    private static readonly Color Surface = Color.White;
    private static readonly Color ActiveTab = Color.White;
    private static readonly Color InactiveTab = Color.FromArgb(226, 229, 233);
    private static readonly Color Accent = Color.FromArgb(26, 115, 232);
    private static readonly Color MutedText = Color.FromArgb(95, 99, 104);

    private readonly AppSettingsStore _settingsStore = new();
    private readonly List<BrowserTab> _tabs = [];
    private readonly FlowLayoutPanel _tabStrip = new();
    private readonly Panel _browserHost = new();
    private readonly TextBox _address = new();
    private readonly Label _memoryLabel = new();
    private readonly Label _tabStatus = new();
    private readonly System.Windows.Forms.Timer _resourceTimer = new();
    private BrowserSettings _settings;
    private CoreWebView2Environment? _environment;
    private BrowserTab? _activeTab;

    public MainForm()
    {
        _settings = _settingsStore.Load();
        Text = "Quiet Browser";
        Width = 1240;
        Height = 780;
        MinimumSize = new Size(900, 560);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = WindowBackground;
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
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 4,
            ColumnCount = 1,
            BackColor = WindowBackground,
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));

        _tabStrip.Dock = DockStyle.Fill;
        _tabStrip.Padding = new Padding(10, 7, 10, 0);
        _tabStrip.WrapContents = false;
        _tabStrip.AutoScroll = true;
        _tabStrip.BackColor = WindowBackground;

        var toolbar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 9,
            Padding = new Padding(10, 5, 10, 7),
            BackColor = Surface,
        };
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 38));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 38));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 38));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 38));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 84));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 94));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 44));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));

        toolbar.Controls.Add(IconButton("←", "Назад", (_, _) => _activeTab?.WebView?.CoreWebView2?.GoBack()), 0, 0);
        toolbar.Controls.Add(IconButton("→", "Вперед", (_, _) => _activeTab?.WebView?.CoreWebView2?.GoForward()), 1, 0);
        toolbar.Controls.Add(IconButton("⟳", "Обновить", (_, _) => _activeTab?.WebView?.Reload()), 2, 0);
        toolbar.Controls.Add(IconButton("⌂", "Домой", (_, _) => _activeTab?.Navigate(_settings.HomeUrl)), 3, 0);
        toolbar.Controls.Add(AddressBox(), 4, 0);
        toolbar.Controls.Add(TextButton("Сон", (_, _) => SuspendActiveTab()), 5, 0);
        toolbar.Controls.Add(TextButton("Очистить", (_, _) => TrimBackgroundTabs()), 6, 0);
        toolbar.Controls.Add(IconButton("⚙", "Настройки", (_, _) => ShowSettings()), 7, 0);

        _memoryLabel.Dock = DockStyle.Fill;
        _memoryLabel.ForeColor = MutedText;
        _memoryLabel.TextAlign = ContentAlignment.MiddleRight;
        _memoryLabel.Font = new Font("Segoe UI", 8.5f);
        toolbar.Controls.Add(_memoryLabel, 8, 0);

        _browserHost.Dock = DockStyle.Fill;
        _browserHost.BackColor = Surface;
        _browserHost.Padding = new Padding(0);

        var status = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(250, 250, 250),
            ColumnCount = 2,
            Padding = new Padding(12, 0, 12, 0),
        };
        status.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        status.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));

        _tabStatus.Dock = DockStyle.Fill;
        _tabStatus.ForeColor = MutedText;
        _tabStatus.TextAlign = ContentAlignment.MiddleLeft;
        _tabStatus.Font = new Font("Segoe UI", 8.5f);
        var hint = new Label
        {
            Dock = DockStyle.Fill,
            ForeColor = MutedText,
            TextAlign = ContentAlignment.MiddleRight,
            Font = new Font("Segoe UI", 8.5f),
            Text = "Ctrl+L адрес | Ctrl+T вкладка | Ctrl+W закрыть | Ctrl+Shift+T очистить фон",
        };
        status.Controls.Add(_tabStatus, 0, 0);
        status.Controls.Add(hint, 1, 0);

        root.Controls.Add(_tabStrip, 0, 0);
        root.Controls.Add(toolbar, 0, 1);
        root.Controls.Add(_browserHost, 0, 2);
        root.Controls.Add(status, 0, 3);
        Controls.Add(root);
    }

    private Panel AddressBox()
    {
        var wrapper = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(232, 234, 237),
            Padding = new Padding(14, 6, 14, 4),
            Margin = new Padding(8, 0, 10, 0),
        };
        _address.BorderStyle = BorderStyle.None;
        _address.Dock = DockStyle.Fill;
        _address.BackColor = wrapper.BackColor;
        _address.Font = new Font("Segoe UI", 10f);
        _address.KeyDown += (_, args) =>
        {
            if (args.KeyCode == Keys.Enter && _activeTab is not null)
            {
                _activeTab.Navigate(_address.Text);
                args.SuppressKeyPress = true;
            }
        };
        wrapper.Controls.Add(_address);
        return wrapper;
    }

    private static Button IconButton(string text, string tooltip, EventHandler handler)
    {
        var button = new Button
        {
            Text = text,
            Width = 34,
            Height = 34,
            FlatStyle = FlatStyle.Flat,
            BackColor = Surface,
            ForeColor = Color.FromArgb(60, 64, 67),
            Font = new Font("Segoe UI", 12f, FontStyle.Regular),
            Margin = new Padding(0, 0, 4, 0),
        };
        button.FlatAppearance.BorderSize = 0;
        button.Click += handler;
        new ToolTip().SetToolTip(button, tooltip);
        return button;
    }

    private static Button TextButton(string text, EventHandler handler)
    {
        var button = new Button
        {
            Text = text,
            Dock = DockStyle.Fill,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(232, 240, 254),
            ForeColor = Accent,
            Font = new Font("Segoe UI", 9f, FontStyle.Regular),
            Margin = new Padding(4, 1, 4, 1),
        };
        button.FlatAppearance.BorderSize = 0;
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
            MessageBox.Show(
                $"Достигнут лимит вкладок: {_settings.MaxTabs}. Закройте вкладку или отправьте фоновые вкладки в сон.",
                "Quiet Browser",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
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
        UpdateMemoryLabel();
    }

    private void RenderTabs()
    {
        _tabStrip.Controls.Clear();
        foreach (var tab in _tabs)
        {
            _tabStrip.Controls.Add(TabButton(tab));
        }

        _tabStrip.Controls.Add(NewTabButton());
    }

    private Control TabButton(BrowserTab tab)
    {
        var isActive = tab == _activeTab;
        var panel = new Panel
        {
            Width = 210,
            Height = 32,
            Margin = new Padding(0, 0, 6, 0),
            BackColor = isActive ? ActiveTab : InactiveTab,
            Padding = new Padding(10, 4, 4, 4),
        };

        var title = new Label
        {
            Text = TrimTitle(tab.IsSuspended ? $"сон · {tab.Title}" : tab.Title),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = tab.IsSuspended ? MutedText : Color.FromArgb(32, 33, 36),
            Font = new Font("Segoe UI", 9f),
        };
        title.Click += async (_, _) => await ActivateTabAsync(tab);

        var close = new Button
        {
            Text = "×",
            Dock = DockStyle.Right,
            Width = 28,
            FlatStyle = FlatStyle.Flat,
            BackColor = panel.BackColor,
            ForeColor = MutedText,
            Font = new Font("Segoe UI", 10f),
        };
        close.FlatAppearance.BorderSize = 0;
        close.Click += (_, _) => CloseTab(tab);

        panel.Click += async (_, _) => await ActivateTabAsync(tab);
        panel.Controls.Add(title);
        panel.Controls.Add(close);
        return panel;
    }

    private Control NewTabButton()
    {
        var button = new Button
        {
            Text = "+",
            Width = 36,
            Height = 32,
            FlatStyle = FlatStyle.Flat,
            BackColor = WindowBackground,
            ForeColor = Color.FromArgb(60, 64, 67),
            Font = new Font("Segoe UI", 13f),
            Margin = new Padding(0, 0, 6, 0),
        };
        button.FlatAppearance.BorderSize = 0;
        button.Click += async (_, _) => await OpenTabAsync(_settings.HomeUrl);
        new ToolTip().SetToolTip(button, "Новая вкладка");
        return button;
    }

    private static string TrimTitle(string value)
    {
        var title = string.IsNullOrWhiteSpace(value) ? "Новая вкладка" : value;
        return title.Length > 28 ? string.Concat(title.AsSpan(0, 27), "...") : title;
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
        UpdateMemoryLabel();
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
            Text = "Вкладка спит. Нажмите на нее сверху, чтобы разбудить.",
            Dock = DockStyle.Fill,
            ForeColor = MutedText,
            Font = new Font("Segoe UI", 12f),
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
        _tabStatus.Text = $"Вкладки: {activeTabs} активных, {sleepingTabs} спящих, лимит {_settings.MaxTabs}";
        _memoryLabel.Text = $"App {MemoryFormat.ToReadableSize(appMemory)} · WebView {MemoryFormat.ToReadableSize(webViewMemory)}";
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
        MessageBox.Show(
            "Настройки сохранены. Часть параметров движка применится после перезагрузки вкладки.",
            "Quiet Browser",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
        UpdateMemoryLabel();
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
