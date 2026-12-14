using System.Globalization;
using System.Text.Json;
using RegForge.Hse;

namespace RegForge.GuiDemo;

/// <summary>WinForms binding for a system index. Device operations use the same typed commands as automation.</summary>
internal sealed partial class SystemExplorerForm : Form
{
    private readonly string _index;
    private readonly TabControl _tabs = new() { Dock = DockStyle.Fill };
    private readonly Label _mode = new() { AutoSize = true, Padding = new(8, 7, 8, 0) };
    private readonly Label _status = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
    private readonly Button _cancel = new() { Text = "Cancel", AutoSize = true, Enabled = false };
    private readonly CheckBox _live = new() { Text = "Live", AutoSize = true, Padding = new(8, 5, 0, 0) };
    private readonly NumericUpDown _period = new() { Minimum = 250, Maximum = 60000, Increment = 250, Value = 1000, Width = 80 };
    private readonly System.Windows.Forms.Timer _timer = new();
    private readonly DataGridView _watches = Grid("Path", "Raw", "Physical", "Recent", "Quality");
    private readonly DataGridView _history = Grid("Cycle", "Time (UTC)", "Path", "Raw", "Physical", "Quality");
    private readonly DataGridView _diff = Grid("Register", "Current / baseline", "Requested", "Managed mask");
    private readonly Button _restore = new() { Text = "Restore reviewed changes…", AutoSize = true, Enabled = false };
    private readonly Button _tcp;
    private readonly Button _simulation;
    private readonly ToolTip _tips = new();
    private IReadOnlyList<ExplorerSample> _trace = [];
    private string? _image, _receipt;
    private SystemExplorer? _session;
    private SystemExplorer Session => _session ?? throw new InvalidOperationException("Connect to a system first.");
    private CancellationTokenSource? _running;
    private bool _closing, _allowClose;

    internal SystemExplorerForm(string index)
    {
        _index = index;
        Text = $"RegForge  •  {Path.GetFileName(index)}";
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(1230, 790);
        MinimumSize = new Size(940, 620);
        _simulation = ActionButton("Offline simulation", ct => ConnectAsync(null, ct));
        _tcp = ActionButton("Connect TCP routes…", async ct =>
        {
            string? path = OpenFile("Choose a TCP routing file");
            if (path == null) return;
            var routes = JsonSerializer.Deserialize<Dictionary<string, string>>(await File.ReadAllTextAsync(path, ct),
                new JsonSerializerOptions { AllowDuplicateProperties = false })
                ?? throw new InvalidDataException("Expected an endpoint to host:port object.");
            await ConnectAsync(routes, ct);
        });
        var header = Bar(_simulation, _tcp, _mode, _cancel);
        _tabs.TabPages.Add(Page("Address map", BuildMap()));
        _tabs.TabPages.Add(Page("Watches & history", BuildWatches()));
        _tabs.TabPages.Add(Page("Configuration", BuildConfig()));
        _tabs.Enabled = false;
        var frame = Stack();
        frame.Padding = new(10);
        frame.RowCount = 3;
        frame.RowStyles.Add(new(SizeType.Absolute, 32));
        frame.Controls.Add(header, 0, 0);
        frame.Controls.Add(_tabs, 0, 1);
        frame.Controls.Add(_status, 0, 2);
        Controls.Add(frame);
        _cancel.Click += (_, _) => _running?.Cancel();
        _timer.Tick += async (_, _) => await RunAsync(SampleAsync);
        _live.CheckedChanged += (_, _) => ReArm();
        _period.ValueChanged += (_, _) => ReArm();
        Shown += async (_, _) => await RunAsync(ct => ConnectAsync(null, ct));
        FormClosing += ClosingAsync;
        FormClosed += (_, _) => { _timer.Dispose(); _tips.Dispose(); };
    }

    private static DataGridView Grid(params string[] columns)
    {
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill, BackgroundColor = SystemColors.Window, BorderStyle = BorderStyle.FixedSingle,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
            ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        foreach (string name in columns)
        {
            int i = grid.Columns.Add(name, name);
            grid.Columns[i].SortMode = DataGridViewColumnSortMode.NotSortable;
            grid.Columns[i].MinimumWidth = 66;
            if (name is "Path" or "Register") grid.Columns[i].FillWeight = 200;
        }
        return grid;
    }

    private static TableLayoutPanel Stack()
    {
        var frame = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = new Padding(0) };
        frame.ColumnStyles.Add(new(SizeType.Percent, 100));
        frame.RowStyles.Add(new(SizeType.AutoSize));
        frame.RowStyles.Add(new(SizeType.Percent, 100));
        return frame;
    }

    private static FlowLayoutPanel Bar(params Control[] items)
    {
        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true, Padding = new Padding(0, 2, 0, 4)
        };
        panel.Controls.AddRange(items);
        return panel;
    }

    private static TabPage Page(string title, Control body)
    {
        var page = new TabPage(title) { Padding = new Padding(6) };
        page.Controls.Add(body);
        return page;
    }

    private Button ActionButton(string label, Func<CancellationToken, Task> action)
    {
        var button = new Button { AutoSize = true, Text = label };
        button.Click += async (_, _) => await RunAsync(action);
        return button;
    }

    private void Report(string text, bool error = false)
    {
        _status.Text = text;
        _status.ForeColor = error ? Color.Firebrick : SystemColors.ControlText;
        _tips.SetToolTip(_status, text);
    }

    // TCP/RFGP provides no subscription channel. Wait a full interval after work completes.
    private void ReArm()
    {
        _timer.Stop();
        _timer.Interval = decimal.ToInt32(_period.Value);
        if (_live.Checked && !_closing && _running == null && _session != null) _timer.Start();
    }

    private async Task RunAsync(Func<CancellationToken, Task> action)
    {
        if (_closing) return;
        if (_running != null) { Report("Wait for the active transfer or cancel it before starting another."); return; }
        using var source = new CancellationTokenSource();
        _running = source;
        _timer.Stop();
        _cancel.Enabled = true;
        _simulation.Enabled = _tcp.Enabled = false;
        try { await action(source.Token); }
        catch (OperationCanceledException) when (source.IsCancellationRequested) { Report("Cancelled."); }
        catch (Exception ex) { _live.Checked = false; Report(ex.Message, true); }
        finally
        {
            _running = null;
            _cancel.Enabled = false;
            _simulation.Enabled = _tcp.Enabled = true;
            if (_closing) BeginInvoke(new Action(Close));
            else ReArm();
        }
    }

    private async void ClosingAsync(object? sender, FormClosingEventArgs args)
    {
        if (_allowClose) return;
        args.Cancel = true;
        _closing = true;
        _timer.Stop();
        if (_running != null) { _running.Cancel(); return; }
        if (_session != null) await _session.DisposeAsync();
        _allowClose = true;
        BeginInvoke(new Action(Close));
    }

    private async Task ConnectAsync(IReadOnlyDictionary<string, string>? routes, CancellationToken ct)
    {
        _live.Checked = false;
        Report("Checking all endpoint maps and device signatures…");
        var next = await SystemExplorer.OpenAsync(_index, routes, ct);
        var previous = _session;
        _session = next;
        if (previous != null) await previous.DisposeAsync();
        ClearPreview();
        _watches.Rows.Clear();
        _trace = [];
        _history.RowCount = 0;
        _mode.Text = routes == null ? "OFFLINE  •  Simulated values" : "CONNECTED  •  TCP hardware";
        _mode.ForeColor = routes == null ? Color.DarkSlateBlue : Color.DarkGreen;
        _tabs.Enabled = true;
        var result = await Session.ExecuteAsync(ExplorerOperation.Map);
        PopulateMap(result.Map ?? []);
        Report($"{_all.Count} registers in {_all.Select(w => w.Endpoint).Distinct().Count()} endpoints. Select a word or field to watch.");
    }

    private Control BuildWatches()
    {
        var frame = Stack();
        _history.VirtualMode = true;
        _history.CellValueNeeded += (_, e) =>
        {
            if ((uint)e.RowIndex >= (uint)_trace.Count) return;
            var item = _trace[_trace.Count - e.RowIndex - 1];
            e.Value = e.ColumnIndex switch
            {
                0 => item.Cycle,
                1 => item.Utc.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture),
                2 => item.Path,
                3 => Raw(item),
                4 => Units(item),
                5 => item.Error ?? "OK",
                _ => null
            };
        };
        var sample = ActionButton("Sample now", SampleAsync);
        var remove = ActionButton("Remove selected", async ct =>
        {
            if (SelectedWatch is not { } path) return;
            var reply = await Session.ExecuteAsync(ExplorerOperation.Watch, new(path, false), ct);
            if (!Check(reply)) return;
            if (reply.Watches!.Count == 0) _live.Checked = false;
            await RefreshTraceAsync(reply.Watches, ct);
        });
        var export = ActionButton("Save trace…", async ct =>
        {
            string? path = Destination("trace.json");
            if (path == null) return;
            var result = await Session.ExecuteAsync(ExplorerOperation.History, token: ct);
            if (Check(result)) await SaveAsync(path, JsonSerializer.Serialize(result.Samples), ct);
        });
        var split = new SplitContainer
        {
            Orientation = Orientation.Horizontal, Size = new(900, 490), SplitterDistance = 192, Dock = DockStyle.Fill
        };
        split.Panel1.Controls.Add(_watches);
        split.Panel2.Controls.Add(_history);
        frame.Controls.Add(Bar(sample, remove, export, _live, _period, new Label { Text = "ms after each sample", AutoSize = true, Padding = new(0, 6, 0, 0) }), 0, 0);
        frame.Controls.Add(split, 0, 1);
        return frame;
    }

    private static string Raw(ExplorerSample? s) => s?.Raw is { } raw ? $"0x{raw:X}" : "—";
    private static string Units(ExplorerSample? s) => s?.Physical is { } value ? $"{value:G7} {s.Units}" : "—";
    private string? SelectedWatch => _watches.CurrentRow?.Cells[0].Value as string;

    private bool Check(ExplorerReply reply)
    {
        if (reply.Error is not { } e) return true;
        Report($"{e.Code}  {e.Path}  {e.Message}   Completed {e.Completed}. " +
            (e.Uncertain ? "Device state uncertain. Read back before retry." : ""), true);
        return false;
    }

    private async Task WatchAsync(string path, CancellationToken ct)
    {
        var reply = await Session.ExecuteAsync(ExplorerOperation.Watch, new(path, true), ct);
        if (!Check(reply)) return;
        _tabs.SelectedIndex = 1;
        await SampleAsync(ct);
    }

    private async Task SampleAsync(CancellationToken ct)
    {
        var reply = await Session.ExecuteAsync(ExplorerOperation.Sample, token: ct);
        if (reply.Watches == null || reply.Watches.Count == 0)
        {
            _live.Checked = false;
            Report("Select a field or register on the address map and choose Watch.");
            return;
        }
        await RefreshTraceAsync(reply.Watches, ct);
        if (Check(reply)) Report($"Sampled {reply.Watches.Count} paths at {DateTimeOffset.UtcNow:HH:mm:ss} UTC.");
    }

    private async Task RefreshTraceAsync(IReadOnlyList<string> watches, CancellationToken ct)
    {
        var reply = await Session.ExecuteAsync(ExplorerOperation.History, token: ct);
        if (!Check(reply)) return;
        var samples = reply.Samples!;
        var grouped = samples.ToLookup(s => s.Path);
        string? selected = SelectedWatch;
        _watches.Rows.Clear();
        foreach (string path in watches)
        {
            var values = grouped[path].TakeLast(24).ToArray();
            var last = values.LastOrDefault();
            var valid = values.Where(v => v.Raw != null).Select(v => v.Raw!.Value).ToArray();
            ulong min = valid.DefaultIfEmpty().Min(), max = valid.DefaultIfEmpty().Max();
            string trend = new(values.Select(v => v.Raw is not { } y ? '·' : max == min ? '─' :
                "▁▂▃▄▅▆▇█"[(int)(((UInt128)(y - min) * 7) / (max - min))]).ToArray());
            int row = _watches.Rows.Add(path, Raw(last), Units(last), trend, last?.Error ?? (last == null ? "Waiting" : "OK"));
            if (path == selected) _watches.CurrentCell = _watches.Rows[row].Cells[0];
        }
        _trace = samples;
        _history.RowCount = samples.Count;
        _history.Invalidate();
    }

    private Control BuildConfig()
    {
        var frame = Stack();
        var capture = ActionButton("Save live settings…", async ct =>
        {
            string? path = Destination("settings.json");
            if (path == null) return;
            var result = await Session.ExecuteAsync(ExplorerOperation.Capture, token: ct);
            if (Check(result)) await SaveAsync(path, result.Configuration!, ct);
        });
        var compare = ActionButton("Compare with live…", ct => CompareAsync(false, ct));
        var files = ActionButton("Compare two files…", ct => CompareAsync(true, ct));
        _restore.Click += async (_, _) => await RunAsync(RestoreAsync);
        frame.Controls.Add(Bar(capture, compare, files, _restore), 0, 0);
        frame.Controls.Add(_diff, 0, 1);
        return frame;
    }

    private void ClearPreview()
    {
        _restore.Enabled = false;
        _image = _receipt = null;
        _diff.Rows.Clear();
    }

    private async Task CompareAsync(bool files, CancellationToken ct)
    {
        ClearPreview();
        string? path = OpenFile("Choose requested configuration");
        if (path == null) return;
        string text = await File.ReadAllTextAsync(path, ct);
        string? baseline = null;
        if (files)
        {
            string? other = OpenFile("Choose baseline configuration");
            if (other == null) return;
            baseline = await File.ReadAllTextAsync(other, ct);
        }
        var preview = await Session.ExecuteAsync(ExplorerOperation.Compare, new(Configuration: text, Against: baseline), ct);
        if (!Check(preview)) return;
        ShowPreview(preview, text, Path.GetFileName(path), files);
    }

    private void ShowPreview(ExplorerReply preview, string text, string label, bool files)
    {
        foreach (var change in preview.Changes!)
            _diff.Rows.Add(change.Path, $"0x{change.Before:X}", $"0x{change.After:X}", $"0x{change.Mask:X}");
        _image = text;
        _receipt = preview.Receipt;
        _restore.Enabled = _receipt != null && _diff.Rows.Count != 0;
        Report($"{_diff.Rows.Count} {(_diff.Rows.Count == 1 ? "change" : "changes")} for {label}. " +
            (files ? "File comparison only." : "Review each change before restoring."));
    }

    private async Task RestoreAsync(CancellationToken ct)
    {
        if (_image == null || _receipt == null) return;
        if (MessageBox.Show(this, $"Apply {_diff.Rows.Count} changes to {_mode.Text}? A failed transfer can leave earlier writes applied.",
            "Confirm configuration restore", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
        var args = new ExplorerArguments(Configuration: _image, Receipt: _receipt);
        ClearPreview();
        var result = await Session.ExecuteAsync(ExplorerOperation.Restore, args, ct);
        if (Check(result)) Report($"Verified {result.Completed} writes.");
    }

    private string? OpenFile(string title)
    {
        using var dialog = new OpenFileDialog { Title = title, Filter = "JSON files|*.json" };
        return dialog.ShowDialog(this) == DialogResult.OK ? dialog.FileName : null;
    }

    private string? Destination(string name)
    {
        using var dialog = new SaveFileDialog { FileName = name, Filter = "JSON files|*.json", OverwritePrompt = true };
        return dialog.ShowDialog(this) == DialogResult.OK ? dialog.FileName : null;
    }

    private async Task SaveAsync(string path, string text, CancellationToken ct)
    {
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await File.WriteAllTextAsync(temp, text, ct);
            ct.ThrowIfCancellationRequested();
            File.Move(temp, path, true);
            Report("Saved " + path);
        }
        finally { File.Delete(temp); }
    }
}
