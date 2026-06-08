using QuietBrowser.Core;

namespace QuietBrowser.App;

public sealed class SettingsForm : Form
{
    private readonly NumericUpDown _maxTabs = new();
    private readonly NumericUpDown _suspendAfter = new();
    private readonly CheckBox _suspendInactive = new() { Text = "Усыплять неактивные вкладки" };
    private readonly CheckBox _blockImages = new() { Text = "Блокировать изображения" };
    private readonly CheckBox _blockMedia = new() { Text = "Блокировать видео и аудио" };
    private readonly CheckBox _disableJavaScript = new() { Text = "Отключить JavaScript" };
    private readonly CheckBox _clearCacheOnExit = new() { Text = "Очищать данные при выходе" };
    private readonly TextBox _homeUrl = new();

    public SettingsForm(BrowserSettings settings)
    {
        var normalized = settings.Normalize();
        Text = "Настройки Quiet Browser";
        Width = 520;
        Height = 500;
        BackColor = Color.FromArgb(248, 249, 250);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18),
            RowCount = 4,
            ColumnCount = 1,
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));

        root.Controls.Add(Header(), 0, 0);
        root.Controls.Add(BehaviorGroup(normalized), 0, 1);
        root.Controls.Add(ContentGroup(normalized), 0, 2);
        root.Controls.Add(ActionButtons(), 0, 3);
        Controls.Add(root);
    }

    public BrowserSettings Settings => new()
    {
        MaxTabs = (int)_maxTabs.Value,
        SuspendAfterSeconds = (int)_suspendAfter.Value,
        SuspendInactiveTabs = _suspendInactive.Checked,
        BlockImages = _blockImages.Checked,
        BlockMedia = _blockMedia.Checked,
        DisableJavaScript = _disableJavaScript.Checked,
        ClearCacheOnExit = _clearCacheOnExit.Checked,
        HomeUrl = _homeUrl.Text,
    };

    private static Control Header()
    {
        return new Label
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            Padding = new Padding(0, 0, 0, 14),
            Font = new Font("Segoe UI", 14f, FontStyle.Bold),
            Text = "Настройки производительности",
        };
    }

    private Control BehaviorGroup(BrowserSettings settings)
    {
        var group = Group("Вкладки и память");
        var layout = Grid();

        _maxTabs.Minimum = 1;
        _maxTabs.Maximum = 24;
        _maxTabs.Value = settings.MaxTabs;
        _suspendAfter.Minimum = 15;
        _suspendAfter.Maximum = 3600;
        _suspendAfter.Value = settings.SuspendAfterSeconds;
        _suspendInactive.Checked = settings.SuspendInactiveTabs;

        AddRow(layout, "Лимит вкладок", _maxTabs);
        AddRow(layout, "Сон после, сек", _suspendAfter);
        AddWide(layout, _suspendInactive);
        group.Controls.Add(layout);
        return group;
    }

    private Control ContentGroup(BrowserSettings settings)
    {
        var group = Group("Контент и приватность");
        var layout = Grid();

        _blockImages.Checked = settings.BlockImages;
        _blockMedia.Checked = settings.BlockMedia;
        _disableJavaScript.Checked = settings.DisableJavaScript;
        _clearCacheOnExit.Checked = settings.ClearCacheOnExit;
        _homeUrl.Text = settings.HomeUrl;

        AddWide(layout, _blockMedia);
        AddWide(layout, _blockImages);
        AddWide(layout, _disableJavaScript);
        AddWide(layout, _clearCacheOnExit);
        AddRow(layout, "Домашняя страница", _homeUrl);
        group.Controls.Add(layout);
        return group;
    }

    private Control ActionButtons()
    {
        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 10, 0, 0),
        };
        var save = DialogButton("Сохранить", DialogResult.OK, Color.FromArgb(26, 115, 232), Color.White);
        var cancel = DialogButton("Отмена", DialogResult.Cancel, Color.FromArgb(232, 234, 237), Color.FromArgb(60, 64, 67));
        buttons.Controls.Add(save);
        buttons.Controls.Add(cancel);
        AcceptButton = save;
        CancelButton = cancel;
        return buttons;
    }

    private static GroupBox Group(string title)
    {
        return new GroupBox
        {
            Text = title,
            Dock = DockStyle.Top,
            Height = 150,
            Padding = new Padding(14, 18, 14, 12),
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
        };
    }

    private static TableLayoutPanel Grid()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Font = new Font("Segoe UI", 9f),
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        return layout;
    }

    private static void AddRow(TableLayoutPanel layout, string label, Control control)
    {
        var row = layout.RowCount - 1;
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.Controls.Add(new Label { Text = label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, row);
        control.Dock = DockStyle.Fill;
        layout.Controls.Add(control, 1, row);
        layout.RowCount++;
    }

    private static void AddWide(TableLayoutPanel layout, Control control)
    {
        var row = layout.RowCount - 1;
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        control.Dock = DockStyle.Fill;
        layout.Controls.Add(control, 0, row);
        layout.SetColumnSpan(control, 2);
        layout.RowCount++;
    }

    private static Button DialogButton(string text, DialogResult result, Color backColor, Color foreColor)
    {
        var button = new Button
        {
            Text = text,
            DialogResult = result,
            Width = 116,
            Height = 34,
            FlatStyle = FlatStyle.Flat,
            BackColor = backColor,
            ForeColor = foreColor,
            Margin = new Padding(8, 0, 0, 0),
        };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }
}
