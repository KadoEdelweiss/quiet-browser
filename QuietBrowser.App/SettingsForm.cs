using QuietBrowser.Core;

namespace QuietBrowser.App;

public sealed class SettingsForm : Form
{
    private readonly NumericUpDown _maxTabs = new();
    private readonly NumericUpDown _suspendAfter = new();
    private readonly CheckBox _suspendInactive = new() { Text = "Suspend inactive tabs" };
    private readonly CheckBox _blockImages = new() { Text = "Block images" };
    private readonly CheckBox _blockMedia = new() { Text = "Block media" };
    private readonly CheckBox _disableJavaScript = new() { Text = "Disable JavaScript" };
    private readonly CheckBox _clearCacheOnExit = new() { Text = "Clear cache on exit" };
    private readonly TextBox _homeUrl = new();

    public SettingsForm(BrowserSettings settings)
    {
        Text = "Quiet Browser Settings";
        Width = 420;
        Height = 390;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            ColumnCount = 2,
            RowCount = 9,
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54));

        _maxTabs.Minimum = 1;
        _maxTabs.Maximum = 24;
        _maxTabs.Value = settings.Normalize().MaxTabs;
        _suspendAfter.Minimum = 15;
        _suspendAfter.Maximum = 3600;
        _suspendAfter.Value = settings.Normalize().SuspendAfterSeconds;
        _suspendInactive.Checked = settings.SuspendInactiveTabs;
        _blockImages.Checked = settings.BlockImages;
        _blockMedia.Checked = settings.BlockMedia;
        _disableJavaScript.Checked = settings.DisableJavaScript;
        _clearCacheOnExit.Checked = settings.ClearCacheOnExit;
        _homeUrl.Text = settings.HomeUrl;

        AddRow(layout, "Max tabs", _maxTabs);
        AddRow(layout, "Suspend after seconds", _suspendAfter);
        AddWide(layout, _suspendInactive);
        AddWide(layout, _blockImages);
        AddWide(layout, _blockMedia);
        AddWide(layout, _disableJavaScript);
        AddWide(layout, _clearCacheOnExit);
        AddRow(layout, "Home URL", _homeUrl);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        var save = new Button { Text = "Save", DialogResult = DialogResult.OK, Width = 90 };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Width = 90 };
        buttons.Controls.Add(save);
        buttons.Controls.Add(cancel);
        layout.Controls.Add(buttons, 0, 8);
        layout.SetColumnSpan(buttons, 2);

        AcceptButton = save;
        CancelButton = cancel;
        Controls.Add(layout);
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

    private static void AddRow(TableLayoutPanel layout, string label, Control control)
    {
        var row = layout.RowCount - 1;
        layout.Controls.Add(new Label { Text = label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, row);
        layout.Controls.Add(control, 1, row);
        layout.RowCount++;
    }

    private static void AddWide(TableLayoutPanel layout, Control control)
    {
        var row = layout.RowCount - 1;
        layout.Controls.Add(control, 0, row);
        layout.SetColumnSpan(control, 2);
        layout.RowCount++;
    }
}
